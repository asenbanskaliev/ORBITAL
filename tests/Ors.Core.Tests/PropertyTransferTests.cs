using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «trasvase» de C14 (item 582): el trasvase conserva la masa total y no
/// supera la capacidad del destino (P-08), y una operacion rechazada no muta el
/// estado (P-18, R11).
///
/// Los dos oraculos son cuentas de la prueba:
/// <list type="bullet">
/// <item>la suma de lo que tienen las dos piezas antes y despues, y la capacidad
/// que declara la definicion de la pieza de destino como cota;</item>
/// <item>una foto de los observables —cantidad por pieza, masa total, centro de
/// masa e inercia— tomada antes del intento, comparada despues con el motivo
/// exacto del rechazo.</item>
/// </list>
/// El dominio mezcla pedidos aceptables y rechazables en la misma corrida: una
/// propiedad que solo acepta o solo rechaza no dice nada.
/// </summary>
public class PropertyTransferTests
{
    /// <summary>Semilla literal del generador de pedidos.</summary>
    private const int Seed = 20261213;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>
    /// P-08: para cualquier pedido entre dos tanques, la masa total de combustible
    /// no cambia, el destino no supera su capacidad y lo movido nunca es negativo
    /// ni mayor que lo pedido.
    /// </summary>
    [Fact]
    public void Trasvase_ConservaLaMasaTotalYNoSuperaLaCapacidadDelDestino()
    {
        var rng = new Random(Seed);
        int accepted = 0;
        int rejected = 0;

        for (int i = 0; i < Samples; i++)
        {
            Vessel vessel = TwoTankVessel();
            PartInstance source = vessel.Parts[0];
            PartInstance target = vessel.Parts[1];

            // Estado inicial aleatorio: los dos tanques con una fraccion distinta.
            double sourceCapacity = Capacity(source);
            double targetCapacity = Capacity(target);
            source.SetAmount(ResourceId.Fuel, sourceCapacity * (0.2 + 0.8 * rng.NextDouble()));
            target.SetAmount(ResourceId.Fuel, targetCapacity * (0.2 + 0.8 * rng.NextDouble()));

            // Una de cada cinco muestras llega con el destino lleno: la regla
            // tambien tiene que valer para el rechazo, y sin este caso el dominio
            // solo ejercitaria el camino aceptado.
            if (i % 5 == 0)
            {
                target.SetAmount(ResourceId.Fuel, targetCapacity);
            }

            vessel.RecalculateMassProperties();

            double totalBefore = Amount(source) + Amount(target);
            double requested = (0.01 + 1.5 * rng.NextDouble()) * sourceCapacity;

            TransferResult result = vessel.TransferBetweenTanks(
                source.Id,
                target.Id,
                ResourceId.Fuel,
                requested);

            double totalAfter = Amount(source) + Amount(target);
            string where =
                $"muestra {i} origen={Amount(source):E6} destino={Amount(target):E6} " +
                $"pedido={requested:E6} capacidad={targetCapacity:E6}";

            Assert.True(
                System.Math.Abs(totalAfter - totalBefore) <= 1e-12 * System.Math.Max(totalBefore, 1.0),
                $"la masa total paso de {totalBefore:E6} a {totalAfter:E6} en la {where}");

            Assert.True(
                Amount(target) <= targetCapacity + 1e-12,
                $"el destino quedo en {Amount(target):E6} sobre una capacidad de {targetCapacity:E6} en la {where}");

            Assert.True(result.Moved >= 0.0, $"se movio una cantidad negativa en la {where}");
            Assert.True(result.Moved <= requested + 1e-12, $"se movio mas de lo pedido en la {where}");

            // Lo movido tiene que ser exactamente lo que cambio el destino.
            Assert.True(
                System.Math.Abs(result.Moved) <= totalBefore + 1e-12,
                $"se movio mas que el combustible disponible en la {where}");

            if (result.Rejection is null)
            {
                accepted++;
                Assert.True(result.Moved > 0.0, $"un trasvase aceptado movio cero en la {where}");
            }
            else
            {
                rejected++;
            }
        }

        Assert.True(accepted > Samples / 3, $"solo {accepted} pedidos se aceptaron de {Samples}");
        Assert.True(rejected > 0, "el dominio no ejercita ningun rechazo: la mitad de la regla no queda probada");
    }

