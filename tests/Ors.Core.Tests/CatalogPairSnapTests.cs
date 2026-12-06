using Ors.Core.Numerics;
using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

public sealed class CatalogPairSnapTests
{
    // Cruce sin repeticiones; cada fila prueba ambas direcciones de montaje.
    public static IEnumerable<object[]> Parejas()
    {
        string[] ids = PartCatalog.All.Select(p => p.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        for (int i = 0; i < ids.Length; i++)
        for (int j = i + 1; j < ids.Length; j++)
            yield return [ids[i], ids[j]];
    }

    [Fact]
    public void LaMatrizCruzaLos465ParesDistintosDelCatalogoActual()
    {
        var pares = Parejas().Select(row => ((string)row[0], (string)row[1])).ToArray();
        Assert.Equal(465, pares.Length);
        Assert.Equal(465, pares.Distinct().Count());
        Assert.All(pares, par => Assert.True(StringComparer.Ordinal.Compare(par.Item1, par.Item2) < 0));
        Assert.Equal(31, pares.SelectMany(par => new[] { par.Item1, par.Item2 }).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Parejas))]
    public void ElImanPrevisualizaAmbosContactosYDetectaElLadoOcupado(string primero, string segundo)
    {
        Comprobar(primero, segundo, 0);
        Comprobar(primero, segundo, 1);
        Comprobar(segundo, primero, 0);
        Comprobar(segundo, primero, 1);
    }

    private static void Comprobar(string soporteId, string movilId, int giro)
    {
        var soporte = PartCatalog.Require(soporteId);
        var movil = PartCatalog.Require(movilId);
        double ancho = giro == 0 ? movil.Width : movil.Height;
        double alto = giro == 0 ? movil.Height : movil.Width;
        // Coordenada fraccionaria deliberada: caer a rejilla no cuenta como encaje.
        const double baseY = .25;
        double costado = soporte.Width / 2;
        var soporteRect = new GridRect(-costado, baseY, costado, baseY + soporte.Height);
        var puntero = new Vec2d(costado + .125, baseY);
        var esperado = new Vec2d(costado, baseY);
        var ocupado = new[] { soporteRect };
        string caso = $"{soporteId} <- {movilId}, giro={giro}";
        var libre = DesignSnap.Resolve(puntero, ancho, alto, ocupado, DesignPlacementMode.Magnet, true);
        Assert.True(libre == esperado, $"{caso}: encaje libre esperado {esperado}, obtenido {libre}");

        var derecha = new GridRect(costado, baseY, costado + ancho, baseY + alto);
        var izquierda = new GridRect(-costado - ancho, baseY, -costado, baseY + alto);
        double centroContacto = baseY + Math.Min(soporte.Height, alto) / 2;
        Assert.True(DesignPlacement.Contact(soporteRect, derecha) == new Vec2d(costado, centroContacto),
            $"{caso}: no aparece el punto de contacto derecho");
        Assert.True(DesignPlacement.Contact(soporteRect, izquierda) == new Vec2d(-costado, centroContacto),
            $"{caso}: no aparece el punto de contacto izquierdo");

        var bloqueado = new[] { soporteRect, izquierda };
        Assert.True(DesignSnap.Resolve(puntero, ancho, alto, bloqueado, DesignPlacementMode.Magnet, false) == esperado,
            $"{caso}: el obstáculo opuesto no debe bloquear el modo simple");
        var previsto = DesignSnap.Resolve(puntero, ancho, alto, bloqueado, DesignPlacementMode.Magnet, true);
        var rejilla = new Vec2d(Math.Floor(puntero.X), Math.Floor(puntero.Y));
        Assert.True(previsto == rejilla, $"{caso}: con espejo ocupado se esperaba rejilla {rejilla}, se obtuvo {previsto}");
        Assert.True(DesignPlacement.Assess(bloqueado, derecha, izquierda) == DesignPlacementReason.OverlapExisting,
            $"{caso}: el candidato magnético no se reconoce como solapado");

        // Contrato genérico de la rejilla, no elegibilidad de catálogo/carrera.
        // El módulo central, por ejemplo, restringe su colocación en el editor.
        var nave = new Vessel("Banco de contacto");
        nave.AddPart(soporte, -costado, baseY);
        var (original, espejo) = nave.AddMirrored(movil, esperado.X, esperado.Y, giro, axisX: 0);
        Assert.True(GridRect.Of(original) == derecha && GridRect.Of(espejo) == izquierda,
            $"{caso}: la huella colocada no coincide con la prevista");
        Assert.Equal((4 - giro) % 4, espejo.Rotation);
    }
}
