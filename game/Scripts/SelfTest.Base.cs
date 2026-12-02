using System.Linq;
using Godot;
using Ors.Core.Career;
using Ors.Core.Crew;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Physics;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.World;

namespace Ors.Game;

public static partial class SelfTest
{
    /// <summary>
    /// Base en escena por el camino real del jugador: la nave con el módulo de
    /// base y su cápsula de mando baja y se apoya en la Luna con el simulador, se
    /// ancla con la acción de vuelo que dispara el Alt + clic
    /// (<see cref="ActivationZones.TryActivate"/>), sobrevive a un guardado y una
    /// carga por <see cref="SaveGameService"/>, reabastece con esa misma acción a
    /// una segunda nave apoyada al lado y se suelta con la misma acción y la
    /// misma variante, la que lleva la flota.
    ///
    /// La Luna y no la Tierra porque es el caso más simple de una base: suelo
    /// seco en todo el ecuador, sin mar donde el anclaje se rechace y sin
    /// atmósfera que agregue arrastre o calor al descenso. Lo que se comprueba es
    /// el anclaje, su persistencia y el servicio, no el vuelo.
    ///
    /// El reabastecimiento entra por la acción del jugador y no por
    /// <see cref="BaseRules.Refuel"/>: la zona del módulo se pide con la flota a
    /// la vista, igual que el Alt + clic de la escena, así que también se
    /// comprueba que la base elija a la visitante. Fuera de alcance la zona deja
    /// de ofrecer el servicio y vuelve a ofrecer soltar; el motivo de distancia
    /// se ejerce por <see cref="BaseRules.CanServe"/>, que es la regla dueña del
    /// texto, y el ciclo cierra soltando la base con la acción del jugador.
    ///
    /// La suelta pasa por un delegado de la firma de
    /// <see cref="ActivationZones.TryActivate"/> que lleva la flota, que es la
    /// variante del Alt + clic, y la invocación se cuenta. La variante sin flota
    /// daría hoy la misma suelta, así que la cuenta es lo que evita la vuelta
    /// atrás inadvertida: la línea lo declara con <c>via_flota</c> y el paso
    /// falla si la suelta no pasó por ese delegado.
    ///
    /// El guardado va a un archivo temporal propio y no a la partida del jugador:
    /// escribe su carpeta y la borra al terminar, así que no deja rastro ni pisa
    /// <see cref="GameFlow.SavePath"/>.
    /// </summary>
    private static int RunBaseTest()
    {
        const double frame = 0.02;

        var system = DefaultSolarSystem.Create();
        var moon = system.Require("Moon");

        // Nave de descenso mínima: el módulo de base abajo, la cápsula de mando
        // encima y un tanque al costado. Sin motor: el apoyo lo resuelve el
        // simulador al dejarla caer, igual que cualquier nave de la escena. El
        // tanque es el combustible que la base entrega al reabastecer; arranca
        // lleno porque así arranca toda pieza del catálogo.
        var vessel = new Vessel("Base");
        vessel.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 2);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 2, 0);
        vessel.AddPart(PartCatalog.Require("battery_1x1"), -1, 0);

        // Angulo cero en la Luna: no hay mar, asi que el anclaje no puede
        // rechazarse por agua, y no hay atmosfera que agregue arrastre.
        const double angle = 0.0;
        double terrain = system.TerrainHeightAt(moon, angle);
        var sim = new FlightSimulator(
            system,
            vessel,
            moon,
            new OrbitalState(0, Vec2d.FromAngle(angle, moon.Radius + terrain + 0.5), Vec2d.Zero));

        // El descenso y el contacto son del simulador, no de la prueba.
        for (int i = 0; i < 400 && sim.Mode != FlightMode.Landed; i++)
        {
            sim.AdvancePhysics(frame);
        }

        bool landed = sim.Mode == FlightMode.Landed;
        bool dryGround = !system.IsWaterAt(moon, angle);
        bool structureOk = vessel.Validate().IsValid;

        PartInstance module = vessel.Parts.Single(p => p.Definition.Id == "base_core_2x2");
        bool anchoredBefore = vessel.IsAnchored;
        string? zoneBefore = ZoneName(vessel, module);

        GD.Print($"BASETEST escena nave={vessel.Name} piezas={vessel.Parts.Count} " +
                 $"cuerpo={sim.CurrentBody.CodeName} seca={dryGround} apoyada={landed} " +
                 $"valida={structureOk} anclada={anchoredBefore} zona=\"{zoneBefore}\" " +
                 $"ok={dryGround && landed && structureOk && !anchoredBefore && zoneBefore == "Anclar base"}");

        // 1. Anclar por la accion de vuelo real, sin atajos: la misma llamada que
        // hace el Alt + clic de la escena con la pieza tocada.
        bool anchorRan = ActivationZones.TryActivate(vessel, module, sim, out string anchorReason);
        bool anchored = vessel.IsAnchored;
        string? zoneAnchored = ZoneName(vessel, module);

        bool anchorOk = anchorRan
                        && anchorReason.Length == 0
                        && anchored
                        && zoneAnchored == "Soltar base";

        GD.Print($"BASETEST anclar accion={anchorRan} anclada={anchored} " +
                 $"zona=\"{zoneAnchored}\" motivo=\"{anchorReason}\" ok={anchorOk}");

        // 2. Guardar y cargar por el mismo servicio que las teclas F5 y F9, en
        // un archivo temporal que se borra al terminar.
        string path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ors-basetest-{System.Guid.NewGuid():N}",
            "partida.json");

        string json;
        FlightSimulator loaded;

        try
        {
            SaveGameService.Save(sim, path);
            json = System.IO.File.ReadAllText(path);
            loaded = SaveGameService.LoadFile(path, system);
        }
        finally
        {
            string? folder = System.IO.Path.GetDirectoryName(path);
            if (folder is not null && System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.Delete(folder, recursive: true);
            }
        }

        PartInstance loadedModule = loaded.Vessel.Parts.Single(p => p.Definition.Id == "base_core_2x2");
        double positionError = (loaded.RigidBody.Position - sim.RigidBody.Position).Magnitude;
        bool fileHasField = json.Contains("\"IsAnchored\": true", System.StringComparison.Ordinal);
        bool loadedAnchored = loaded.Vessel.IsAnchored;
        bool loadedMode = loaded.Mode == FlightMode.Landed;
        bool loadedBody = loaded.CurrentBody.CodeName == moon.CodeName;
        string? zoneLoaded = ZoneName(loaded.Vessel, loadedModule);

        bool saveOk = fileHasField
                      && loadedAnchored
                      && loadedMode
                      && loadedBody
                      && positionError < 1e-6
                      && zoneLoaded == "Soltar base";

        GD.Print($"BASETEST guardado archivo={fileHasField} anclada={loadedAnchored} " +
                 $"modo={loaded.Mode} cuerpo={loaded.CurrentBody.CodeName} " +
                 $"posicion_error={positionError:0.000000} zona=\"{zoneLoaded}\" ok={saveOk}");

        // 3. Servicio por la accion real del Alt + clic, con la flota a la
        // vista. La segunda nave es una visitante apoyada a menos de 5 m del
        // centro de masa de la base y con el tanque casi vacio: es el caso que
        // el jugador resuelve acercandose a una base anclada.
        var visitor = new Vessel("Visitante");
        visitor.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        PartInstance visitorTank = visitor.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);

        // Combustible bajo: la visitante llega con lo justo. Se deja asi por el
        // mismo camino con que la escena arma una nave, sobre la pieza, y la
        // masa se recalcula desde las piezas en vez de escribirse a mano.
        const double visitorFuel = 0.5;
        visitorTank.SetAmount(ResourceId.Fuel, visitorFuel);
        visitor.RecalculateMassProperties();

        // Tres metros de separacion sobre el suelo: la distancia se mide entre
        // centros de masa apoyados al mismo radio, asi que es la cuerda entre
        // los dos angulos y vale la separacion horizontal.
        double visitorAngle = 3.0 / moon.Radius;
        double visitorTerrain = system.TerrainHeightAt(moon, visitorAngle);
        var visitorSim = new FlightSimulator(
            system,
            visitor,
            moon,
            new OrbitalState(
                0,
                Vec2d.FromAngle(visitorAngle, moon.Radius + visitorTerrain + 0.5),
                Vec2d.Zero));

        // El descenso y el contacto son del simulador, como en la base.
        for (int i = 0; i < 400 && visitorSim.Mode != FlightMode.Landed; i++)
        {
            visitorSim.AdvancePhysics(frame);
        }

        bool visitorLanded = visitorSim.Mode == FlightMode.Landed;

        // La flota es el unico dato del nucleo que conoce a la base y a la
        // visitante a la vez, y es lo que la escena le pasa al Alt + clic.
        var fleet = new VesselFleet(system);
        fleet.Adopt(sim);
        fleet.Adopt(visitorSim);

        double serviceDistance = (visitorSim.RigidBody.Position - sim.RigidBody.Position).Magnitude;

        // La zona elige el servicio por estado: con la visitante danada ofrece
        // reparar, y solo cuando queda sana ofrece reabastecer. Se repara con la
        // misma accion que pulsa el jugador, las veces que haga falta.
        string? zoneFirst = ZoneName(vessel, module, sim, fleet);
        double integrityBefore = visitor.Parts.Where(part => part.Attached).Min(part => part.Integrity);
        int repairs = 0;

        while (repairs < 20 && ZoneName(vessel, module, sim, fleet) == "Reparar desde base")
        {
            ActivationZones.TryActivate(vessel, module, sim, fleet, out _);
            repairs++;
        }

        double integrityAfter = visitor.Parts.Where(part => part.Attached).Min(part => part.Integrity);
        bool repaired = integrityAfter > integrityBefore;
        string? zoneService = ZoneName(vessel, module, sim, fleet);

        double baseFuelBefore = vessel.FuelMass;
        double visitorFuelBefore = visitor.FuelMass;
        double pairMassBefore = vessel.TotalMass + visitor.TotalMass;

        // La accion que dispara el Alt + clic sobre el modulo de base. No se
        // llama a BaseRules: se pide la zona como la pide la escena.
        bool refuelRan = ActivationZones.TryActivate(vessel, module, sim, fleet, out string refuelReason);

        double serviceMoved = visitor.FuelMass - visitorFuelBefore;
        bool anchoredAfterService = vessel.IsAnchored;
        bool massKept = System.Math.Abs(pairMassBefore - (vessel.TotalMass + visitor.TotalMass)) < 1e-9;
        bool fuelKept = System.Math.Abs(vessel.FuelMass - (baseFuelBefore - serviceMoved)) < 1e-9;

        bool serviceOk = visitorLanded
                         && serviceDistance <= BaseRules.MaxServiceDistance
                         && zoneFirst == "Reparar desde base"
                         && repaired
                         && zoneService == "Reabastecer desde base"
                         && refuelRan
                         && refuelReason.Length == 0
                         && serviceMoved > 0.0
                         && visitor.FuelMass > visitorFuelBefore
                         && fuelKept
                         && massKept
                         && anchoredAfterService;

        GD.Print($"BASETEST servicio distancia={serviceDistance:0.00} m apoyada={visitorLanded} " +
                 $"zona_inicial=\"{zoneFirst}\" reparaciones={repairs} integridad={integrityBefore:0.00}->{integrityAfter:0.00} " +
                 $"zona=\"{zoneService}\" accion={refuelRan} motivo=\"{refuelReason}\" " +
                 $"combustible={visitorFuelBefore:0.00}->{visitor.FuelMass:0.00} t " +
                 $"base={baseFuelBefore:0.00}->{vessel.FuelMass:0.00} t " +
                 $"masa={pairMassBefore:0.00}/{vessel.TotalMass + visitor.TotalMass:0.00} t " +
                 $"anclada={anchoredAfterService} ok={serviceOk}");

        // 4. Fuera de alcance: el modulo ya no ofrece un servicio que no puede
        // ocurrir, porque eso le costaba al jugador la unica accion que suelta
        // la base. La zona vuelve a ofrecer soltar. El motivo de distancia
        // sigue existiendo y se ejerce por la primitiva, que es la duena de la
        // regla. Se reubica la visitante apoyada, por el mismo camino con que la
        // persistencia restaura un vuelo, sin volver a simular el descenso.
        double farAngle = 6.0 / moon.Radius;
        double farTerrain = system.TerrainHeightAt(moon, farAngle);
        visitorSim.RestoreState(
            visitorSim.Time,
            Vec2d.FromAngle(farAngle, moon.Radius + farTerrain),
            Vec2d.Zero,
            farAngle,
            FlightMode.Landed,
            0);

        double farDistance = (visitorSim.RigidBody.Position - sim.RigidBody.Position).Magnitude;
        double visitorFuelBeforeReject = visitor.FuelMass;
        double baseFuelBeforeReject = vessel.FuelMass;

        string? zoneFar = ZoneName(vessel, module, sim, fleet);
        bool canServeFar = BaseRules.CanServe(sim, visitorSim, out string farReason);

        bool rejectOk = farDistance > BaseRules.MaxServiceDistance
                        && zoneFar == "Soltar base"
                        && !canServeFar
                        && farReason.Contains("máximo es 5 m", System.StringComparison.Ordinal)
                        && System.Math.Abs(visitor.FuelMass - visitorFuelBeforeReject) < 1e-9
                        && System.Math.Abs(vessel.FuelMass - baseFuelBeforeReject) < 1e-9
                        && vessel.IsAnchored;

        GD.Print($"BASETEST rechazo distancia={farDistance:0.00} m zona=\"{zoneFar}\" " +
                 $"servicio={canServeFar} ok={rejectOk}");
        GD.Print($"BASETEST rechazo motivo=\"{farReason}\" ok={rejectOk}");

        // 5. Soltar por la accion del jugador: la misma variante que ejecuta el
        // Alt + clic de la escena, la que lleva la flota. La visitante sigue
        // fuera de alcance, asi que la zona no ofrece servicio: ofrece soltar,
        // y la suelta cierra el ciclo sin trucos.
        //
        // La llamada pasa por un delegado de la firma con flota y se cuenta:
        // la variante sin flota daria esta misma suelta hoy, asi que sin la
        // cuenta nadie notaria la vuelta atras. Si el paso deja de pasar por el
        // delegado, la cuenta queda en cero y el autotest falla.
        int fleetInvocations = 0;
        FleetActivation releaseByFleet =
            (Vessel v, PartInstance p, FlightSimulator s, VesselFleet f, out string r) =>
            {
                fleetInvocations++;
                return ActivationZones.TryActivate(v, p, s, f, out r);
            };

        string? zoneBeforeRelease = ZoneName(vessel, module, sim, fleet);
        bool releaseRan = releaseByFleet(vessel, module, sim, fleet, out string releaseReason);
        bool viaFleet = fleetInvocations == 1;
        bool releasedAnchored = vessel.IsAnchored;
        string? zoneReleased = ZoneName(vessel, module, sim, fleet);

        bool releaseOk = viaFleet
                         && zoneBeforeRelease == "Soltar base"
                         && releaseRan
                         && releaseReason.Length == 0
                         && !releasedAnchored
                         && zoneReleased == "Anclar base";

        GD.Print($"BASETEST soltar zona_antes=\"{zoneBeforeRelease}\" via_flota={viaFleet} " +
                 $"accion={releaseRan} anclada={releasedAnchored} " +
                 $"zona=\"{zoneReleased}\" motivo=\"{releaseReason}\" ok={releaseOk}");

        bool ok = dryGround && landed && structureOk && !anchoredBefore && zoneBefore == "Anclar base"
                  && anchorOk && saveOk && serviceOk && rejectOk && releaseOk;

        GD.Print(ok ? "BASETEST OK" : "BASETEST FALLIDO");

        return ok ? 0 : 1;
    }

    /// <summary>
    /// Firma de la variante de <see cref="ActivationZones.TryActivate"/> que
    /// lleva la flota, que es la que ejecuta el Alt + clic de la escena
    /// (<c>Main.cs</c> le pasa su flota). La suelta del autotest pasa por un
    /// delegado de este tipo y la invocación se cuenta: la variante sin flota
    /// produce hoy la misma suelta, así que sin la cuenta la vuelta atrás
    /// pasaría inadvertida.
    /// </summary>
    private delegate bool FleetActivation(
        Vessel vessel,
        PartInstance part,
        FlightSimulator simulator,
        VesselFleet fleet,
        out string reason);

    /// <summary>
    /// Nombre de la accion que la zona de la pieza ofrece ahora, o null si la
    /// pieza no ofrece ninguna. Es el mismo texto que el Alt + clic muestra al
    /// jugador, asi que se lee de la zona del nucleo y no de una copia local.
    /// </summary>
    private static string? ZoneName(Vessel vessel, PartInstance part)
        => ActivationZones.Zones(vessel)
            .FirstOrDefault(zone => ReferenceEquals(zone.Part, part))?.Name;

    /// <summary>
    /// Nombre de la accion que la zona de la pieza ofrece con el vuelo y la
    /// flota a la vista. Es la variante que usa el Alt + clic en la escena, y la
    /// unica que puede ofrecer el reabastecimiento: sin flota el modulo de base
    /// no tiene nave visitante a quien servir.
    /// </summary>
    private static string? ZoneName(
        Vessel vessel,
        PartInstance part,
        FlightSimulator simulator,
        VesselFleet fleet)
        => ActivationZones.Zones(vessel, simulator, fleet)
            .FirstOrDefault(zone => ReferenceEquals(zone.Part, part))?.Name;
}
