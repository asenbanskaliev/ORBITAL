using Ors.Core.Numerics;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Regla del area frontal (item 401): la nave expone al aire la silueta que mira
/// al flujo, sumada por pieza, y el resultado es lineal en el ancho.
///
/// La referencia suma longitud de contorno por pieza, no una sola seccion
/// (analisis/AERO-TERMICA.md, fila 4). Por eso una pieza que va detras de
/// otra, tapada por ella, no aporta area, y dos piezas al lado si. ORS no tiene
/// poligonos por pieza: aproxima cada pieza con su rectangulo de rejilla y mide
/// el ancho proyectado de costado al flujo. El coeficiente 0,5 es el del cono de
/// 45 grados, que es la forma con la que la referencia y la formula anterior
/// coincidian a 2 m de ancho.
/// </summary>
public sealed class FrontalAreaTests
{
    private static Vessel Ship(params (string Id, double X, double Y, int Rotation)[] parts)
    {
        var vessel = new Vessel("Nave");
        foreach (var part in parts)
        {
            vessel.AddPart(PartCatalog.Require(part.Id), part.X, part.Y, part.Rotation);
        }

        return vessel;
    }

    /// <summary>
    /// Dos piezas iguales en fila a lo largo del flujo no duplican el area: la
    /// que va detras queda tapada por la de adelante.
    /// </summary>
    [Fact]
    public void DosPiezasEnFila_NoDuplicanElArea()
    {
        var una = Ship(("tank_2x4", 0, 0, 0));
        var dos = Ship(("tank_2x4", 0, 0, 0), ("tank_2x4", 0, 4, 0));

        Assert.Equal(1.0, una.DragArea, 6);
        Assert.Equal(1.0, dos.DragArea, 6);

        // Sin piezas la union es vacia: cero, no un error ni un rango sin
        // inicializar. Ancla la guarda del conjunto vacio de la union.
        Assert.Equal(0.0, Ship().DragArea, 6);
    }

    /// <summary>
    /// Dos piezas lado a lado si suman: el aire golpea las dos porque ninguna
    /// tapa a la otra.
    /// </summary>
    [Fact]
    public void DosPiezasLadoALado_SumanElArea()
    {
        var una = Ship(("tank_2x4", 0, 0, 0));
        var dos = Ship(("tank_2x4", 0, 0, 0), ("tank_2x4", 2, 0, 0));

        Assert.Equal(1.0, una.DragArea, 6);
        Assert.Equal(2.0, dos.DragArea, 6);

        // Una pieza desprendida ya no forma parte de la nave: no aporta silueta
        // aunque siga en la lista de piezas.
        var suelta = Ship(("tank_2x4", 0, 0, 0), ("tank_2x4", 2, 0, 0));
        suelta.Parts[1].Attached = false;
        Assert.Equal(1.0, suelta.DragArea, 6);

        // Tres franjas separadas por un hueco se acumulan: 2 + 2 + 2 m de ancho.
        // Dos franjas no alcanzan: la ultima siempre se suma al cerrar la union.
        var separadas = Ship(
            ("tank_2x4", 0, 0, 0),
            ("tank_2x4", 3, 0, 0),
            ("tank_2x4", 6, 0, 0));
        Assert.Equal(3.0, separadas.DragArea, 6);
    }

    /// <summary>
    /// El area crece con el ancho, no con su cuadrado: 1 m da 0,5 m2, 2 m da 1 m2
    /// y 4 m da 2 m2. La formula anterior daba 0,25, 1 y 4.
    /// </summary>
    [Fact]
    public void ElAreaCreceLinealmenteConElAncho()
    {
        Assert.Equal(0.5, Ship(("tank_1x2", 0, 0, 0)).DragArea, 6);
        Assert.Equal(1.0, Ship(("tank_2x4", 0, 0, 0)).DragArea, 6);
        Assert.Equal(2.0, Ship(("gravity_ring_4x2", 0, 0, 0)).DragArea, 6);
    }

    /// <summary>
    /// La direccion del flujo elige la silueta. El mismo casco de 2x8 expone 1 m^2
    /// si el aire llega por la cola y 4 m^2 si llega de costado.
    ///
    /// Esta es la parte que la formula vieja no podia representar: no tenia eje
    /// de flujo y leia siempre el ancho de la definicion.
    /// </summary>
    [Fact]
    public void ElEjeDelFlujo_EligeLaSilueta()
    {
        var hull = Ship(("tank_2x8", 0, 0, 0));

        Assert.Equal(1.0, hull.FrontalArea(Vec2d.Up), 6);
        Assert.Equal(4.0, hull.FrontalArea(Vec2d.Right), 6);

        // Un eje nulo se lee como la cola (+Y), igual que DragArea.
        Assert.Equal(1.0, hull.FrontalArea(Vec2d.Zero), 6);

        // A -30 grados el lateral tiene las dos componentes de signo distinto y
        // los cuatro vertices del rectangulo hacen falta: el ancho proyectado es
        // 5,732 m (2,866 m2), no la diagonal de 2,268 m (1,134 m2).
        Assert.Equal(2.866, hull.FrontalArea(AxisAt(-30)), 3);
    }

