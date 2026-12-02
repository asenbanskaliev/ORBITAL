using Ors.Core.Numerics;
using Ors.Core.Parts;
using Ors.Core.World;

namespace Ors.Core.Tests;

/// <summary>
/// Constructores de naves de prueba. Se usan en varias suites, por eso viven
/// en un solo lugar: si cambia el balance del catalogo, se ajusta aca.
/// </summary>
internal static class TestVessels
{
    /// <summary>
    /// Velocidad con la que la superficie del cuerpo acompaña su rotacion en la
    /// posicion indicada, en m/s: la co-rotacion.
    ///
    /// Es la velocidad inicial de una nave que ya viaja con el suelo. Sin ella,
    /// una nave quieta sobre la Tierra queda deslizando a unos 46 m/s contra el
    /// terreno y el contacto se mide como un choque: la prueba de un descenso
    /// suave tiene que arrancar acompañando la rotacion, que es lo que hace un
    /// descenso vertical real.
    /// </summary>
    public static Vec2d SurfaceVelocity(CelestialBody body, Vec2d position)
    {
        if (body.RotationPeriod == 0)
        {
            return Vec2d.Zero;
        }

        double angular = System.Math.Tau / body.RotationPeriod;
        return new Vec2d(-angular * position.Y, angular * position.X);
    }

    /// <summary>
    /// Angulo de un punto de tierra firme, para pruebas que necesitan suelo seco.
    ///
    /// La Tierra del sistema por defecto tiene mar, asi que un angulo fijo no
    /// garantiza suelo: se busca el primero que quede sobre el nivel del agua.
    /// </summary>
    public static double DryAngle(Ors.Core.World.SolarSystem system, Ors.Core.World.CelestialBody body)
    {
        for (int i = 0; i < 720; i++)
        {
            double angle = i * System.Math.Tau / 720.0;

            if (!system.IsWaterAt(body, angle))
            {
                return angle;
            }
        }

        throw new InvalidOperationException($"El cuerpo '{body.CodeName}' no tiene ningun punto seco.");
    }

    /// <summary>
    /// Cohete de una etapa: Hawk (2x2) + tanque 2x4 + capsula.
    /// Masa cargada 27,5 t, masa seca 9,5 t, empuje 120 t.
    /// </summary>
    public static Vessel SingleStage()
    {
        var vessel = new Vessel("Monetapa");
        vessel.AddPart(PartCatalog.Require("engine_hawk"), 0, 0);
        vessel.AddPart(PartCatalog.Require("tank_2x4"), 0, 2);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 6);
        vessel.SetEngines(true);
        return vessel;
    }

    /// <summary>
    /// Cohete de dos etapas separadas por un separador.
    /// Etapa 0: Hawk + dos tanques 2x4. Etapa 1: Kolibri + tanque 2x4 + capsula.
    /// Masa cargada 68,40 t, empuje de despegue 120 t (TWR 1.76). El separador
    /// subió de 0,18 a 0,40 t con el item 398.
    ///
    /// El layout sale del unico origen del nucleo
    /// (<see cref="Ors.Core.Parts.SampleVessel.TwoStage"/>) y no se escribe aca:
    /// el banco de balance y el juego tienen que medir el mismo vehiculo
    /// (TODO.md, item 255).
    /// </summary>
    public static Vessel TwoStage() => Ors.Core.Parts.SampleVessel.TwoStage();
}
