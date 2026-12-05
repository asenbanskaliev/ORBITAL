using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Ors.Core.Persistence;

namespace Ors.Core.Parts;

public enum PayloadBayLoadResult
{
    Loaded,
    InvalidStructure,
    OutsideOpening,
    Occupied,
    AlreadyReleased,
    DoorOpen,
}

/// <summary>
/// Banco aislado de un vano local de 2×2 para un plano de robot civil.
/// No es una pieza, no modifica el catálogo, la nave, la flota ni sus guardados.
/// </summary>
public sealed class PayloadBayPrototype
{
    private const int Version = 1;
    private const string Format = "ors-prototype-payload-bay";
    private const int MaxParts = 32;
    private const int MaxJsonLength = 100_000;

    private string? _cargoDesignJson;
    private double _cargoMass;
    private bool _wasReleased;

    private sealed record Save(string? Format, int Version, bool IsOpen, bool WasReleased, string? CargoDesignJson);

    public bool IsOpen { get; private set; }

    /// <summary>Masa del plano estibado, en toneladas; no incluye la del soporte.</summary>
    public double CargoMass => _cargoMass;

    public PayloadBayLoadResult TryLoadDesign(Vessel design)
    {
        ArgumentNullException.ThrowIfNull(design);
        if (_wasReleased)
            return PayloadBayLoadResult.AlreadyReleased;
        if (_cargoDesignJson is not null)
            return PayloadBayLoadResult.Occupied;
        if (IsOpen)
            return PayloadBayLoadResult.DoorOpen;

        var result = Validate(design);
        if (result != PayloadBayLoadResult.Loaded)
            return result;

        // Instantánea del plano, no una referencia mutable ni una partida activa.
        // Validar también la copia evita aceptar cifras no representables en el plano.
        try
        {
            string json = VesselDesignStore.ToJson(design);
            var snapshot = VesselDesignStore.FromJson(json);
            if (Validate(snapshot) != PayloadBayLoadResult.Loaded)
                return PayloadBayLoadResult.InvalidStructure;

            _cargoDesignJson = json;
            _cargoMass = snapshot.TotalMass;
            return PayloadBayLoadResult.Loaded;
        }
        catch (DesignException)
        {
            return PayloadBayLoadResult.InvalidStructure;
        }
    }

    public void Open() => IsOpen = true;

    public bool TryRelease([NotNullWhen(true)] out Vessel? released)
    {
        released = null;
        if (!IsOpen || _cargoDesignJson is null)
            return false;

        released = VesselDesignStore.FromJson(_cargoDesignJson);
        _wasReleased = true;
        _cargoDesignJson = null;
        _cargoMass = 0;
        return true;
    }

    public string ToJson()
        => JsonSerializer.Serialize(new Save(Format, Version, IsOpen, _wasReleased, _cargoDesignJson));

    public static PayloadBayPrototype FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (json.Length > MaxJsonLength)
            throw new DesignException("El archivo experimental de bahía es demasiado grande.");

        Save? save;
        try
        {
            save = JsonSerializer.Deserialize<Save>(json);
        }
        catch (JsonException)
        {
            throw new DesignException("El archivo experimental de bahía no es válido.");
        }

        if (save is null || save.Format != Format || save.Version != Version
            || save.WasReleased && (!save.IsOpen || save.CargoDesignJson is not null))
            throw new DesignException("Versión o estado experimental de bahía incompatible.");

        var bay = new PayloadBayPrototype { IsOpen = save.IsOpen, _wasReleased = save.WasReleased };
        if (save.CargoDesignJson is not null)
        {
            var cargo = VesselDesignStore.FromJson(save.CargoDesignJson);
            if (Validate(cargo) != PayloadBayLoadResult.Loaded)
                throw new DesignException("La carga guardada no puede estibarse en el vano experimental.");
            bay._cargoDesignJson = save.CargoDesignJson;
            bay._cargoMass = cargo.TotalMass;
        }

        return bay;
    }

    private static PayloadBayLoadResult Validate(Vessel design)
    {
        var parts = design.Parts;
        if (parts.Count is 0 or > MaxParts || parts.Any(part => !part.Attached))
            return PayloadBayLoadResult.InvalidStructure;

        foreach (var part in parts)
        {
            var rect = GridRect.Of(part);
            if (rect.MinX < 0 || rect.MinY < 0 || rect.MaxX > 2 || rect.MaxY > 2)
                return PayloadBayLoadResult.OutsideOpening;
        }

        if (!PartStructure.Validate(parts).IsValid)
            return PayloadBayLoadResult.InvalidStructure;

        return PayloadBayLoadResult.Loaded;
    }
}