    /// <summary>
    /// La rotacion de la pieza cambia la silueta que ve el flujo de reposo: un
    /// casco 2x8 de frente expone 2 m y girado expone 8 m. La formula anterior
    /// leia el ancho de la definicion y girada daba 16 m2.
    /// </summary>
    [Fact]
    public void LaRotacionDeLaPieza_CambiaLaSilueta()
    {
        var deFrente = Ship(("tank_2x8", 0, 0, 0));
        var deCostado = Ship(("tank_2x8", 0, 0, 1));

        Assert.Equal(1.0, deFrente.DragArea, 6);
        Assert.Equal(4.0, deCostado.DragArea, 6);
    }

    /// <summary>
    /// La silueta es la union geometrica de los rectangulos proyectados, no la
    /// suma de las piezas destapadas ni el ancho de la mas ancha (item 403).
    ///
    /// Dos tanques de 2 m desplazados 1 m de costado comparten 1 m de silueta:
    /// la union mide 3 m. La sombra binaria del 401 daba 2 m —la de adelante,
    /// como si la de atras no asomara— y la suma ingenua daria 4.
    /// </summary>
    [Fact]
    public void DosPiezasDesplazadas_SumanSoloLoQueNoSeSolapa()
    {
        var desplazadas = Ship(("tank_2x4", 0, 0, 0), ("tank_2x4", 1, 4, 0));

        Assert.Equal(1.5, desplazadas.DragArea, 6);

        // Una pieza angosta detras de una ancha: su intervalo cae entero dentro
        // del de la ancha y la union conserva el borde de la ancha. Con el
        // intervalo que reemplaza en vez del maximo daria 1,5 m2.
        var tapada = Ship(("tank_4x8", 0, 0, 0), ("tank_1x2", 1, 8, 0));

        Assert.Equal(2.0, tapada.DragArea, 6);
    }

    /// <summary>
    /// La pila minima de la carrera, medida en los cuatro angulos del informe
    /// (analisis/ARRASTRE-ASCENSO.md): la union recupera lo que la sombra
    /// binaria cobraba de mas a 5 y 30 grados, y coincide en los extremos.
    ///
    /// Misma pila que <see cref="BalanceMarginTests"/>.PilaMinima: motor Kolibri,
    /// tanque 1x2, capsula de 4 t, paracaidas y aleta al costado del tanque.
    /// </summary>
    [Fact]
    public void LaPilaMinima_ExponeLaUnionDeSusSiluetas()
    {
        Vessel pila = PilaMinima();

        Assert.Equal(1.500, pila.FrontalArea(AxisAt(0)), 3);
        Assert.Equal(1.625, pila.FrontalArea(AxisAt(5)), 3);
        Assert.Equal(2.366, pila.FrontalArea(AxisAt(30)), 3);
        Assert.Equal(3.000, pila.FrontalArea(AxisAt(90)), 3);
    }

    /// <summary>
    /// La silueta no depende de donde esta la nave en la rejilla: un tanque 2x4
    /// corrido a coordenadas negativas expone la misma area que en el origen.
    ///
    /// Ancla los dos extremos del intervalo proyectado: con el minimo o el
    /// maximo inicializados en cero, la proyeccion que cae del otro lado del
    /// origen estira la silueta a 2,5 m2.
    /// </summary>
    [Fact]
    public void LaSilueta_NoDependeDeLaPosicionEnLaRejilla()
    {
        var corrido = Ship(("tank_2x4", -5, -5, 0));

        Assert.Equal(1.0, corrido.DragArea, 6);
        Assert.Equal(2.0, corrido.FrontalArea(Vec2d.Right), 6);
    }

    /// <summary>Eje del aire girado el angulo indicado desde la cola, en grados.</summary>
    private static Vec2d AxisAt(double degrees)
        => Vec2d.Up.Rotate(degrees * System.Math.PI / 180.0);

    /// <summary>
    /// Pila minima del catalogo, con la disposicion de
    /// <see cref="BalanceMarginTests"/>. Se escribe aca para no atar esta prueba
    /// de geometria a un helper privado de otra suite.
    /// </summary>
    private static Vessel PilaMinima()
    {
        var vessel = new Vessel("Pila mínima");
        vessel.AddPart(PartCatalog.Require("engine_kolibri"), 0.0, 0.0);
        vessel.AddPart(PartCatalog.Require("tank_1x2"), 0.0, 1.0);
        vessel.AddPart(PartCatalog.Require("capsule_small"), 0.0, 3.0);
        vessel.AddPart(PartCatalog.Require("parachute_2x1"), 0.0, 5.0);
        vessel.AddPart(PartCatalog.Require("fin_small"), 2.0, 1.0);
        return vessel;
    }
}
