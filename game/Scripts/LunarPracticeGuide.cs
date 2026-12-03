using System.Linq;
using Ors.Core.Career;
using Ors.Core.Physics;
using Ors.Core.Orbital;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

/// <summary>Ayuda voluntaria de esta sesión; sólo observa el vuelo y no guarda progreso.</summary>
internal static class LunarPracticeGuide
{
    private static FlightSimulator? _observed;
    private static bool _seenMoonAirborne;
    private static bool _seenMoonTouch;

    internal static bool Enabled { get; private set; }

    internal static void SetEnabled(bool enabled)
    {
        Enabled = enabled;
        _observed = null;
        _seenMoonAirborne = false;
        _seenMoonTouch = false;
    }

    internal static string Text(string es, string en) => Localization.Current == Language.English ? en : es;

    internal static string Recipe(CareerState career)
    {
        string[] pieces = { "engine_frontier", "tank_4x8" };
        var upgrades = new[] { UpgradeTree.Find("upgrade_thermal")!, UpgradeTree.Find("upgrade_staging")! };
        int initialCost = pieces.Sum(CareerRules.PriceOf) + upgrades.Sum(item => item.Cost);
        int missingCost = pieces.Where(id => !CareerRules.IsUnlocked(career, id)).Sum(CareerRules.PriceOf)
            + upgrades.Where(item => !CareerUpgrades.IsPurchased(career, item.Id)).Sum(item => item.Cost);
        double missingFunds = System.Math.Max(0, missingCost - career.Funds);
        string tip = missingFunds > 0
            ? string.Format(Text("Faltan {0:0} créditos: gana el premio normal de una salida con piezas iniciales.",
                "Short by {0:0} credits: earn the ordinary payout by flying with starter parts."), missingFunds)
            : Text("Con saldo suficiente, compra las opciones que falten desde el editor.",
                "With enough funds, buy any missing items in the editor.");
        return Text(
            "Ruta probada: alunizaje, despegue manual y regreso con amerizaje. No es aterrizaje en tierra firme.\n",
            "Tested route: lunar landing, manual liftoff, and return by splashdown. This is not a dry landing.\n")
            + string.Format(Text("Montaje probado: 20 piezas. Desbloqueos desde cero: {0:0}; pendientes: {1:0}. ",
                "Tested build: 20 parts. Unlocks from scratch: {0:0}; remaining: {1:0}. "), initialCost, missingCost)
            + tip + "\n"
            + Text("Compra: Frontier 460, tanque 4×8 160, protección térmica 320 y etapas 380.",
                "Buy: Frontier 460, 4×8 tank 160, thermal protection 320 and staging 380.")
            + "\n\n"
            + Text("Plano (x,y), de abajo arriba; desactiva la simetría con X.\n"
                + "• Frontier ×6: y −3, x −6/−4/−2/0/2/4. Tanque 4×8 ×3: y 0, x −6/−2/2. Separador: (−1,8).\n"
                + "• Kolibri ×2: y 9, x −1/0. Tanque 1×2 ×2: y 10, x −1/0. Separador: (−1,12).\n"
                + "• Escudo (−1,13), cápsula (−1,14), paracaídas centrado (−1,16). Con R gira dos campanas 90°: (−1,17) y (0,17), detrás del escudo.\n"
                + "Mandos: M mapa, A/D gira, W/S empuje, T acelera el reloj y R vuelve a tiempo real. La guía no calcula la dirección ni el momento de salida lunar.\n"
                + "Usa Construir cuando quieras. La guía no compra, no pilota, no da premios y sólo dura esta sesión.",
                "Plan (x,y), bottom to top; switch symmetry off with X.\n"
                + "• 6 Frontiers: y −3, x −6/−4/−2/0/2/4. Three 4×8 tanks: y 0, x −6/−2/2. Separator: (−1,8).\n"
                + "• 2 Kolibris: y 9, x −1/0. Two 1×2 tanks: y 10, x −1/0. Separator: (−1,12).\n"
                + "• Shield (−1,13), capsule (−1,14), centered chute (−1,16). Rotate two chutes 90° with R: (−1,17) and (0,17), behind the shield.\n"
                + "Controls: M map, A/D turn, W/S thrust, T speed up time and R return to real time. This guide does not calculate the lunar departure heading or time.\n"
                + "Choose Build when ready. The guide does not buy, fly or award anything and lasts only for this session.");
    }

