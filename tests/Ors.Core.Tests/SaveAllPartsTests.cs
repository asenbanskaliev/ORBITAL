using System.Text.Json;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Guardado y carga de una nave que usa todas las piezas del catálogo, en
/// conjunto y no pieza por pieza: la ida y vuelta completa comparando cada
/// pieza, el estado por pieza que no es masa (el gas del globo y el booster
/// encendido), la compatibilidad con una partida escrita antes de esos campos,
/// la garantía de que volver a guardar no cambia la partida y la de que la
/// partida escrita trae el estado que tenía el mundo.
/// </summary>
public class SaveAllPartsTests
{
    private static readonly SolarSystem World = DefaultSolarSystem.Create();

    /// <summary>Densidad de aire con la que el globo sustenta y gasta gas.</summary>
    private const double AirDensity = 0.005;

    private const double Gravity = 9.8;

    /// <summary>
    /// Cantidad de piezas del catálogo al escribir esta prueba. Si el catálogo
    /// crece, la prueba falla a propósito: el alcance verificado fue "todas las
    /// piezas", así que una pieza nueva obliga a revisar este archivo.
    /// </summary>
    private const int CatalogSize = 30;

    private static PartInstance PartOf(Vessel vessel, string definitionId)
        => vessel.Parts.First(part => part.Definition.Id == definitionId);

    /// <summary>
    /// Nave con una pieza de cada tipo del catálogo, en fila y sin solaparse.
    /// La rotación cambia por pieza y cada una ocupa una franja propia de la
    /// fila: la posición en rejilla se compara de verdad y no un valor que todas
    /// comparten.
    /// </summary>
    private static Vessel CatalogVessel()
    {
        var vessel = new Vessel("Catálogo completo");
        double x = 0.0;

        for (int i = 0; i < PartCatalog.All.Count; i++)
        {
            PartDefinition definition = PartCatalog.All[i];
            int rotation = i % 4;

            // Con rotación impar el ancho y el alto se intercambian.
            double footprint = rotation % 2 == 0 ? definition.Width : definition.Height;
            vessel.AddPart(definition, x, (i % 2) * 3.0, rotation);
            x += footprint + 0.5;
        }

        // Cada pieza que almacena combustible queda con una fracción distinta de
        // su capacidad: si dos cantidades se cruzaran al cargar, la comparación
        // pieza por pieza lo detecta.
        int fueled = 0;
        foreach (PartInstance part in vessel.Parts)
        {
            if (!(part.Definition.FuelCapacity > 0.0))
            {
                continue;
            }

            part.Fuel = part.Definition.FuelCapacity * (0.25 + 0.05 * fueled);
            fueled++;
        }

        // Una pieza suelta: el estado de unión también tiene que viajar.
        PartOf(vessel, "docking_port_1x1").Attached = false;

        vessel.RecalculateStages();
        vessel.RecalculateMassProperties();
        return vessel;
    }

