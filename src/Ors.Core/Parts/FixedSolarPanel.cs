using Ors.Core.Numerics;
using Ors.Core.World;

namespace Ors.Core.Parts;

public enum SolarPanelState { Absent, Disconnected, NoBattery, Idle, Shadow, Full, Lit }

public readonly record struct SolarPanelReading(SolarPanelState State, double Rate);

/// <summary>Panel fijo civil de ORBITAL; valores de juego, no de ingeniería.</summary>
public static class FixedSolarPanel
{
    public const string Id = "solar_panel_fixed";
    public const double RatePerPanel = 2.0;

    internal static PartDefinition Definition() => new()
    {
        Id = Id, DisplayName = "Panel solar fijo",
        Category = PartCategory.Utility,
        Width = 2, Height = 1, DryMass = 0.2,
        HeatTolerance = 400, CrashTolerance = 5.5,
        // La potencia nominal no entra en el generador constante histórico.
    };

    internal static (SolarPanelReading Reading, IReadOnlySet<int>? Circuit) Read(
        Vessel vessel, SolarSystem system, CelestialBody body, Vec2d position, double time, bool active)
    {
        if (!vessel.Parts.Any(p => IsPanel(p) && p.Attached))
            return (default, null);

        var command = vessel.Parts.FirstOrDefault(p => p.Attached && p.Definition.Category == PartCategory.Command);
        if (command is null)
            return (new(SolarPanelState.Disconnected, 0), null);

        var circuit = PartStructure.ConnectedTo(vessel.Parts, command);
        int panels = vessel.Parts.Count(p => IsPanel(p) && circuit.Contains(p.Id));
        if (panels == 0)
            return (new(SolarPanelState.Disconnected, 0), null);

        bool battery = false;
        bool room = false;
        foreach (var part in vessel.Parts)
        {
            if (!circuit.Contains(part.Id) || part.Definition.PowerStorage <= 0)
                continue;
            battery = true;
            room |= part.Power < part.Definition.PowerStorage;
        }

        if (!battery) return (new(SolarPanelState.NoBattery, 0), null);
        if (!active) return (new(SolarPanelState.Idle, 0), null);
        if (!HasLight(system, body, position, time)) return (new(SolarPanelState.Shadow, 0), null);
        if (!room) return (new(SolarPanelState.Full, 0), null);
        return (new(SolarPanelState.Lit, panels * RatePerPanel), circuit);
    }

    private static bool IsPanel(PartInstance part)
        => string.Equals(part.Definition.Id, Id, StringComparison.OrdinalIgnoreCase);

    // Rayo posición→estrella contra el disco nominal del cuerpo local; no
    // relieve, eclipses de terceros cuerpos, penumbra ni sombras entre piezas.
    private static bool HasLight(SolarSystem system, CelestialBody body, Vec2d position, double time)
    {
        if (ReferenceEquals(system.Root, body)) return true;

        Vec2d sun = system.Root.SolarSystemPosition(time) - body.SolarSystemPosition(time);
        Vec2d toSun = sun - position;
        double distance = toSun.Magnitude;
        if (!(distance > 0) || !double.IsFinite(distance)) return false;

        Vec2d direction = toSun / distance;
        double along = -Vec2d.Dot(position, direction);
        if (along <= 0 || along >= distance) return true;
        Vec2d nearest = position + direction * along;
        return nearest.SqrMagnitude >= body.Radius * body.Radius;
    }
}
