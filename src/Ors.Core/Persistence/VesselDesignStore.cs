using System.Text.Json;
using Ors.Core.Parts;

namespace Ors.Core.Persistence;

/// <summary>
/// Guardado y carga de disenios de cohetes en JSON legible.
///
/// Es el plano, no la partida: un disenio se puede construir, guardar, cerrar el
/// juego y volver a abrir para lanzarlo de nuevo. Sin esto, cada cohete se pierde
/// al salir del editor.
/// </summary>
public static partial class VesselDesignStore
{
    /// <summary>
    /// Version de formato que entiende esta compilacion.
    ///
    /// Es 2 desde que la pieza del plano guarda sus cifras propias,
    /// <see cref="DesignPart.Isp"/> y <see cref="DesignPart.DryMass"/> (item 494,
    /// version corregida en el 502). Antes era 1, con el color por pieza: el color
    /// si fue aditivo de verdad porque la compilacion anterior ya lo descartaba
    /// sin perder otra cosa, mientras que las cifras escaladas son el dato que el
    /// archivo existia para conservar.
    ///
    /// El plano valida por rango desde esta unidad. Mientras valido por igualdad,
    /// subir el numero habria dejado ilegible todo plano en disco, asi que los
    /// planos v1 se siguen aceptando: no traen las cifras y abren con los valores
    /// del catalogo, que es lo que registraron. Un plano v2 no lo acepta la
    /// compilacion anterior, y esa es la razon de subir el numero.
    /// </summary>
    public const int CurrentVersion = 2;

    // Document-level opt-in; unchanged plans keep v1/v2/v3 reading and v2/v3 writing.
    internal const int ReflectionVersion = 4;

