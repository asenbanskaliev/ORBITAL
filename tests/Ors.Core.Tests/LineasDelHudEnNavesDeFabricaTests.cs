using Ors.Core.Parts;
using Xunit;
using Xunit.Abstractions;

namespace Ors.Core.Tests;

/// <summary>
/// Las tres lineas de la telemetria que el barrido de
/// <c>analisis/HUD-INALCANZABLE.md</c> declaro cerradas con piezas de fabrica:
/// <c>Paracaidas:</c>, <c>Torre:</c> y <c>Aletas:</c>.
///
/// Antes de este archivo, la alcanzabilidad de esas tres lineas se habia
/// verificado a mano, espejando la condicion del HUD sobre las naves reales
/// (item 271): ninguna prueba armaba una nave de fabrica ni preguntaba por la
/// pieza que dispara cada linea. Una revision del layout de
/// <see cref="SampleVessel"/> podia quitar las aletas y el barrido seguia
/// diciendo "cerrada" porque el documento no se ejecuta.
///
/// Las condiciones no se copian como texto: se llaman las mismas reglas del
/// nucleo que usa el HUD en <c>game/Scripts/Hud.Telemetry.cs</c> (
/// para las aletas, 388-408 para el paracaidas y 449-467 para la torre), que son
/// <see cref="ControlSurfaceRules.IsControlSurface"/>,
/// <see cref="PartDefinition.HasParachute"/> y
/// <see cref="AbortRules.IsEscapeSystem"/>. Si una regla cambia, estas pruebas
/// cambian con ella; si una nave pierde la pieza, la prueba cae nombrando la
/// linea y la nave.
///
/// La tabla que se afirma es la del 29/11/2026 (items 265 y 272):
///
/// | nave               | Paracaidas | Torre | Aletas |
/// |--------------------|-----------:|------:|-------:|
/// | Demostracion       |          0 |     0 |      2 |
/// | Bietapa            |          0 |     0 |      0 |
/// | Nave de servicio   |          0 |     0 |      0 |
/// | Carga pesada       |          1 |     1 |      0 |
///
/// Las cuatro naves se arman desde el nucleo. Las dos del menu salen de
/// <see cref="ExampleVessels"/>, que el item 272 movio de
/// <c>game/Scripts/ExampleShips.cs</c> a <c>src/Ors.Core/Parts/</c>: mientras
/// el layout vivia en <c>Ors.Game</c>, esta suite no podia armar la unica nave
/// de fabrica con paracaidas y torre.
/// </summary>
public class LineasDelHudEnNavesDeFabricaTests
{
    private readonly ITestOutputHelper _output;

    public LineasDelHudEnNavesDeFabricaTests(ITestOutputHelper output) => _output = output;

    /// <summary>
    /// Piezas que disparan la linea <c>Aletas:</c>. El HUD recorre solo las
    /// piezas unidas (<c>Hud.Telemetry.cs:355</c>): una aleta desprendida no
    /// genera par y no enciende la linea.
    /// </summary>
    private static List<PartInstance> Aletas(Vessel nave) => nave.Parts
        .Where(part => part.Attached && ControlSurfaceRules.IsControlSurface(part.Definition))
        .ToList();

    /// <summary>
    /// Piezas que disparan la linea <c>Paracaidas:</c>. Misma condicion que el
    /// HUD (<c>Hud.Telemetry.cs:394</c>): unida y con
    /// <see cref="PartDefinition.HasParachute"/>.
    /// </summary>
    private static List<PartInstance> Paracaidas(Vessel nave) => nave.Parts
        .Where(part => part.Attached && part.Definition.HasParachute)
        .ToList();

    /// <summary>
    /// Piezas que disparan la linea <c>Torre:</c>. El HUD cuenta todas las
    /// torres de la nave, unidas o no (<c>Hud.Telemetry.cs:452-465</c>): la
    /// torre desprendida sigue nombrando la linea con el texto "usada o
    /// desprendida", asi que la condicion de existencia no exige
    /// <see cref="PartInstance.Attached"/>.
    /// </summary>
    private static List<PartInstance> Torres(Vessel nave) => nave.Parts
        .Where(part => AbortRules.IsEscapeSystem(part.Definition))
        .ToList();

