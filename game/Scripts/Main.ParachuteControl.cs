using System;
using System.Linq;
using Ors.Core.Physics;
using Ors.Core.Settings;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private Hud.FlightParachuteChoice ReadFlightParachute()
    {
        if (_renderer is null || _paused || (_sandboxPanel?.IsOpen ?? false)
            || _renderer.MapMode || _renderer.SystemView
            || _sim.Mode is not (FlightMode.Physics or FlightMode.OnRails)
            || _sim.VerticalSpeed >= 0)
        {
            return default;
        }

        bool hasClosed = _vessel.HasUndeployedParachute;
        if (!hasClosed && !_vessel.Parts.Any(p => p.Attached && p.Definition.HasParachute && p.ParachuteDeployed))
            return default;
        if (!hasClosed)
            return new(true, true, null);
        ParachuteCheck check = ParachuteRules.CanDeploy(_sim);
        return new(true, false, check.CanDeploy ? null : FlightParachuteReason(check.Reason));
    }

    private void UseFlightParachute()
    {
        // La interfaz solo informa. F y el clic siguen ejecutando exactamente
        // la misma comprobación de densidad, estado y velocidad del núcleo.
        if (ReadFlightParachute() is not { Visible: true, Deployed: false, BlockedReason: null })
            return;
        if (ApplyParachuteKey(KeyMap.KeyFor(KeyAction.Parachute), _vessel, _sim, out string message))
            _hud.ShowMessage(LocalizeFlightParachuteNotice(message));
    }

    private static string LocalizeFlightParachuteNotice(string message)
    {
        const string rejected = "No se puede desplegar: ";
        if (Localization.Current != Language.English)
            return message == "Paracaidas desplegados." ? "Paracaídas desplegados." : message;
        if (message == "Paracaidas desplegados.")
            return "Parachutes deployed.";
        if (message.StartsWith(rejected, StringComparison.Ordinal))
            return "Cannot deploy: " + FlightParachuteReason(message[rejected.Length..]);
        return message;
    }

    private static string FlightParachuteReason(string reason)
    {
        if (Localization.Current != Language.English)
            return reason;
        // La regla actual es dueña de motivos y cifras. Traducir las frases
        // aquí mantiene el guardia en el núcleo: no recalcula umbrales.
        return reason switch
        {
            "la nave está destruida" => "the vessel is destroyed",
            "la nave está apoyada en el suelo" => "the vessel is on the ground",
            "no hay ningún paracaídas unido sin desplegar" => "no attached parachutes remain undeployed",
            "el cuerpo actual no tiene atmósfera" => "this body has no atmosphere",
            "el aire es demasiado tenue para desplegar el paracaídas" => "the air is too thin to deploy",
            _ => reason.Replace("velocidad relativa al aire de ", "airspeed ", StringComparison.Ordinal)
                .Replace(" supera el máximo de ", " exceeds the maximum of ", StringComparison.Ordinal)
                .Replace(" queda por debajo del mínimo de ", " is below the minimum of ", StringComparison.Ordinal),
        };
    }
}
