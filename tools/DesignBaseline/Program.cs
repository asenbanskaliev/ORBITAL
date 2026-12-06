using System.Globalization;
using Ors.Core.Career;
using Ors.Core.Parts;
using Ors.Core.World;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
if (args.Length != 1) throw new ArgumentException("Indica el directorio de salida.");
Directory.CreateDirectory(args[0]);
string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);
string Div(double a, double b) => b > 0 ? N(a / b) : "";
string[] P(PartDefinition p)
{
    double cells = p.Width * p.Height;
    double wet = p.DryMass + p.FuelCapacity;
    return [p.Id, p.Category.ToString(), N(p.Width), N(p.Height), N(p.DryMass), N(p.FuelCapacity), Div(wet, p.DryMass),
        p.Thrust > 0 ? Div(p.Thrust, wet) : "", p.Thrust > 0 ? Div(p.Thrust, p.DryMass) : "", N(p.Isp),
        N(p.Thrust), Div(p.Thrust, cells), Div(wet, cells), Div(p.FuelCapacity, cells),
        CareerRules.PriceOf(p.Id).ToString(CultureInfo.InvariantCulture)];
}
var rows = PartCatalog.All.Select(P).ToArray();
if (rows.Length != 31 || rows.Select(x => x[0]).Distinct().Count()!=31)
    throw new InvalidOperationException("La línea base no coincide con los 31 IDs previstos.");
File.WriteAllLines(Path.Combine(args[0], "catalog-baseline.csv"),
    new[] {"id,categoria,ancho_celdas,alto_celdas,seca_t,combustible_t,humeda_seca,twr_pieza_llena,twr_pieza_seca,isp_s,empuje_tf,empuje_tf_celda,masa_llena_t_celda,combustible_t_celda,precio_tarifa_creditos"}
    .Concat(rows.Select(x => string.Join(',', x))));
var earth = DefaultSolarSystem.Create().Require("Earth");
var examples = new[] {
    (ExampleVessels.ServiceId, ExampleVessels.BuildServiceShip()),
    (ExampleVessels.HeavyLiftId, ExampleVessels.BuildHeavyLift())
};
string ShipRow(string id, string state, Vessel v)
    => string.Join(',', id, state, N(v.DeltaV), N(v.ThrustToWeight(earth.SurfaceGravity)), N(v.TotalMass),
        N(v.CenterOfMass.X), N(v.CenterOfMass.Y), N(v.Inertia), v.Parts.Count.ToString(CultureInfo.InvariantCulture), v.Validate().IsValid);
File.WriteAllLines(Path.Combine(args[0], "examples-baseline.csv"),
    new[] {"id,estado,delta_v_m_s,twr_tierra,masa_t,centro_x_m,centro_y_m,inercia_t_m2,piezas,valida"}
    .Concat(examples.SelectMany(row => {
        var v = row.Item2;
        var active = v.Clone();
        active.SetEngines(true);
        return new[] { ShipRow(row.Item1, "original", v), ShipRow(row.Item1, "mando_en_banco", active) };
    })));
Console.WriteLine($"Línea base: {rows.Length} piezas y {examples.Length} naves (dos estados por nave).");
