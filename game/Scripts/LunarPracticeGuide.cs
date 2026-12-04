using System;
using System.IO;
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
    private static bool _moonDeparture;
    private static string? _helpProfile;
    private static bool _helpVisible = true;

    internal static bool HelpVisible
    {
        get
        {
            string profile = GameFlow.UserDataDir;
            if (string.Equals(profile, _helpProfile, StringComparison.Ordinal))
                return _helpVisible;
            _helpProfile = profile;
            _helpVisible = true; // perfiles anteriores y nuevos conservan la ayuda
            try
            {
                string path = Path.Combine(profile, "guia-vuelo.txt");
                if (File.Exists(path))
                    _helpVisible = File.ReadAllText(path).Trim() != "off";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Godot.GD.PushWarning("No se pudo leer la preferencia de guía.");
            }
            return _helpVisible;
        }
    }

    internal static bool ToggleHelp()
    {
        bool next = !HelpVisible;
        string folder = GameFlow.UserDataDir;
        string path = Path.Combine(folder, "guia-vuelo.txt");
        string pathAux = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(pathAux, next ? "on\n" : "off\n");
            File.Move(pathAux, path, overwrite: true);
            _helpVisible = next;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(pathAux); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    internal static bool Enabled { get; private set; }

    internal static void SetEnabled(bool enabled)
    {
        Enabled = enabled;
        _observed = null;
        _seenMoonAirborne = false;
        _seenMoonTouch = false;
        _moonDeparture = false;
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

    internal static string TelemetryLine(FlightSimulator flight, CelestialBody? target, TransferPlan? plan,
        bool mapOpen = false, bool ascendingWithPilot = false, bool canSeparate = false)
    {
        if (!Enabled) return string.Empty;
        if (!ReferenceEquals(_observed, flight))
        {
            _observed = flight;
            _seenMoonAirborne = false;
            _seenMoonTouch = false;
            _moonDeparture = false;
        }

        string body = flight.CurrentBody.CodeName;
        bool orbit = flight.CurrentOrbit is { IsClosed: true } path
            && path.Periapsis > flight.CurrentBody.Radius + Math.Max(0, flight.CurrentBody.AtmosphereHeight);
        if (body == "Moon")
        {
            if (flight.Mode == FlightMode.Landed)
                _seenMoonTouch = true;
            if (flight.Mode is FlightMode.Physics or FlightMode.OnRails)
            {
                _seenMoonAirborne = true;
                _moonDeparture |= _seenMoonTouch || ascendingWithPilot
                    || (flight.AltitudeAboveSeaLevel < 5_000 && flight.VerticalSpeed > 1);
            }
        }

        // La tarjeta del mapa tiene prioridad allí. La opción de ayuda nunca
        // cambia Enabled: deben sobrevivir todos los mandos de esta práctica.
        if (!HelpVisible || mapOpen)
            return string.Empty;

        string hint;
        if (flight.Mode == FlightMode.Destroyed)
            hint = Text("Consulta la recuperación del vuelo.", "See flight recovery.");
        else if (body == "Moon")
        {
            if (flight.Mode == FlightMode.Landed)
                hint = Text("Pulsa «Despegar de la Luna».", "Select “Lift off from the Moon.”");
            else if (ascendingWithPilot)
                hint = Text("Ascenso asistido en curso.", "Assisted ascent in progress.");
            else if (_moonDeparture && orbit)
                hint = Text("Abre el mapa para preparar el regreso.", "Open the map to prepare the return.");
            else if (_moonDeparture)
                hint = Text("Establece una órbita lunar con los mandos de vuelo.", "Establish lunar orbit with the flight controls.");
            else if (orbit && canSeparate)
                hint = Text("Pulsa «Separar etapa».", "Select “Separate stage.”");
            else if (orbit)
                hint = Text("Abre el mapa para revisar la aproximación lunar.", "Open the map to review the lunar approach.");
            else
                hint = Text("Frena antes del contacto lunar.", "Brake before lunar contact.");
        }
        else if (body == "Earth")
        {
            if (flight.Mode == FlightMode.Splashed)
                hint = Text("Amerizaje: contacto en agua.", "Splashdown: water contact.");
            else if (_seenMoonAirborne && flight.Mode == FlightMode.Landed && flight.LastImpactSpeed > 0)
                hint = Text("Contacto en tierra; la ruta probada amerizó.", "Ground contact; the tested route splashed down.");
            else if (flight.Mode == FlightMode.Landed)
                hint = Text("Despega para buscar una órbita terrestre.", "Lift off to reach Earth orbit.");
            else if (_seenMoonAirborne && canSeparate && flight.VerticalSpeed < 0)
                hint = Text("Pulsa «Separar etapa» para preparar la reentrada.", "Select “Separate stage” to prepare for re-entry.");
            else if (_seenMoonAirborne && flight.Vessel.DeployedParachuteArea > 0)
                hint = Text("Campanas abiertas: vigila el descenso.", "Chutes open: monitor the descent.");
            else if (_seenMoonAirborne && ParachuteRules.CanDeploy(flight).CanDeploy)
                hint = Text("Pulsa «Desplegar paracaídas».", "Select “Deploy parachutes.”");
            else if (_seenMoonAirborne && flight.AltitudeAboveSeaLevel > flight.CurrentBody.AtmosphereHeight)
                hint = Text("Abre el mapa para revisar la aproximación terrestre.", "Open the map to review the Earth approach.");
            else if (_seenMoonAirborne)
                hint = Text("Vigila la orientación del escudo.", "Watch the shield alignment.");
            else if (orbit)
                hint = target?.CodeName == "Moon" && plan is { HasWindow: true }
                    ? Text("Consulta la propuesta lunar en el mapa.", "Review the lunar proposal on the map.")
                    : Text("Abre el mapa para elegir la Luna.", "Open the map to select the Moon.");
            else
                hint = Text("Sube y establece una órbita terrestre.", "Climb and establish Earth orbit.");
        }
        else
            hint = Text("Abre el mapa para consultar la trayectoria.", "Open the map to check your path.");

        return "\n" + Text("Práctica: ", "Practice: ") + hint;
    }
}
