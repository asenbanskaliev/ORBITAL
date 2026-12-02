using System.Globalization;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// C-18 (R42): los veinte valores por defecto que
/// <see cref="PartLibraryLoader"/> replica en su copia interna de
/// <see cref="PartDefinition"/> coinciden campo por campo con los del propio
/// tipo, y un archivo que omite un campo recibe el valor de fábrica.
///
/// <para>
/// El oráculo es <c>new PartDefinition { Id = "p", DisplayName = "p" }</c>: los
/// valores por defecto del propio tipo, que es el otro dueño del número. La
/// igualdad de <c>record</c> cubre los 22 campos de una vez, y la tabla
/// congelada de <see cref="FieldNames"/> permite que el rojo nombre el campo.
/// </para>
///
/// <para>
/// <b>Tolerancia: 0 exacto.</b> Ninguna de las dos copias hace aritmética, salvo
/// <c>GimbalRange = 4.0·π/180.0</c>, que es la misma expresión con los mismos
/// tres operandos <c>double</c> en los dos archivos, así que redondea igual bit
/// a bit; el resto son literales. No hay cota de redondeo que dar porque no hay
/// redondeo que pueda diferir. El contraste es que un solo literal cambiado en
/// un solo lado rompe la igualdad del <c>record</c>.
/// </para>
///
/// <para>
/// Por qué las pruebas existentes no lo cubren:
/// <c>PartLibraryTests.IdaYVuelta_ConservaTodosLosCampos</c> escribe
/// <b>todos</b> los campos antes de releerlos, y
/// <c>CatalogoPorDefecto_SobreviveLaIdaYVuelta</c> hace lo mismo con el
/// catálogo; <c>ToFile</c> escribe los 22 campos siempre, así que ningún
/// <c>??</c> de <c>ToDefinition</c> se ejercita. Un default que se separe del de
/// <see cref="PartDefinition"/> no lo ve ninguna prueba.
/// </para>
///
/// <para>
/// Tres grupos: (1) la pieza mínima, que omite los veinte campos a la vez;
/// (2) veinte archivos con un <b>solo</b> campo ausente y el resto en un valor
/// distinto del de fábrica, para que un campo leído de la fuente equivocada se
/// delate; y (3) la ida y vuelta del catálogo por archivo. Los valores no nulos
/// de (2) respetan la validación de <c>PartLibraryFile.FromFile</c>: un
/// <c>Thrust</c> sin <c>Isp</c> se rechaza, así que <c>Thrust</c> e <c>Isp</c>
/// van juntos y, cuando el ausente es <c>Isp</c>, <c>Thrust</c> queda en 0; y un
/// booster sin duración se rechaza, así que cuando el ausente es
/// <c>BurnSeconds</c>, <c>SolidFuel</c> queda en <c>false</c>.
/// </para>
/// </summary>
public class CampaignC18Tests
{
    /// <summary>
    /// Los veinte campos que <c>ToDefinition</c> replica con <c>??</c>, en el
    /// orden de la tabla congelada de C19-CAMPANAS.md §C-18. <c>Id</c> y
    /// <c>DisplayName</c> quedan fuera: el primero es obligatorio y el segundo se
    /// resuelve con el id cuando viene vacío.
    /// </summary>
    private static readonly string[] FieldNames =
    {
        "Category",
        "Width",
        "Height",
        "DryMass",
        "FuelCapacity",
        "Thrust",
        "Isp",
        "HasGimbal",
        "GimbalRange",
        "HeatTolerance",
        "IsDecoupler",
        "SeparationImpulse",
        "CrashTolerance",
        "PowerStorage",
        "PowerGeneration",
        "PowerConsumption",
        "CrewCapacity",
        "ParachuteArea",
        "SolidFuel",
        "BurnSeconds",
    };

    /// <summary>
    /// La pieza mínima de la tarjeta: solo el identificador. Todos los campos
    /// caen en el valor de fábrica de <see cref="PartDefinition"/>.
    /// </summary>
    private const string MinimalJson = "{ \"Version\": 1, \"Parts\": [ { \"Id\": \"p\" } ] }";

