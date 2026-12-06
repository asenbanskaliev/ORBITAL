using System.Globalization;
using System.Text;
using Ors.Core.Career;
using Ors.Core.Parts;

if (args.Length != 1)
{
    Console.Error.WriteLine("Uso: dotnet run --project tools/Ors.Catalog.Balance -- <salida.csv>");
    return 2;
}

using var csv = new StreamWriter(args[0], append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
{
    NewLine = "\n",
};

Row("id", "nombre_catalogo", "categoria", "ancho_rejilla", "alto_rejilla", "celdas",
    "masa_seca_t", "combustible_t", "masa_llena_t", "combustible_t_por_celda",
    "masa_llena_t_por_celda", "llena_sobre_seca", "empuje_tf_juego", "isp_s_juego",
    "empuje_tf_por_celda", "empuje_sobre_masa_propia_llena", "delta_v_propio_ideal_m_s",
    "precio_nominal_creditos", "creditos_por_delta_v_propio");

foreach (PartDefinition p in PartCatalog.All.OrderBy(p => p.Id, StringComparer.Ordinal))
{
    bool tank = p.IsTank;
    bool engine = p.IsEngine;
    double ownDeltaV = p.DeltaVCapacity;
    int price = CareerRules.PriceOf(p.Id);

    Row(p.Id, p.DisplayName, p.Category.ToString(), N(p.Width), N(p.Height), N(p.Volume),
        N(p.DryMass), N(p.FuelCapacity), N(p.WetMass), tank ? N(p.FuelCapacity / p.Volume) : "",
        N(p.WetMass / p.Volume), tank ? N(p.WetMass / p.DryMass) : "", engine ? N(p.Thrust) : "",
        engine ? N(p.Isp) : "", engine ? N(p.Thrust / p.Volume) : "",
        engine ? N(p.Thrust / p.WetMass) : "", ownDeltaV > 0 ? N(ownDeltaV) : "",
        price.ToString(CultureInfo.InvariantCulture), ownDeltaV > 0 ? N(price / ownDeltaV) : "");
}

return 0;

static string N(double value) => value.ToString("0.###############", CultureInfo.InvariantCulture);

void Row(params string[] values) =>
    csv.WriteLine(string.Join(',', values.Select(value => "\"" + value.Replace("\"", "\"\"") + "\"").ToArray()));