    internal static string TelemetryLine(FlightSimulator flight, CelestialBody? target, TransferPlan? plan)
    {
        if (!Enabled) return string.Empty;
        if (!object.ReferenceEquals(_observed, flight))
        {
            // Volver desde F5 o un punto reconstruye el simulador. Los pasos
            // anteriores quedan sin observar, en vez de aparentar que se guardaron.
            _observed = flight;
            _seenMoonAirborne = false;
            _seenMoonTouch = false;
        }

        string body = flight.CurrentBody.CodeName;
        bool orbit = flight.CurrentOrbit is { IsClosed: true } path
            && path.Periapsis > flight.CurrentBody.Radius + System.Math.Max(0, flight.CurrentBody.AtmosphereHeight);
        bool protectedStack = flight.Vessel.Stages.Count == 3
            && flight.Vessel.Parts.Any(part => part.Attached && part.StageIndex == 2 && part.Definition.Id == "heat_shield_2x1")
            && flight.Vessel.Parts.Count(part => part.Attached && part.StageIndex == 2 && part.Definition.HasParachute) == 3;
        string hint;
        if (flight.Mode == FlightMode.Destroyed)
            hint = Text("Consulta la recuperación del vuelo.", "See flight recovery.");
        else if (body == "Moon")
        {
            if ((flight.Mode is FlightMode.Physics or FlightMode.OnRails) && flight.Altitude > 1_000)
                _seenMoonAirborne = true;
            if (_seenMoonAirborne && flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0)
                _seenMoonTouch = true;

            hint = flight.Mode == FlightMode.Landed
                ? Text("Enter: despegue lunar manual.", "Enter: manual lunar liftoff.")
                : _seenMoonTouch && orbit && flight.CurrentOrbit!.Periapsis > flight.CurrentBody.Radius + 5_000
                    ? Text("M: verifica trayectoria a Tierra. G no la dirige.", "M: check the path to Earth. G does not guide it.")
                : _seenMoonTouch
                    ? Text("Apoapsis 14–18 km: corta y gira al horizonte.", "Apoapsis 14–18 km: cut thrust and turn horizontal.")
                : orbit
                    ? protectedStack && flight.Vessel.ActiveStageIndex == 0
                        ? Text("Espacio: separa la etapa de traslado.", "Space: separate the transfer stage.")
                        : Text("M: baja el periapsis lunar; frena con W/S.", "M: lower lunar periapsis; slow down with W/S.")
                    : Text("Frena antes del contacto lunar.", "Brake before lunar contact.");
        }
        else if (body == "Earth")
        {
            if (flight.Mode == FlightMode.Splashed)
                hint = Text("Amerizaje: contacto en agua.", "Splashdown: water contact.");
            else if (_seenMoonTouch && flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0)
                hint = Text("Contacto en tierra; la ruta probada amerizó.", "Ground contact; the tested route splashed down.");
            else if (flight.Mode == FlightMode.Landed)
                hint = Text("Enter: despega. Busca una órbita terrestre.", "Enter: launch. Aim for Earth orbit.");
            else if (_seenMoonTouch && flight.AltitudeAboveSeaLevel > flight.CurrentBody.AtmosphereHeight)
                hint = protectedStack && flight.Vessel.ActiveStageIndex == 1
                    && flight.AltitudeAboveSeaLevel > 150_000 && flight.VerticalSpeed < 0
                    && flight.CurrentOrbit is { IsClosed: true } entry
                    && entry.Periapsis > flight.CurrentBody.Radius
                    && entry.Periapsis < flight.CurrentBody.Radius + flight.CurrentBody.AtmosphereHeight
                    ? Text("Espacio: separa el módulo de reentrada.", "Space: separate the reentry module.")
                    : Text("Verifica periapsis y prepara el escudo.", "Check periapsis and prepare the heat shield.");
            else if (_seenMoonTouch)
                hint = flight.Vessel.DeployedParachuteArea > 0
                    ? Text("Campanas abiertas: vigila el descenso.", "Chutes open: monitor the descent.")
                    : ParachuteRules.CanDeploy(flight).CanDeploy
                        ? Text("F: despliega los paracaídas.", "F: deploy the parachutes.")
                        : Text("A/D: escudo al aire; vigila el calor.", "A/D: face the shield into the airflow.");
            else if (orbit)
                hint = target?.CodeName == "Moon"
                    ? plan is { HasWindow: true }
                        ? Text("G: inicia la transferencia lunar.", "G: start the lunar transfer.")
                        : Text("M: todavía no hay una ventana lunar.", "M: no lunar transfer window yet.")
                    : Text("M: abre mapa. Tab: elige la Luna.", "M: map. Tab: select the Moon.");
            else
                hint = Text("Sube y establece una órbita terrestre.", "Climb and establish Earth orbit.");
        }
        else
            hint = Text("Consulta tu cuerpo y trayectoria en M.", "Check your body and trajectory with M.");

        return "\n" + Text("Práctica: ", "Practice: ") + hint;
    }
}