    /// <summary>
    /// La nave de la partida rapida es la unica nave de fabrica que el nucleo
    /// arma y la unica que lleva la pieza de <c>Aletas:</c>: el par de
    /// <c>fin_small</c> que agrego el item 265 en la etapa de abajo
    /// (<c>SampleVessel.cs:113-117</c>). Sin esas dos piezas la linea no
    /// aparece nunca en la partida rapida.
    /// </summary>
    [Fact]
    public void NaveDeLaPartidaRapida_TieneLasAletasQueDisparanLaLinea()
    {
        Vessel nave = SampleVessel.Demo();
        List<PartInstance> aletas = Aletas(nave);

        _output.WriteLine(
            $"\"{nave.Name}\": {DescribirPiezas(aletas)} que disparan \"Aletas:\"");

        AfirmarLinea(nave, "Aletas:", esperadas: 2, piezas: aletas);

        // El numero solo vale si la pieza es la aleta del catalogo: una
        // superficie de control de otra pieza no es lo que el item 265 agrego.
        Assert.All(aletas, aleta => Assert.Equal("fin_small", aleta.Definition.Id));
    }

    /// <summary>
    /// Las dos lineas que se cerraron en la nave de menu y no en la partida
    /// rapida. Se afirma el cero a proposito: si alguien agrega un paracaidas o
    /// una torre a <see cref="SampleVessel"/>, esta prueba cae y obliga a
    /// actualizar la tabla del barrido. Los ceros son el motivo por el que
    /// <c>Paracaidas:</c> y <c>Torre:</c> solo se verifican en la Carga pesada,
    /// que el nucleo no ve.
    /// </summary>
    [Fact]
    public void NaveDeLaPartidaRapida_NoLlevaParacaidasNiTorre()
    {
        Vessel nave = SampleVessel.Demo();

        AfirmarLinea(nave, "Paracaidas:", esperadas: 0, piezas: Paracaidas(nave));
        AfirmarLinea(nave, "Torre:", esperadas: 0, piezas: Torres(nave));
    }

    /// <summary>
    /// La pila de referencia del banco de balance no lleva ninguna de las tres
    /// piezas: la unica diferencia de piezas con <see cref="SampleVessel.Demo"/>
    /// son el puerto de atraque y el par de aletas (<c>SampleVessel.cs:12-16</c>).
    /// Esta prueba es la contracara de la primera: confirma que la aleta entra
    /// solo por <c>AddFins</c> y no por la pila comun.
    /// </summary>
    [Fact]
    public void NaveDeReferencia_NoLlevaNingunaDeLasTresPiezas()
    {
        Vessel nave = SampleVessel.TwoStage();

        AfirmarLinea(nave, "Paracaidas:", esperadas: 0, piezas: Paracaidas(nave));
        AfirmarLinea(nave, "Torre:", esperadas: 0, piezas: Torres(nave));
        AfirmarLinea(nave, "Aletas:", esperadas: 0, piezas: Aletas(nave));
    }

    /// <summary>
    /// La prueba no afirma un valor fijo: afirma lo que la nave lleva. Al quitar
    /// las dos aletas de una copia armada por <see cref="SampleVessel.Demo"/> la
    /// condicion se apaga, que es lo que la prueba de arriba detectaria si el
    /// layout perdiera la pieza. Si esta prueba quedara en verde con las aletas
    /// quitadas, la derivacion estaria mirando otra cosa que la nave.
    /// </summary>
    [Fact]
    public void QuitarLasAletas_DejaLaNaveSinLaPiezaQueDisparaLaLinea()
    {
        Vessel nave = SampleVessel.Demo();
        Assert.Equal(2, Aletas(nave).Count);

        foreach (PartInstance aleta in Aletas(nave))
        {
            Assert.True(nave.RemovePart(aleta.Id), $"no se pudo quitar la pieza {aleta.Id} de {nave.Name}");
        }

        _output.WriteLine($"\"{nave.Name}\" sin aletas: {DescribirPiezas(Aletas(nave))}");

        Assert.Empty(Aletas(nave));
        Assert.DoesNotContain(nave.Parts, part => part.Definition.Id == "fin_small");
    }

