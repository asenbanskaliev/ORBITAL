namespace Ors.Core.Physics;

/// <summary>Muestra transitoria de volumen desplazado para lectura visual, no un nuevo impulso.</summary>
/// <param name="Time">Tiempo de simulación de la muestra, en segundos.</param>
/// <param name="SubmergedVolume">Volumen de casco sumergido, en m³.</param>
/// <param name="VolumeRate">Cambio medido de volumen sumergido, en m³/s, con signo.</param>
public readonly record struct OceanImmersionSample(double Time, double SubmergedVolume, double VolumeRate);