    /// <summary>
    /// Version mas vieja que se puede leer: la que existia antes de las cifras por
    /// pieza. Se acepta porque hay planos ya escritos en disco.
    /// </summary>
    public const int FirstSupportedVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
    };

    /// <summary>Extrae el plano de una nave.</summary>
    public static VesselDesign Capture(Vessel vessel)
    {
        ArgumentNullException.ThrowIfNull(vessel);

        var design = new VesselDesign
        {
            Version = CurrentVersion,
            Name = vessel.Name,
        };

        foreach (PartInstance part in vessel.Parts)
        {
            // La copia escalada por la dificultad vive en la instancia: el
            // catalogo no la puede reconstruir, asi que sus dos cifras propias
            // viajan con el identificador. Sin escala no se escribe nada.
            (double? isp, double? dryMass) = ScaledNumbers.Of(part.Definition);
            int? reflection = EncodeDesignReflection(part);
            if (reflection is not null) design.Version = ReflectionVersion;

            design.Parts.Add(new DesignPart
            {
                DefinitionId = part.Definition.Id,
                GridX = part.GridX,
                GridY = part.GridY,
                Rotation = part.Rotation,
                VisualReflection = reflection,
                CustomColor = part.CustomColor?.ToHex(),
                Isp = isp,
                DryMass = dryMass,
            });
        }

        return design;
    }

    private static int? EncodeDesignReflection(PartInstance part)
        => ReflectionFields.TryEncode(part, out int? value)
            ? value : throw new DesignException("La pieza no admite estas marcas de reflexión visual.");

    public static string ToJson(VesselDesign design)
    {
        ArgumentNullException.ThrowIfNull(design);
        return JsonSerializer.Serialize(design, Options);
    }

    public static string ToJson(Vessel vessel) => ToJson(Capture(vessel));

    /// <summary>Reconstruye la nave desde el plano, con los tanques llenos.</summary>
    public static Vessel Restore(VesselDesign design) => RestoreEditorBlueprint(design).Model;

    private static EditorBlueprint RestoreEditorBlueprint(VesselDesign design, PartLibrary? localLibrary = null)
    {
        ArgumentNullException.ThrowIfNull(design);

        if (design.Version < FirstSupportedVersion || design.Version > ReflectionVersion)
        {
            throw new DesignException(
                $"Version de disenio {design.Version} no soportada (se aceptan de {FirstSupportedVersion} a {ReflectionVersion}).");
        }

        if (design.Parts is null || design.Parts.Count == 0)
        {
            throw new DesignException("El disenio no tiene piezas.");
        }

        if (design.Version == ReflectionVersion && !design.Parts.Any(p => p?.VisualReflection is not null))
            throw new DesignException("El formato optativo no incluye ninguna reflexión visual.");

        var vessel = new Vessel(string.IsNullOrWhiteSpace(design.Name) ? "Nave" : design.Name);

        foreach (DesignPart? saved in design.Parts)
        {
            if (saved is null)
            {
                throw new DesignException("El disenio tiene una pieza vacia.");
            }

            if (string.IsNullOrWhiteSpace(saved.DefinitionId))
            {
                throw new DesignException("El disenio tiene una pieza sin identificador.");
            }

            PartDefinition definition;
            try
            {
                definition = PartCatalog.Default.Find(saved.DefinitionId) ?? localLibrary?.Find(saved.DefinitionId)
                    ?? throw new KeyNotFoundException(saved.DefinitionId);
            }
            catch (KeyNotFoundException error)
            {
                throw new DesignException(
                    localLibrary is null
                        ? $"El disenio usa la pieza '{saved.DefinitionId}', que no existe en el catalogo."
                        : $"Falta '{saved.DefinitionId}' en la biblioteca local del plano; no se sustituyó.",
                    error);
            }

            // Las cifras propias son opcionales: sin ellas la pieza vuelve del
            // catalogo, que es lo que hacia esta capa antes del item 494. Un
            // numero que el vuelo no puede usar se rechaza: inventar un
            // sustituto seria esconder un archivo roto.
            string numbersError = ScaledNumbers.ErrorOf(saved.Isp, saved.DryMass);
            if (numbersError.Length > 0)
            {
                throw new DesignException($"La pieza '{saved.DefinitionId}' {numbersError}.");
            }

            // La celda entra en el centro de masa y en la inercia de la nave, que
            // se recalculan al final: una celda no finita las deja en NaN y el
            // plano aceptado no se puede volar. La regla mira tambien el cuadrado
            // de la coordenada y el producto con la masa de la pieza: una celda
            // finita de 1e160 deja la inercia en infinito (item 597). Por eso la
            // comprobacion usa la pieza ya armada, cuya masa es la que la inercia
            // multiplica. Es la misma regla que aplica la partida guardada, por
            // el mismo unico duenio.
            PartDefinition scaled = ScaledNumbers.With(definition, saved.Isp, saved.DryMass);
            PartInstance part = vessel.AddPart(
                scaled,
                saved.GridX,
                saved.GridY,
                saved.Rotation);

            if (!ReflectionFields.TryDecode(saved.VisualReflection, design.Version, ReflectionVersion, part.Definition.Id, out VisualReflection reflection))
                throw new DesignException("Reflexión visual de pieza incompatible con el formato o catálogo.");
            part.Reflection = reflection;

            string cellError = PartCell.ErrorOf(saved.GridX, saved.GridY, part.CurrentMass);
            if (cellError.Length > 0)
            {
                throw new DesignException($"La pieza '{saved.DefinitionId}' {cellError}.");
            }

            // El color es opcional y aditivo: sin el campo la pieza se pinta con
            // el del catalogo. Un texto que no sea #RRGGBB no tiene sustituto
            // honesto y se rechaza.
            if (saved.CustomColor is string customColor)
            {
                if (!PartColor.TryParse(customColor, out PartColor color))
                {
                    throw new DesignException(
                        $"La pieza '{saved.DefinitionId}' tiene un color '{customColor}' que no es #RRGGBB.");
                }

                part.CustomColor = color;
            }
        }

        vessel.RecalculateMassProperties();

        // La cota por pieza del 597 no alcanza a la inercia del plano, que es la
        // suma de esos terminos: dos piezas que pasan la puerta por separado la
        // desbordan juntas (item 603). La suma existe recien con la nave armada,
        // asi que la comprobacion va sobre el valor que RecalculateMassProperties
        // acaba de dejar.
        string inertiaError = vessel.InertiaError();
        if (inertiaError.Length > 0)
        {
            throw new DesignException($"El disenio {inertiaError}.");
        }

        return new EditorBlueprint(vessel, ReadStageDraft(design, vessel));
    }

    public static Vessel FromJson(string json) => FromEditorJson(json).Model;

    public static EditorBlueprint FromEditorJson(string json) => FromEditorJson(json, localLibrary: null);

    // Explicit caller-owned scope. Stock lookup always wins and no state is
    // registered globally in the catalogue or in ordinary flight save loading.
    public static EditorBlueprint FromEditorJson(string json, PartLibrary? localLibrary)
    {
        VesselDesign? design;
        try
        {
            design = JsonSerializer.Deserialize<VesselDesign>(json, Options);
        }
        catch (JsonException error)
        {
            throw new DesignException("El disenio guardado no es JSON valido.", error);
        }

        if (design is null)
        {
            throw new DesignException("El disenio guardado esta vacio.");
        }

        return RestoreEditorBlueprint(design, localLibrary);
    }

    public static void Save(Vessel vessel, string path)
    {
        PlayerFile.Write(path, ToJson(vessel));
    }

    public static Vessel LoadFile(string path) => LoadFile(path, out _);

    /// <summary>
    /// Lee el plano y avisa si hubo que usar el respaldo (item 709). La
    /// recuperacion la decide <see cref="PlayerFile.Read"/> con
    /// <see cref="FromJson"/> como validador.
    /// </summary>
    public static Vessel LoadFile(string path, out bool fromBackup)
        => PlayerFile.Read(path, FromJson, out fromBackup);
}
