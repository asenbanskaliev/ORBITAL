using System.Collections.Generic;
using System.Linq;
using Ors.Core.Numerics;
using Ors.Core.Orbital;
using Ors.Core.Parts;
using Ors.Core.Physics;
using Ors.Core.World;

namespace Ors.Game;

// An optional initial situation for the game's existing manual controls.
// It starts outside the game's docking range and neither moves the controls
// nor calls the merge code. Only Main.TryDock can complete the encounter.
internal static class DockStationTemplate
{
    internal static bool Pending { get; set; }
    internal const string ShuttleName = "Lanzadera";
    internal const string StationName = "Estación de práctica";

    internal static bool TakeRequest()
    {
        bool requested = Pending;
        Pending = false;
        return requested;
    }

    internal static List<FlightSimulator> Start(SolarSystem system)
    {
        var earth = system.Require("Earth");
        var shuttle = Hull(ShuttleName);
        shuttle.AddPart(PartCatalog.Require("rcs_thruster"), -1, 0);
        shuttle.AddPart(PartCatalog.Require("battery_1x1"), -1, -1);
        // Existing stock frames overlap in height only after the two approach
        // rails meet; the resulting snapped grids are face-connected.
        shuttle.AddPart(PartCatalog.Require("battery_1x1"), -1, 1);
        shuttle.AddPart(PartCatalog.Require("tank_1x2"), 1, -1);
        var station = Hull(StationName);
        station.AddPart(PartCatalog.Require("battery_1x1"), 1, 0);
        station.AddPart(PartCatalog.Require("battery_1x1"), 1, 1);
        station.AddPart(PartCatalog.Require("battery_1x1"), 1, 2);

        var active = new FlightSimulator(system, shuttle, earth,
            new OrbitalState(0, new Vec2d(earth.Radius + 200_000, 0), Vec2d.Zero));
        const double opposite = System.Math.PI;
        Vec2d startOfVisitorPort = DockingRules.Ports(shuttle, active.RigidBody).Single()
            + Vec2d.Up * (DockingRules.MaxDistance + 0.9);
        station.RecalculateMassProperties();
        Vec2d stationPort = station.Parts.Single(p => p.Definition.Category == PartCategory.Docking).LocalCenter;
        var stationFlight = new FlightSimulator(system, station, earth,
            new OrbitalState(0, startOfVisitorPort - (stationPort - station.CenterOfMass).Rotate(opposite), Vec2d.Zero));
        stationFlight.RigidBody.Angle = opposite;
        return new List<FlightSimulator> { active, stationFlight };
    }

    private static Vessel Hull(string name)
    {
        var vessel = new Vessel(name);
        vessel.AddPart(PartCatalog.Require("probe_core"), 0, 0);
        vessel.AddPart(PartCatalog.Require("docking_port_1x1"), 0, 1);
        return vessel;
    }
}