    [Fact]
    public void ToDefinition_ReproduceLosVeinteValoresPorDefectoDePartDefinition()
    {
        Assert.Equal(20, FieldNames.Length);

        PartDefinition defaults = new() { Id = "p", DisplayName = "p" };
        PartDefinition distinct = Distinct();

        // Guarda: cada campo de la tabla tiene que diferir del default, o una
        // copia leída de la fuente equivocada pasaría sin que nadie lo note.
        foreach (string name in FieldNames)
        {
            object? value = Field(distinct, name);
            Assert.True(
                !Equals(value, Field(defaults, name)),
                $"la tabla de C-18 no distingue '{name}': el valor de prueba {value} es el default del tipo");
        }

        // Grupo 1: la pieza mínima. Un solo contraste de record cubre los 22
        // campos, con el DisplayName resuelto al id.
        PartDefinition minimal = PartLibraryLoader.FromJson(MinimalJson).Require("p");
        AssertDefinition(defaults, minimal, "pieza mínima");

        // Grupo 2: un archivo por campo, con ese campo ausente y el resto en un
        // valor distinto del de fábrica.
        foreach (string omitted in FieldNames)
        {
            // Ajustes que la validación de la puerta exige para que el archivo
            // siga siendo válido con el campo ausente.
            PartDefinition source = distinct;
            if (omitted == "Isp")
            {
                source = source with { Thrust = 0.0 };
            }
            else if (omitted == "BurnSeconds")
            {
                source = source with { SolidFuel = false };
            }

            string json = LibraryJson(source, omitted);
            PartDefinition actual = PartLibraryLoader.FromJson(json).Require("p");

            object? measured = Field(actual, omitted);
            object? oracle = Field(defaults, omitted);

            Assert.True(
                Equals(measured, oracle),
                $"fila '{omitted}': el campo omitido no recibe el default del tipo; "
                + $"medido {measured} esperado {oracle} (JSON: {json})");

            // El resto de los 22 campos tiene que salir del archivo, no del
            // default: la igualdad de record delata una fuente equivocada.
            AssertDefinition(WithDefault(source, defaults, omitted), actual, $"fila '{omitted}'");
        }

        // Grupo 3: la ida y vuelta del catálogo por archivo tampoco puede mover
        // un solo campo de un solo default.
        PartLibraryFile file = PartLibraryLoader.FromLibrary(PartCatalog.Default);
        PartLibrary reloaded = PartLibraryLoader.FromFile(file);

        foreach (PartDefinition original in PartCatalog.Default.All)
        {
            PartDefinition roundTrip = reloaded.Require(original.Id);
            AssertDefinition(original, roundTrip, $"catálogo '{original.Id}'");
        }
    }

    /// <summary>
    /// Los valores "distintos del de fábrica" que usa el grupo 2. Se eligen para
    /// respetar la validación de la puerta: <c>Thrust</c> con <c>Isp</c>,
    /// <c>SolidFuel</c> con <c>BurnSeconds</c>.
    /// </summary>
    private static PartDefinition Distinct() => new()
    {
        Id = "p",
        DisplayName = "p",
        Category = PartCategory.Engine,
        Width = 2.0,
        Height = 3.0,
        DryMass = 1.5,
        FuelCapacity = 4.0,
        Thrust = 10.0,
        Isp = 100.0,
        HasGimbal = true,
        GimbalRange = 0.1,
        HeatTolerance = 500.0,
        IsDecoupler = true,
        SeparationImpulse = 3.0,
        CrashTolerance = 20.0,
        PowerStorage = 5.0,
        PowerGeneration = 2.0,
        PowerConsumption = 1.0,
        CrewCapacity = 3,
        ParachuteArea = 1.0,
        SolidFuel = true,
        BurnSeconds = 30.0,
    };

    /// <summary>
    /// Un archivo con <c>Id</c> y los campos de la tabla menos el omitido. Los
    /// valores salen de <paramref name="source"/>, así que el texto y el oráculo
    /// no pueden separarse por una copia manual.
    /// </summary>
    private static string LibraryJson(PartDefinition source, string omitted)
    {
        var members = new List<string> { "\"Id\":\"p\"" };

        foreach (string name in FieldNames)
        {
            if (string.Equals(name, omitted, System.StringComparison.Ordinal))
            {
                continue;
            }

            object value = Field(source, name)
                           ?? throw new InvalidOperationException($"el campo '{name}' no tiene valor de prueba");

            members.Add($"\"{name}\":{JsonValue(value)}");
        }

        return "{\"Version\":1,\"Parts\":[{" + string.Join(",", members) + "}]}";
    }

    /// <summary>Valor JSON de un campo, con el nombre del enum como texto.</summary>
    private static string JsonValue(object value) => value switch
    {
        PartCategory category => "\"" + category + "\"",
        bool flag => flag ? "true" : "false",
        int number => number.ToString(CultureInfo.InvariantCulture),
        double number => number.ToString("R", CultureInfo.InvariantCulture),
        _ => throw new InvalidOperationException($"tipo de campo no soportado: {value.GetType()}"),
    };

