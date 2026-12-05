using System;
using System.Linq;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

// Lecturas de la escena, sólo en el banco; no cambia ninguna acción.
public partial class Main
{
    internal FlightMode AuditMode => _sim.Mode;
    internal double AuditAltitude => _sim.AltitudeAboveSeaLevel;
    internal double AuditGroundHeight => _sim.Altitude;
    internal string AuditExpectedAltitudeText => Hud.AltitudeLine(_sim.Altitude);
    internal string AuditExpectedSurfacePause => Hud.PauseStatusLine(
        _sim.Altitude, _sim.Speed, _sim.CurrentOrbit, _sim.CurrentBody.Radius);
    internal string AuditBody => _sim.CurrentBody.CodeName;
    internal double AuditImpact => _sim.LastImpactSpeed;
    internal double AuditOrbitalSpeed => _sim.Speed;
    internal double AuditMapMotion => _sim.RigidBody.Velocity.Magnitude;
    internal double AuditGroundRotationSpeed => CoRotation.VelocityAt(
        _sim.CurrentBody, _sim.RigidBody.Position).Magnitude;

    // Prepara un escenario de caída corta para probar presentación, no una
    // misión. F9 usa después la carga normal y la física hace el contacto.
    internal void AuditWriteContactFixture(bool water, bool terrestrialSoil = false)
    {
        var body = _system.Require(water || terrestrialSoil ? "Earth" : "Moon");
        double angle = Enumerable.Range(0, 720).Select(i => i * Math.PI / 360.0)
            .First(candidate => _system.IsWaterAt(body, candidate) == water);
        var up = Vec2d.FromAngle(angle);
        var pos = up * (_system.SurfaceRadiusAt(body, angle) + 1.0);
        var velocity = CoRotation.VelocityAt(body, pos) - up;
        var vessel = new Vessel(water ? "QA agua" : "QA suelo lunar");
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var falling = new FlightSimulator(_system, vessel, body, new OrbitalState(0, pos, velocity));
        falling.RigidBody.Angle = angle - Math.PI / 2.0;
        SaveGameService.Save(falling, GameFlow.SavePath);
    }

    internal bool AuditMap => _renderer.MapMode;
    internal bool AuditPaused => _pause.IsOpen;
    internal string AuditMessage => _hud.MessageText;
    internal (int Rows, float Width, float Height, float Opacity) AuditTelemetry
    {
        get
        {
            if (_hud.FindChild("FlightReadings", true, false) is Godot.PanelContainer { Visible: true } card)
            {
                var painted = card.GetThemeStylebox("panel") as Godot.StyleBoxFlat;
                return (2, card.Size.X, card.Size.Y, painted?.BgColor.A ?? 0);
            }
            var (text, _) = _hud.MeasureTelemetry();
            var (strip, color) = _hud.MeasureTelemetryStrip();
            return (text.Split('\n').Length, strip.Size.X, strip.Size.Y, color.A);
        }
    }
}
