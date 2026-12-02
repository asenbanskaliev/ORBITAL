using Ors.Core.Parts;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Paleta de colores propios por pieza: qué colores ofrece, que el ciclo vuelva
/// al color del catálogo y que un color ajeno a la lista no quede fuera del
/// recorrido.
///
/// El color viaja con la pieza (<see cref="PartInstance.CustomColor"/>) y el
/// renderizador lo pinta; lo que esta clase fija es la autoría: el orden de la
/// paleta y la vuelta al color de fábrica.
/// </summary>
public class PartColorPaletteTests
{
    [Fact]
    public void SinColorPropio_ElPrimerToquePintaElPrimerColor()
    {
        Assert.Equal(PartColorPalette.Colors[0], PartColorPalette.Next(null));
    }

    [Fact]
    public void ElCicloRecorreLaPaletaEnteraYVuelveAlCatalogo()
    {
        PartColor? actual = null;

        for (int i = 0; i < PartColorPalette.Colors.Count; i++)
        {
            actual = PartColorPalette.Next(actual);
            Assert.Equal(PartColorPalette.Colors[i], actual);
        }

        Assert.Null(PartColorPalette.Next(actual));
    }

    [Fact]
    public void UnColorQueNoEstaEnLaPaleta_VuelveAlPrimero()
    {
        var ajeno = new PartColor(1, 2, 3);

        Assert.Equal(PartColorPalette.Colors[0], PartColorPalette.Next(ajeno));
    }

    [Fact]
    public void LaPaleta_TieneColoresDistintosYNoVacios()
    {
        Assert.True(PartColorPalette.Colors.Count >= 4);

        for (int i = 0; i < PartColorPalette.Colors.Count; i++)
        {
            PartColor color = PartColorPalette.Colors[i];

            Assert.False(color.R == 0 && color.G == 0 && color.B == 0);

            for (int j = i + 1; j < PartColorPalette.Colors.Count; j++)
            {
                Assert.NotEqual(color, PartColorPalette.Colors[j]);
            }
        }
    }
}
