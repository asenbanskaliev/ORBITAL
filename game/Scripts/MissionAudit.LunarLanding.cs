using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Main
{
    private async Task C22ProbeLunarLanding(SceneTree tree, FlightSimulator flight, double isp,
        int expectedAttached = 13, double reserveMinimum = 650.0, double reserveAtTouchdown = 0)
    {
        var moon = flight.CurrentBody;
        double fuel = flight.Vessel.FuelMass;
        double dry = flight.Vessel.TotalMass - fuel;
        double reserve = isp * MathUtil.G0 * Math.Log(flight.Vessel.TotalMass / dry);
        var originalParts = flight.Vessel.Parts.Where(part => part.Attached).ToArray();
        int collectionCount = flight.Vessel.Parts.Count;
        GD.Print(FormattableString.Invariant(
            $"MOONLANDTST BUDGET body={moon.CodeName} fuel={fuel:F3} dry={dry:F3} dv={reserve:F3} minimum={reserveMinimum:F0}"));
        C22RequireFlight(moon.CodeName == "Moon" && moon.Atmosphere is null && double.IsFinite(reserve)
            && !_sim.Sandbox.Any && !Piloting && reserve >= reserveMinimum && originalParts.Length == expectedAttached
            && originalParts.All(part => part.Attached && part.Integrity > 0),
            "No se ordeno descender: el presupuesto medido o el estado de la nave no permite probar un contacto seguro.");
        GD.Print(FormattableString.Invariant($"MOONLANDTST RESERVE OK dv={reserve:F3} fuel={fuel:F3}"));

        Key? turn = null;
        Key? throttle = null;
        void SetKey(ref Key? held, Key? next)
        {
            if (held == next) return;
            if (held is Key released) C22MissionPress(released, false);
            if (next is Key pressed) C22MissionPress(pressed, true);
            held = next;
        }
        double Steer(Vec2d vector)
        {
            double tilt = MathUtil.NormalizeAngle(vector.AngleRadians - Math.PI / 2.0 - flight.RigidBody.Angle);
            double predict = tilt - 0.45 * flight.RigidBody.AngularVelocity;
            SetKey(ref turn, predict > 0.018 ? Key.A : predict < -0.018 ? Key.D : null);
            return tilt;
        }
        void Request(double command)
        {
            SetKey(ref throttle, flight.Throttle < command - 0.010 ? Key.W
                : flight.Throttle > command + 0.010 || command == 0 && flight.Throttle > 0 ? Key.S : null);
        }
        void Guard()
        {
            C22RequireFlight(_sim == flight && flight.CurrentBody == moon && flight.Mode != FlightMode.Destroyed
                && originalParts.All(part => part.Attached && part.Integrity > 0),
                $"El descenso perdio la nave, la Luna o piezas: {C22RepeatState(flight)}");
        }

        try
        {
            await C22MissionTap(tree, Key.R);
            await C22MissionWait(tree, 2);
            if (_missionMouse is null && _renderer.MapMode)
            {
                // Seleccionar la Luna abre su mapa compacto. Cerrarlo por la tecla
                // normal permite atestiguar el modo de contacto en la cabina real.
                await C22MissionTap(tree, Key.M);
                await C22MissionWait(tree, 2);
            }
            C22RequireFlight((_missionMouse is not null || !_renderer.MapMode) && Warp.Index == 0 && flight.Mode == FlightMode.Physics && flight.Throttle == 0,
                "R no dejo la nave en vuelo manual a tiempo real");
            // A/D orientan contra la velocidad y W/S dan un pulso corto.
            for (int frames = 0; frames < 3600 && !(flight.CurrentOrbit is { IsClosed: true } orbit
                && orbit.Periapsis <= moon.Radius - 5_000.0); frames++)
            {
                Guard();
                double tilt = Steer(-flight.RigidBody.Velocity);
                Request(Math.Abs(tilt) < 0.13 ? 0.38 : 0);
                await C22MissionWait(tree, 1);
            }
            SetKey(ref turn, null);
            SetKey(ref throttle, null);
            await C22MissionHold(tree, Key.S, 80);
            C22RequireFlight(flight.CurrentOrbit is { IsClosed: true } descent
                && descent.Periapsis <= moon.Radius - 5_000 && flight.Throttle == 0,
                "El pulso real no dejo una trayectoria de descenso");
            GD.Print(FormattableString.Invariant($"MOONLANDTST DEORBIT OK height={flight.Altitude:F3} fuel={flight.Vessel.FuelMass:F3}"));

            // Acelera unicamente la costa sin motor por T. Regresa por R antes de frenar.
            for (int i = 0; i < 6; i++) await C22MissionTap(tree, Key.T);
            for (int frames = 0; frames < 18000 && flight.Altitude > 18_000; frames++)
            {
                Guard();
                await C22MissionWait(tree, 1);
            }
            await C22MissionTap(tree, Key.R);
            await C22MissionWait(tree, 2);
            C22RequireFlight(flight.Mode == FlightMode.Physics && Warp.Index == 0
                && flight.Altitude is > 12_000 and <= 18_000 && flight.VerticalSpeed < 0,
                $"No hubo aproximacion a tiempo real desde la costa: {C22RepeatState(flight)}");

            for (int frames = 0; frames < 36000 && flight.Mode == FlightMode.Physics; frames++)
            {
                Guard();
                var rigid = flight.RigidBody;
                Vec2d up = rigid.Position.Normalized;
                Vec2d east = up.Perpendicular;
                Vec2d relative = CoRotation.AirRelativeVelocity(moon, rigid.Position, rigid.Velocity);
                double height = flight.Altitude;
                double vertical = Vec2d.Dot(relative, up);
                double horizontal = Vec2d.Dot(relative, east);
                double approach = -Math.Clamp(Math.Sqrt(Math.Max(0, 7.0 * height)), 1.8, 320.0);
                double verticalCorrection = Math.Clamp(0.65 * (approach - vertical), -9.0, 10.0);
                if (height <= 300)
                {
                    // En el intento previo, el objetivo sqrt(7h) sin adelanto
                    // llega a 0 demasiado deprisa. Desde aqui se sigue una
                    // curva de frenado con velocidad de contacto no nula.
                    const double touchSpeed = 1.8;
                    const double braking = 3.3;
                    double terminal = Math.Sqrt(touchSpeed * touchSpeed + 2.0 * braking * Math.Max(0, height));
                    double feedForward = -braking * vertical / terminal;
                    verticalCorrection = Math.Clamp(1.25 * (-terminal - vertical) + feedForward, -8.0, 15.0);
                }
                double lift = Math.Max(0, flight.ContactGravityMagnitudeAt(rigid.Position) + verticalCorrection);
                double side = Math.Clamp(-0.65 * horizontal, -8.0, 8.0);
                Vec2d desired = up * lift + east * side;
                double tilt = Steer(desired.Magnitude > 0.04 ? desired : up);
                double maxForce = flight.Vessel.ActiveThrust * MathUtil.G0;
                Request(maxForce > 0 && Math.Abs(tilt) < 0.27
                    ? Math.Clamp(desired.Magnitude * rigid.Mass / maxForce, 0, 1) : 0);
                if (frames % 600 == 0 || height < 30 && frames % 60 == 0)
                    GD.Print(FormattableString.Invariant(
                        $"MOONLANDTST APPROACH h={height:F3} vr={vertical:F3} vt={horizontal:F3} fuel={flight.Vessel.FuelMass:F3} tilt={tilt:F3} throttle={flight.Throttle:F3}"));
                await C22MissionWait(tree, 1);
            }

            SetKey(ref turn, null);
            SetKey(ref throttle, null);
            double rawLongitude = flight.RigidBody.Position.AngleRadians;
            double longitude = MathUtil.PositiveAngle(rawLongitude);
            double rawSurface = _system.SurfaceRadiusAt(moon, rawLongitude);
            double surface = _system.SurfaceRadiusAt(moon, longitude);
            double surfaceError = Math.Abs(flight.RigidBody.Position.Magnitude - surface);
            double impact = flight.LastImpactSpeed;
            (string Label, bool Passed)[] contactChecks =
            {
                ("LANDED", flight.Mode == FlightMode.Landed),
                ("SAME_VESSEL", _sim == flight),
                ("MOON_BODY", flight.CurrentBody == moon),
                ("DRY_SURFACE", !_system.IsWaterAt(moon, longitude)),
                ("SURFACE_EPSILON", surfaceError < 0.01),
                ("IMPACT_LIMIT", impact is > 0 and <= 4.0),
                ("PIECE_COUNT", flight.Vessel.Parts.Count == collectionCount
                    && flight.Vessel.Parts.Count(part => part.Attached) == expectedAttached),
                ("ORIGINAL_PIECES_ATTACHED_AND_POSITIVE_INTEGRITY",
                    originalParts.All(part => part.Attached && part.Integrity > 0)),
                ("FUEL_USED", flight.Vessel.FuelMass < fuel),
            };
            GD.Print(FormattableString.Invariant(
                $"MOONLANDTST TERRAIN rawLongitude={rawLongitude:F9} canonicalLongitude={longitude:F9} rawSurface={rawSurface:F6} surface={surface:F6} surfaceError={surfaceError:F9}"));
            foreach (var (label, passed) in contactChecks)
                GD.Print($"MOONLANDTST CHECK {label}={passed}");
            C22RequireFlight(contactChecks.All(check => check.Passed),
                $"No hubo contacto lunar intacto y seguro: {string.Join(", ", contactChecks.Where(check => !check.Passed).Select(check => check.Label))}; {C22RepeatState(flight)}");
            if (_missionMouse is not null)
                await _missionMouse.View(false);
            GD.Print(FormattableString.Invariant(
                $"MOONLANDTST PHYSICAL CONTACT body=Moon mode={flight.Mode} impact={impact:F3} intact={expectedAttached} map={_renderer.MapMode}"));
            await C22MissionWait(tree, 2);
            string landed = Localization.Get("hud.telemetry.mode.landed");
            bool sameHudSim = _hud.Sim == flight;
            bool landedVisible = _hud.FindChildren("*", "Label", true, false).OfType<Label>()
                .Any(label => label.IsVisibleInTree() && label.Text.Contains(landed, StringComparison.Ordinal));
            GD.Print($"MOONLANDTST CHECK HUD_SAME_SIM={sameHudSim}");
            GD.Print($"MOONLANDTST CHECK HUD_LANDED_VISIBLE={landedVisible}");
            C22RequireFlight(sameHudSim && landedVisible,
                "La etiqueta visible del HUD no mostro el modo aterrizado para la misma nave");

            if (_missionMouse is not null)
                await _missionMouse.Capture("06-alunizaje");

            if (reserveAtTouchdown > 0)
            {
                double remainingFuel = flight.Vessel.FuelMass;
                double remainingDry = flight.Vessel.TotalMass - remainingFuel;
                double remainingDv = isp * MathUtil.G0 * Math.Log(flight.Vessel.TotalMass / remainingDry);
                GD.Print(FormattableString.Invariant(
                    $"MOONSTAGETST TOUCHDOWN BUDGET dv={remainingDv:F3} fuel={remainingFuel:F3} dry={remainingDry:F3} minimum={reserveAtTouchdown:F0}"));
                C22RequireFlight(double.IsFinite(remainingDv) && remainingDv >= reserveAtTouchdown,
                    "Contacto seguro, pero no se alcanzo la reserva de salida solicitada");
                GD.Print("MOONSTAGETST TOUCHDOWN RESERVE OK");
            }
            GD.Print(FormattableString.Invariant(
                $"MOONLANDTST CONTACT OK body=Moon mode={flight.Mode} impact={impact:F3} parts={originalParts.Length} fuel={flight.Vessel.FuelMass:F3} hud={landed}"));
        }
        finally
        {
            SetKey(ref turn, null);
            SetKey(ref throttle, null);
        }
    }
}