    /// <summary>
    /// La nave de servicio es la del grupo de utilidades, no la de
    /// recuperacion: no lleva paracaidas, ni torre, ni aletas. Se afirma el
    /// cero a proposito, igual que en la partida rapida: si el layout gana una
    /// de esas piezas, cae y obliga a actualizar la tabla del barrido. Es la
    /// unica nave de fabrica que dispara <c>Energia:</c>, <c>Sonda:</c>,
    /// <c>RCS:</c>, <c>Anillo:</c> y <c>Carenado:</c>, asi que su composicion
    /// tambien esta vigilada por el menu (<c>Menu.cs:131</c>).
    /// </summary>
    [Fact]
    public void NaveDeServicio_NoLlevaParacaidasNiTorreNiAletas()
    {
        Vessel nave = ExampleVessels.BuildServiceShip();

        AfirmarLinea(nave, "Paracaidas:", esperadas: 0, piezas: Paracaidas(nave));
        AfirmarLinea(nave, "Torre:", esperadas: 0, piezas: Torres(nave));
        AfirmarLinea(nave, "Aletas:", esperadas: 0, piezas: Aletas(nave));
    }

    /// <summary>
    /// La Carga pesada es la unica nave de fabrica que dispara
    /// <c>Paracaidas:</c> y <c>Torre:</c> (item 265): el paracaidas de 2x1
    /// sobre la capsula y la torre de escape centrada encima. Hasta el item 272
    /// esta nave vivia en <c>Ors.Game</c> y las dos lineas quedaban verificadas
    /// solo a mano; ahora se arma desde <see cref="ExampleVessels"/> y la regla
    /// se pregunta a la nave real.
    /// </summary>
    [Fact]
    public void CargaPesada_LlevaElParacaidasYLaTorreQueDisparanLasLineas()
    {
        Vessel nave = ExampleVessels.BuildHeavyLift();
        List<PartInstance> paracaidas = Paracaidas(nave);
        List<PartInstance> torres = Torres(nave);

        _output.WriteLine(
            $"\"{nave.Name}\": {DescribirPiezas(paracaidas)} que disparan \"Paracaidas:\" "
            + $"y {DescribirPiezas(torres)} que disparan \"Torre:\"");

        AfirmarLinea(nave, "Paracaidas:", esperadas: 1, piezas: paracaidas);
        AfirmarLinea(nave, "Torre:", esperadas: 1, piezas: torres);

        // El numero solo vale si la pieza es la del catalogo: otra pieza con
        // paracaidas o con sistema de escape no es lo que el item 265 agrego.
        Assert.All(paracaidas, pieza => Assert.Equal("parachute_2x1", pieza.Definition.Id));
        Assert.All(torres, pieza => Assert.Equal("escape_tower_1x2", pieza.Definition.Id));

        // La nave de carga no lleva superficies de control: la linea
        // "Aletas:" no aparece en ella.
        AfirmarLinea(nave, "Aletas:", esperadas: 0, piezas: Aletas(nave));
    }

    /// <summary>
    /// Afirma el numero de piezas que disparan la linea con un mensaje que la
    /// nombra. El texto del fallo es la evidencia: dice la linea, la nave, lo que
    /// lleva y lo que la tabla declara.
    /// </summary>
    private static void AfirmarLinea(Vessel nave, string linea, int esperadas, List<PartInstance> piezas)
    {
        Assert.True(
            piezas.Count == esperadas,
            $"\"{linea}\": la nave \"{nave.Name}\" lleva {piezas.Count} pieza(s) que disparan la linea "
            + $"y la tabla de analisis/HUD-INALCANZABLE.md declara {esperadas} ({DescribirPiezas(piezas)})");
    }

    private static string DescribirPiezas(List<PartInstance> piezas)
        => piezas.Count == 0
            ? "ninguna pieza"
            : $"{piezas.Count} pieza(s): {string.Join(", ", piezas.Select(pieza => pieza.Definition.Id))}";
}