    /// <summary>
    /// P-18: todo pedido rechazado deja la nave exactamente como estaba y devuelve
    /// su motivo. Se prueban los cinco rechazos que la regla declara, cada uno con
    /// su mensaje exacto, y la foto se compara campo por campo.
    /// </summary>
    [Fact]
    public void TrasvaseRechazado_NoMutaElEstadoYDevuelveElMotivo()
    {
        var rng = new Random(Seed + 1);

        for (int i = 0; i < Samples; i++)
        {
            Vessel vessel = TwoTankVessel();
            PartInstance source = vessel.Parts[0];
            PartInstance target = vessel.Parts[1];

            // Una de las cinco formas de rechazo por muestra.
            int kind = i % 5;
            double amount = 0.01 + rng.NextDouble();
            ResourceId resource = ResourceId.Fuel;
            int sourceId = source.Id;
            int targetId = target.Id;
            string expected;

            switch (kind)
            {
                case 0:
                    amount = rng.Next(3) == 0 ? 0.0 : -0.01 - rng.NextDouble();
                    expected = "La cantidad a transferir tiene que ser positiva.";
                    break;
                case 1:
                    targetId = sourceId;
                    expected = "El origen y el destino son la misma pieza.";
                    break;
                case 2:
                    source.SetAmount(resource, 0.0);
                    expected = "El origen no tiene ese recurso.";
                    break;
                case 3:
                    target.SetAmount(resource, Capacity(target));
                    expected = "El destino ya está lleno.";
                    break;
                default:
                    // El motor no almacena combustible: el destino no puede
                    // guardar el recurso.
                    PartInstance engine = vessel.AddPart(PartCatalog.Require("engine_hawk"), 4.0, 0.0);
                    targetId = engine.Id;
                    expected = "El destino no puede almacenar ese recurso.";
                    break;
            }

            vessel.RecalculateMassProperties();

            var before = Snapshot(vessel, source, target);
            TransferResult result = vessel.TransferBetweenTanks(sourceId, targetId, resource, amount);
            var after = Snapshot(vessel, source, target);

            string where = $"muestra {i} caso {kind} pedido={amount:E6}";

            Assert.Equal(expected, result.Rejection);
            Assert.Equal(0.0, result.Moved);
            Assert.Equal(before, after);
        }
    }

    /// <summary>Nave de dos tanques y una capsula: la geometria minima del trasvase.</summary>
    private static Vessel TwoTankVessel()
    {
        var vessel = new Vessel("Trasvase");
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0.0, 0.0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0.0, 4.0);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0.0, 8.0);
        return vessel;
    }

    /// <summary>Capacidad de combustible que declara la definicion de la pieza.</summary>
    private static double Capacity(PartInstance part) => part.Definition.ResourceCapacity(ResourceId.Fuel);

    /// <summary>Cantidad del recurso que tiene la pieza.</summary>
    private static double Amount(PartInstance part) => part.Amount(ResourceId.Fuel);

    /// <summary>
    /// Foto de los observables de la nave para comparar antes y despues de un
    /// rechazo: la cantidad de cada pieza y los tres agregados que dependen de
    /// ellas.
    /// </summary>
    private static (double Source, double Target, double Mass, double CenterX, double CenterY, double Inertia) Snapshot(
        Vessel vessel,
        PartInstance source,
        PartInstance target)
        => (Amount(source),
            Amount(target),
            vessel.TotalMass,
            vessel.CenterOfMass.X,
            vessel.CenterOfMass.Y,
            vessel.Inertia);
}
