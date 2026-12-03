using System.Collections.Generic;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// An optional game template, not a save. Only the normal pause action will
// write the ordinary slot, including both vessels and any subsequent service.
internal static class BaseVisitorTemplate
{
    internal static bool Pending { get; set; }

    internal static bool TakeRequest()
    {
        bool requested = Pending;
        Pending = false;
        return requested;
    }

    internal static List<FlightSimulator> Start(SolarSystem system)
    {
        var moon = system.Require("Moon");
        var station = new Vessel("Base lunar");
        station.AddPart(PartCatalog.Require("base_core_2x2"), 0, 0);
        station.AddPart(PartCatalog.Require("capsule_small"), 0, 2);
        station.AddPart(PartCatalog.Require("tank_1x2"), 2, 0);
        station.AddPart(PartCatalog.Require("battery_1x1"), -1, 0);

        var visitor = new Vessel("Visitante");
        visitor.AddPart(PartCatalog.Require("capsule_small"), 0, 0);
        var tank = visitor.AddPart(PartCatalog.Require("tank_1x2"), 0, 2);
        tank.SetAmount(ResourceId.Fuel, 0.5);

        return new List<FlightSimulator> { NearSurface(station, 0), NearSurface(visitor, 3.0 / moon.Radius) };

        FlightSimulator NearSurface(Vessel vessel, double angle)
        {
            double surface = moon.Radius + system.TerrainHeightAt(moon, angle);
            var flight = new FlightSimulator(system, vessel, moon,
                new OrbitalState(0, Vec2d.FromAngle(angle, surface + 0.5), Vec2d.Zero));
            // Present the example already parked. Use the ordinary game
            // integration before adopting into the scene, not an anchor/landing
            // override or a scene-side reward event.
            for (int step = 0; step < 400 && flight.Mode == FlightMode.Physics; step++)
                flight.AdvancePhysics(0.02);
            return flight;
        }
    }
}
