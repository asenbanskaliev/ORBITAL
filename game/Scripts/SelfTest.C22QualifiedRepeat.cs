using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Ors.Core.Career;
using Ors.Core.Numerics;
using Ors.Core.Persistence;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class Main
{
    internal async Task C22MeasureTwoQualifiedLandings(SceneTree tree)
    {
        FlightSimulator flight = _sim;
        var vessel = flight.Vessel;
        FlightIncome income = _income ?? throw new InvalidOperationException("Necesita carrera real del editor");
        double bought = income.Career.Funds;
        C22RequireFlight(bought == 635 && income.Career.CompletedMissions == 0
            && vessel.Parts.Count(part => part.Attached) == 4,
            "El perfil no conserva las compras y las cuatro piezas del editor");
        for (int frames = 0; frames < 180 && flight.Mode == FlightMode.Physics; frames++)
            await C22Wait(tree, 1);

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            C22RequireFlight(ReferenceEquals(_sim, flight) && ReferenceEquals(flight.Vessel, vessel)
                && flight.Mode == FlightMode.Landed && vessel.HasReachableFuel
                && vessel.Parts.Count(part => part.Attached) == 4,
                $"La misma nave no quedó apta para la salida {attempt}: {C22RepeatState(flight)}");
            double fuelBefore = vessel.FuelMass;
            double before = income.Career.Funds;
            int missionsBefore = income.Career.CompletedMissions;
            string careerBefore = File.ReadAllText(GameFlow.CareerPath);
            double timeBefore = flight.Time;
            bool hadLandingPaidMark = flight.LandingPaid;
            double peak = 0;
            bool armed = false;
            bool measuredCrossing = false;
            bool deployed = vessel.DeployedParachuteArea > 0;
            Key? steer = null;
            Key? throttle = null;

            void UseThrottle(Key? next)
            {
                if (next == throttle) return;
                if (throttle is Key old) C22Press(old, false);
                if (next is Key pressed) C22Press(pressed, true);
                throttle = next;
            }

            async Task Advance()
            {
                C22SteerForAscent(flight, ref steer);
                await C22Wait(tree, 1);
                peak = Math.Max(peak, flight.Altitude);
                C22RequireFlight(ReferenceEquals(_sim, flight) && ReferenceEquals(flight.Vessel, vessel),
                    "El arnés cambió de vuelo o nave");
                if (flight.Mode == FlightMode.Physics)
                {
                    C22RequireFlight(income.Career.Funds == before && income.Career.CompletedMissions == missionsBefore,
                        "El premio se adelantó en el aire");
                    if (!measuredCrossing && flight.Altitude > 1_000)
                    {
                        measuredCrossing = true;
                        armed = income.HasArmedLanding;
                        GD.Print(FormattableString.Invariant(
                            $"C22N5QUALTST THRESHOLD sortie={attempt} height={flight.Altitude:F3} armed={armed} markBefore={hadLandingPaidMark} markNow={flight.LandingPaid} fuel={vessel.FuelMass:F3}"));
                    }
                }
            }

            try
            {
                await C22Hold(this, tree, Key.W, attempt == 1 ? 50 : 80);
                C22TapFlightKey(Key.Enter);
                C22RequireFlight(flight.Mode == FlightMode.Physics
                    && vessel.Parts.Any(p => p.Attached && p.Definition.Id == "engine_hawk" && p.EngineOn),
                    "Enter no inició despegue real con Hawk");
                for (int frames = 0; frames < 9000 && flight.Mode == FlightMode.Physics
                    && flight.Altitude < 1_100; frames++)
                    await Advance();
                C22RequireFlight(flight.Mode == FlightMode.Physics && peak >= 1_100 && armed,
                    $"La salida {attempt} no volvió a calificar: peak={peak:F3} armed={armed}; {C22RepeatState(flight)}");

                UseThrottle(Key.S);
                for (int frames = 0; frames < 80 && flight.Mode == FlightMode.Physics; frames++)
                    await Advance();
                UseThrottle(null);
                C22RequireFlight(C22Near(flight.Throttle, 0), "S no cortó el ascenso");
                for (int frames = 0; frames < 14500 && flight.Mode == FlightMode.Physics; frames++)
                {
                    if (!deployed && flight.Altitude <= 320 && flight.VerticalSpeed < -10
                        && ParachuteRules.CanDeploy(flight).CanDeploy)
                    {
                        C22TapFlightKey(Key.F);
                        deployed = vessel.DeployedParachuteArea > 0;
                        C22RequireFlight(deployed, "F no abrió el paracaídas real");
                    }
                    if (deployed && flight.VerticalSpeed < 0 && flight.Altitude <= 105)
                    {
                        double force = vessel.ActiveThrust * MathUtil.G0;
                        C22RequireFlight(force > 0 && vessel.HasReachableFuel,
                            "No queda empuje real disponible para la frenada");
                        double gravity = flight.ContactGravityMagnitudeAt(flight.RigidBody.Position);
                        double correction = Math.Clamp(1.25 * (-3.2 - flight.VerticalSpeed), -8, 14);
                        double target = Math.Clamp(Math.Max(0, gravity + correction) * flight.RigidBody.Mass / force, 0, 0.45);
                        UseThrottle(flight.Throttle < target - 0.010 ? Key.W
                            : flight.Throttle > target + 0.010 ? Key.S : null);
                    }
                    await Advance();
                }
            }
            finally
            {
                UseThrottle(null);
                if (steer is Key held) C22Press(held, false);
            }

            double impact = flight.LastImpactSpeed;
            C22RequireFlight(deployed && flight.Mode == FlightMode.Landed
                && flight.CurrentBody.CodeName == "Earth" && impact > 0
                && !_system.IsWaterAt(flight.CurrentBody, flight.RigidBody.Position.AngleRadians)
                && flight.Time > timeBefore && vessel.FuelMass < fuelBefore
                && !File.Exists(GameFlow.SavePath) && !File.Exists(GameFlow.ChallengePath),
                $"No hubo segundo contacto comparable o aparecieron guardados: {C22RepeatState(flight)}");
            double credit = income.Career.Funds - before;
            int missions = income.Career.CompletedMissions - missionsBefore;
            CareerState persisted = CareerState.LoadFile(GameFlow.CareerPath, out bool usedBackup);
            C22RequireFlight(!usedBackup && persisted.Funds == income.Career.Funds
                && persisted.CompletedMissions == income.Career.CompletedMissions,
                "La carrera en disco no representa lo observable en memoria");
            if (attempt == 1)
                C22RequireFlight(credit == 198 && missions == 1 && flight.LandingPaid,
                    "La primera misión no pagó exactamente +198 y una misión");
            else if (credit == 0)
                C22RequireFlight(missions == 0 && careerBefore == File.ReadAllText(GameFlow.CareerPath),
                    "Cero pago no conservó intacta la carrera");
            else
                C22RequireFlight(credit == 198 && missions == 1 && flight.LandingPaid
                    && File.Exists(GameFlow.CareerPath + PlayerFile.BackupSuffix)
                    && careerBefore == File.ReadAllText(GameFlow.CareerPath + PlayerFile.BackupSuffix),
                    "Segundo pago no corresponde a una única misión ordinaria con rotación");
            GD.Print(FormattableString.Invariant(
                $"C22N5QUALTST CONTACT OK sortie={attempt} peak={peak:F3} impact={impact:F3} sameFlight=True dry=True reward={credit:F0} missionsAdded={missions} fundsInDisk={persisted.Funds:F0} missionsInDisk={persisted.CompletedMissions} fuel={fuelBefore:F3}->{vessel.FuelMass:F3}"));
            if (attempt == 2)
                GD.Print(credit == 0 ? "C22N5QUALTST CONTRACT secondReward=0 matchesC22=True"
                    : "C22N5QUALTST CONTRACT secondReward=198 matchesC22=False");
            await C22Wait(tree, 320);
        }
    }
}