    /// <summary>
    /// La definición esperada de una fila: los valores de <paramref name="source"/>
    /// con el campo omitido tomado del default de <paramref name="defaults"/>.
    /// </summary>
    private static PartDefinition WithDefault(PartDefinition source, PartDefinition defaults, string name) => name switch
    {
        "Category" => source with { Category = defaults.Category },
        "Width" => source with { Width = defaults.Width },
        "Height" => source with { Height = defaults.Height },
        "DryMass" => source with { DryMass = defaults.DryMass },
        "FuelCapacity" => source with { FuelCapacity = defaults.FuelCapacity },
        "Thrust" => source with { Thrust = defaults.Thrust },
        "Isp" => source with { Isp = defaults.Isp },
        "HasGimbal" => source with { HasGimbal = defaults.HasGimbal },
        "GimbalRange" => source with { GimbalRange = defaults.GimbalRange },
        "HeatTolerance" => source with { HeatTolerance = defaults.HeatTolerance },
        "IsDecoupler" => source with { IsDecoupler = defaults.IsDecoupler },
        "SeparationImpulse" => source with { SeparationImpulse = defaults.SeparationImpulse },
        "CrashTolerance" => source with { CrashTolerance = defaults.CrashTolerance },
        "PowerStorage" => source with { PowerStorage = defaults.PowerStorage },
        "PowerGeneration" => source with { PowerGeneration = defaults.PowerGeneration },
        "PowerConsumption" => source with { PowerConsumption = defaults.PowerConsumption },
        "CrewCapacity" => source with { CrewCapacity = defaults.CrewCapacity },
        "ParachuteArea" => source with { ParachuteArea = defaults.ParachuteArea },
        "SolidFuel" => source with { SolidFuel = defaults.SolidFuel },
        "BurnSeconds" => source with { BurnSeconds = defaults.BurnSeconds },
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "campo fuera de la tabla de C-18"),
    };

    /// <summary>Lectura de un campo de la tabla por su nombre.</summary>
    private static object? Field(PartDefinition definition, string name) => name switch
    {
        "Category" => definition.Category,
        "Width" => definition.Width,
        "Height" => definition.Height,
        "DryMass" => definition.DryMass,
        "FuelCapacity" => definition.FuelCapacity,
        "Thrust" => definition.Thrust,
        "Isp" => definition.Isp,
        "HasGimbal" => definition.HasGimbal,
        "GimbalRange" => definition.GimbalRange,
        "HeatTolerance" => definition.HeatTolerance,
        "IsDecoupler" => definition.IsDecoupler,
        "SeparationImpulse" => definition.SeparationImpulse,
        "CrashTolerance" => definition.CrashTolerance,
        "PowerStorage" => definition.PowerStorage,
        "PowerGeneration" => definition.PowerGeneration,
        "PowerConsumption" => definition.PowerConsumption,
        "CrewCapacity" => definition.CrewCapacity,
        "ParachuteArea" => definition.ParachuteArea,
        "SolidFuel" => definition.SolidFuel,
        "BurnSeconds" => definition.BurnSeconds,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "campo fuera de la tabla de C-18"),
    };

    /// <summary>
    /// Igualdad de <c>record</c> (los 22 campos de una vez); en rojo nombra el
    /// primer campo que difiere con sus dos valores.
    /// </summary>
    private static void AssertDefinition(PartDefinition expected, PartDefinition actual, string context)
    {
        if (expected == actual)
        {
            return;
        }

        Assert.Fail($"{context}: {DescribeDifference(expected, actual)}");
    }

    /// <summary>Primer campo que difiere entre dos definiciones.</summary>
    private static string DescribeDifference(PartDefinition expected, PartDefinition actual)
    {
        if (!string.Equals(expected.Id, actual.Id, System.StringComparison.Ordinal))
        {
            return $"Id: esperado '{expected.Id}' medido '{actual.Id}'";
        }

        if (!string.Equals(expected.DisplayName, actual.DisplayName, System.StringComparison.Ordinal))
        {
            return $"DisplayName: esperado '{expected.DisplayName}' medido '{actual.DisplayName}'";
        }

        foreach (string name in FieldNames)
        {
            object? oracle = Field(expected, name);
            object? measured = Field(actual, name);

            if (!Equals(oracle, measured))
            {
                return $"{name}: esperado {oracle} medido {measured}";
            }
        }

        return "los 22 campos coinciden campo por campo: la diferencia está fuera de la tabla";
    }
}