    private static FlightSimulator Launched(Vessel vessel)
    {
        CelestialBody earth = World.Require("Earth");
        var state = new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500));
        return new FlightSimulator(World, vessel, earth, state);
    }

    private static FlightSimulator RoundTrip(FlightSimulator simulator)
        => SaveGameService.Load(
            SaveGameService.ToJson(SaveGameService.Capture(simulator)),
            World);

    private static SaveGame Deserialize(string json)
        => JsonSerializer.Deserialize<SaveGame>(json)
           ?? throw new InvalidOperationException("La partida no se pudo leer.");

    [Fact]
    public void LasPiezasDelCatalogo_VuelvenTodasTrasGuardarYCargar()
    {
        Assert.Equal(CatalogSize, PartCatalog.All.Count);

        Vessel original = CatalogVessel();
        Assert.Equal(CatalogSize, original.Parts.Count);

        // El armado es significativo: hay una pieza suelta y cada pieza con
        // combustible tiene una cantidad distinta de las demás.
        Assert.Contains(original.Parts, part => !part.Attached);
        Assert.Equal(
            original.Parts.Count(part => part.Definition.FuelCapacity > 0.0),
            original.Parts
                .Where(part => part.Definition.FuelCapacity > 0.0)
                .Select(part => part.Fuel)
                .Distinct()
                .Count());

        Vessel volvio = RoundTrip(Launched(original)).Vessel;

        Assert.Equal(original.Parts.Count, volvio.Parts.Count);
        Assert.Equal(CatalogSize, volvio.Parts.Select(part => part.Definition.Id).Distinct().Count());
        Assert.Equal(
            PartCatalog.All.Select(part => part.Id),
            volvio.Parts.Select(part => part.Definition.Id));

        for (int i = 0; i < original.Parts.Count; i++)
        {
            PartInstance antes = original.Parts[i];
            PartInstance despues = volvio.Parts[i];

            Assert.Equal(antes.Definition.Id, despues.Definition.Id);
            Assert.Equal(antes.Id, despues.Id);
            Assert.Equal(antes.GridX, despues.GridX);
            Assert.Equal(antes.GridY, despues.GridY);
            Assert.Equal(antes.Rotation, despues.Rotation);
            Assert.Equal(antes.Attached, despues.Attached);
            Assert.Equal(antes.Fuel, despues.Fuel);
        }

        // La pieza suelta del armado sigue suelta.
        Assert.False(PartOf(volvio, "docking_port_1x1").Attached);
    }

    [Fact]
    public void ElGasDelGloboYElBoosterEncendido_VuelvenTrasGuardarYCargar()
    {
        var vessel = new Vessel("Globo y booster");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 1);
        PartInstance booster = vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 2, 0);

        // Un globo que sustentó 30 de los 90 segundos que trae lleno.
        double gasGastado = BalloonRules.Consume(vessel, AirDensity, Gravity, 30.0);
        Assert.Equal(30.0, gasGastado, 9);

        // Un booster que ya encendió y quemó 10 de sus 30 segundos.
        BoosterRules.Ignite(booster);
        Assert.True(BoosterRules.IsBurning(booster));
        double cargaQuemada = BoosterRules.Consume(booster, 10.0);
        Assert.Equal(8.0 / 30.0 * 10.0, cargaQuemada, 9);

        Vessel volvio = RoundTrip(Launched(vessel)).Vessel;

        PartInstance globo = volvio.Parts.Single(part => BalloonRules.IsBalloon(part.Definition));
        PartInstance boosterVolvio = volvio.Parts.Single(part => part.Definition.SolidFuel);

        Assert.Equal(BalloonRules.InflationSeconds - 30.0, BalloonRules.RemainingGas(globo), 9);
        Assert.True(BalloonRules.IsInflated(globo));

        Assert.True(BoosterRules.Ignited(boosterVolvio));
        Assert.True(BoosterRules.IsBurning(boosterVolvio));
        Assert.Equal(10.0, BoosterRules.Burned(boosterVolvio), 9);
        Assert.Equal(booster.Fuel, boosterVolvio.Fuel);
    }

    [Fact]
    public void UnaPartidaSinElGasNiElEncendido_AbreConGloboLlenoYBoosterApagado()
    {
        // Una partida escrita antes de que estos campos viajaran al archivo no
        // los tiene. Al abrirla el globo queda lleno y el booster apagado: no
        // hay dato que perder y así se declara en el formato.
        var vessel = new Vessel("Globo y booster");
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("balloon_2x2"), 0, 1);
        PartInstance booster = vessel.AddPart(PartCatalog.Require("booster_solid_1x2"), 2, 0);
        BoosterRules.Ignite(booster);
        Assert.True(booster.EngineOn);

        string json = SaveGameService.ToJson(SaveGameService.Capture(Launched(vessel)));
        Assert.Contains("\"GasRemaining\"", json, System.StringComparison.Ordinal);
        Assert.Contains("\"EngineOn\": true", json, System.StringComparison.Ordinal);

        string viejo = System.Text.RegularExpressions.Regex.Replace(
            json,
            ",\\s*\"GasRemaining\":\\s*[0-9.eE+-]+",
            string.Empty);
        viejo = System.Text.RegularExpressions.Regex.Replace(
            viejo,
            ",\\s*\"EngineOn\":\\s*true",
            string.Empty);

        Assert.DoesNotContain("GasRemaining", viejo, System.StringComparison.Ordinal);
        Assert.DoesNotContain("\"EngineOn\": true", viejo, System.StringComparison.Ordinal);

        Vessel volvio = SaveGameService.Load(viejo, World).Vessel;

        PartInstance globo = volvio.Parts.Single(part => BalloonRules.IsBalloon(part.Definition));
        Assert.Equal(BalloonRules.InflationSeconds, BalloonRules.RemainingGas(globo), 9);
        Assert.True(BalloonRules.IsInflated(globo));

        PartInstance boosterVolvio = volvio.Parts.Single(part => part.Definition.SolidFuel);
        Assert.False(boosterVolvio.EngineOn);
        Assert.False(BoosterRules.Ignited(boosterVolvio));
    }

    [Fact]
    public void GuardarCargarYGuardarOtraVez_ProduceLaMismaPartida()
    {
        string primero = SaveGameService.ToJson(SaveGameService.Capture(Launched(CatalogVessel())));
        string segundo = SaveGameService.ToJson(
            SaveGameService.Capture(SaveGameService.Load(primero, World)));

        AssertMismaPartida(Deserialize(primero), Deserialize(segundo));
    }

    /// <summary>
    /// La partida escrita guarda el estado que tenía el mundo: cada campo se
    /// compara contra la pieza y el vuelo de origen, no contra un segundo
    /// guardado.
    ///
    /// Es la comprobación que la ida y vuelta no puede hacer. Dos guardados
    /// producidos por el mismo código comparten el mismo defecto de escritura,
    /// se cancelan entre sí y la comparación queda verde: con
    /// <c>Rotation = 0</c> en la escritura, la prueba de idempotencia no cambia
    /// de veredicto. Aquí el valor esperado viene de afuera del archivo.
    /// </summary>
    [Fact]
    public void LaPartidaGuardada_GuardaElEstadoQueTieneElMundo()
    {
        Vessel original = CatalogVessel();

        // Cada pieza lleva valores propios en los campos que la partida guarda,
        // para que ninguna comparación se satisfaga con un valor por defecto
        // compartido por todas ellas.
        for (int i = 0; i < original.Parts.Count; i++)
        {
            PartInstance part = original.Parts[i];
            part.Temperature = 200.0 + i;
            part.Integrity = 0.5 + 0.01 * i;
        }

        PartOf(original, "parachute_2x1").ParachuteDeployed = true;
        PartOf(original, "battery_1x1").Power = 42.5;

        PartInstance globo = PartOf(original, "balloon_2x2");
        globo.GasRemaining = 12.5;
        globo.BalloonVented = true;

        PartInstance booster = PartOf(original, "booster_solid_1x2");
        BoosterRules.Ignite(booster);
        Assert.True(BoosterRules.Consume(booster, 10.0) > 0.0);

        PartInstance motor = PartOf(original, "engine_hawk");
        motor.GimbalOn = false;
        motor.GimbalAngle = motor.Definition.GimbalRange / 2.0;

        original.IsAnchored = true;
        original.RestoreActiveStage(original.Stages.Count - 1);
        Assert.True(original.ActiveStageIndex > 0, "La nave de prueba necesita más de una etapa.");

        CelestialBody earth = World.Require("Earth");
        var simulator = new FlightSimulator(
            World,
            original,
            earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 100_000, 0), new Vec2d(0, 1_500)));
        simulator.RestoreState(
            1_234.5,
            new Vec2d(earth.Radius + 250_000, -40_000),
            new Vec2d(120.0, 1_700.0),
            0.75,
            FlightMode.OnRails,
            5);

        SaveGame delArchivo = Deserialize(SaveGameService.ToJson(SaveGameService.Capture(simulator)));

        // El vuelo, contra el estado del simulador.
        Assert.Equal(simulator.Time, delArchivo.Time);
        Assert.Equal(simulator.CurrentBody.CodeName, delArchivo.BodyCodeName);
        Assert.Equal(simulator.RigidBody.Position.X, delArchivo.PositionX);
        Assert.Equal(simulator.RigidBody.Position.Y, delArchivo.PositionY);
        Assert.Equal(simulator.RigidBody.Velocity.X, delArchivo.VelocityX);
        Assert.Equal(simulator.RigidBody.Velocity.Y, delArchivo.VelocityY);
        Assert.Equal(simulator.RigidBody.Angle, delArchivo.Angle);
        Assert.Equal(simulator.Mode.ToString(), delArchivo.Mode);
        Assert.Equal(simulator.Warp.Index, delArchivo.WarpIndex);

        // La nave, contra el estado de la nave.
        Assert.Equal(original.Name, delArchivo.Vessel.Name);
        Assert.Equal(original.ActiveStageIndex, delArchivo.Vessel.ActiveStageIndex);
        Assert.Equal(original.IsAnchored, delArchivo.Vessel.IsAnchored ?? false);
        Assert.Equal(original.Parts.Count, delArchivo.Vessel.Parts.Count);
        Assert.Equal(CatalogSize, delArchivo.Vessel.Parts.Count);

        foreach (PartInstance part in original.Parts)
        {
            PartSave guardada = delArchivo.Vessel.Parts
                .Single(saved => saved.DefinitionId == part.Definition.Id);

            Assert.Equal(part.GridX, guardada.GridX);
            Assert.Equal(part.GridY, guardada.GridY);
            Assert.Equal(part.Rotation, guardada.Rotation);
            Assert.Equal(part.EngineOn, guardada.EngineOn);
            Assert.Equal(part.ParachuteDeployed, guardada.ParachuteDeployed);
            Assert.Equal(part.Attached, guardada.Attached);
            Assert.Equal(part.StageIndex, guardada.StageIndex);
            Assert.Equal(part.Temperature, guardada.Temperature);
            Assert.Equal(part.Integrity, guardada.Integrity);

            // Los campos por tipo sólo viajan en la pieza que los usa; en el
            // resto el archivo no los escribe y la carga toma el valor del
            // constructor, que es el estado con el que se construyó la pieza.
            if (BalloonRules.IsBalloon(part.Definition))
            {
                Assert.Equal(part.GasRemaining, guardada.GasRemaining);
                Assert.Equal(part.BalloonVented, guardada.BalloonVented ?? false);
            }
            else
            {
                Assert.Null(guardada.GasRemaining);
                Assert.Null(guardada.BalloonVented);
            }

            if (part.Definition.PowerStorage > 0.0)
            {
                Assert.Equal(part.Power, guardada.Power);
            }
            else
            {
                Assert.Null(guardada.Power);
            }

            if (part.Definition.HasGimbal)
            {
                Assert.Equal(part.GimbalOn, guardada.GimbalOn ?? false);
                Assert.Equal(part.GimbalAngle, guardada.GimbalAngle);
            }
            else
            {
                Assert.Null(guardada.GimbalOn);
                Assert.Null(guardada.GimbalAngle);
            }

            // Todo recurso que la pieza puede almacenar viaja con la cantidad
            // que tenía: si se perdiera, el combustible volvería lleno.
            Assert.NotNull(guardada.Resources);
            foreach (ResourceId resource in Enum.GetValues<ResourceId>())
            {
                if (part.Definition.ResourceCapacity(resource) <= 0.0)
                {
                    continue;
                }

                string clave = resource.ToString();
                Assert.True(
                    guardada.Resources!.ContainsKey(clave),
                    $"La pieza '{part.Definition.Id}' no guardó el recurso '{clave}'.");
                Assert.Equal(part.Amount(resource), guardada.Resources[clave]);
            }
        }
    }

    /// <summary>
    /// Compara dos partidas por contenido y no por texto: mismo vuelo, misma
    /// nave y, pieza por pieza, el mismo estado guardado.
    /// </summary>
    private static void AssertMismaPartida(SaveGame esperada, SaveGame obtenida)
    {
        Assert.Equal(esperada.Version, obtenida.Version);
        Assert.Equal(esperada.Time, obtenida.Time);
        Assert.Equal(esperada.BodyCodeName, obtenida.BodyCodeName);
        Assert.Equal(esperada.PositionX, obtenida.PositionX);
        Assert.Equal(esperada.PositionY, obtenida.PositionY);
        Assert.Equal(esperada.VelocityX, obtenida.VelocityX);
        Assert.Equal(esperada.VelocityY, obtenida.VelocityY);
        Assert.Equal(esperada.Angle, obtenida.Angle);
        Assert.Equal(esperada.Mode, obtenida.Mode);
        Assert.Equal(esperada.WarpIndex, obtenida.WarpIndex);

        Assert.Equal(esperada.Vessel.Name, obtenida.Vessel.Name);
        Assert.Equal(esperada.Vessel.ActiveStageIndex, obtenida.Vessel.ActiveStageIndex);
        Assert.Equal(esperada.Vessel.Parts.Count, obtenida.Vessel.Parts.Count);

        for (int i = 0; i < esperada.Vessel.Parts.Count; i++)
        {
            PartSave antes = esperada.Vessel.Parts[i];
            PartSave despues = obtenida.Vessel.Parts[i];

            Assert.Equal(antes.DefinitionId, despues.DefinitionId);
            Assert.Equal(antes.GridX, despues.GridX);
            Assert.Equal(antes.GridY, despues.GridY);
            Assert.Equal(antes.Rotation, despues.Rotation);
            Assert.Equal(antes.EngineOn, despues.EngineOn);
            Assert.Equal(antes.ParachuteDeployed, despues.ParachuteDeployed);
            Assert.Equal(antes.Attached, despues.Attached);
            Assert.Equal(antes.StageIndex, despues.StageIndex);
            Assert.Equal(antes.Temperature, despues.Temperature);
            Assert.Equal(antes.Integrity, despues.Integrity);
            Assert.Equal(antes.GasRemaining, despues.GasRemaining);

            Assert.Equal(antes.Resources?.Count ?? 0, despues.Resources?.Count ?? 0);
            if (antes.Resources is null)
            {
                continue;
            }

            foreach (KeyValuePair<string, double> entry in antes.Resources)
            {
                Assert.True(
                    despues.Resources is not null && despues.Resources.ContainsKey(entry.Key),
                    $"La pieza '{antes.DefinitionId}' no volvió a traer el recurso '{entry.Key}'.");
                Assert.Equal(entry.Value, despues.Resources![entry.Key]);
            }
        }
    }
}
