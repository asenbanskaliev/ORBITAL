using Ors.Core.Career;
using Ors.Core.Text;

namespace Ors.Game;

/// <summary>
/// Texto visible de una mejora de carrera.
///
/// El nombre y la descripcion del catalogo son datos del nucleo y no se tocan:
/// la clave estable es el identificador de la mejora. Lo que el jugador lee se
/// resuelve contra la tabla de textos por <c>upgrade.&lt;id&gt;.name</c> y
/// <c>upgrade.&lt;id&gt;.description</c>. Sin clave, se conserva el identificador
/// para reconocer la mejora y no se muestra prosa del catálogo en otro idioma.
/// </summary>
internal static class UpgradeText
{
    /// <summary>Nombre visible de la mejora en el idioma activo.</summary>
    internal static string Name(CareerUpgrade upgrade)
    {
        System.ArgumentNullException.ThrowIfNull(upgrade);

        return Value(upgrade, "name", upgrade.Id);
    }

    /// <summary>Descripcion visible de la mejora en el idioma activo.</summary>
    internal static string Description(CareerUpgrade upgrade)
    {
        System.ArgumentNullException.ThrowIfNull(upgrade);

        return Value(upgrade, "description", Localization.Get("shop.descriptionUnavailable"));
    }

    private static string Value(CareerUpgrade upgrade, string field, string fallback)
    {
        string key = $"upgrade.{upgrade.Id}.{field}";

        return Localization.Has(key) ? Localization.Get(key) : fallback;
    }
}
