namespace Ors.Core.Physics;

/// <summary>Último contacto real de esta sesión; no se reconstruye al cargar.</summary>
public readonly record struct FlightContactReport(
    string BodyCode, double Time, bool IsWater, double ImpactSpeed,
    double NominalTolerance, double CatastrophicTolerance,
    bool DamageDisabled, FlightMode Outcome);
