using System.Collections.Generic;
using Godot;
using Ors.Core.Physics;
using Ors.Core.Text;
using Ors.Core.World;

namespace Ors.Game;

public partial class MapBrowser
{
    internal bool CatalogOpen { get; private set; }
    internal Button CatalogButton { get; private set; } = null!;
    internal ScrollContainer ContentScroll { get; private set; } = null!;
    internal bool HasBodyRow(CelestialBody body) => _buttons.ContainsKey(body);
    internal string InspectedText => _details.Text;

    private void InstallDestinationCatalog(Container content)
    {
        CatalogButton = ButtonFor(() =>
        {
            var state = ReadState();
            if (!state.Allowed || !state.MapOpen)
                return;
            CatalogOpen = !CatalogOpen;
            _inspected = null;
            FillBodies(state.Sim);
            ContentScroll.ScrollVertical = 0;
            RefreshCatalogLabel();
            UpdateText(state.Target);
        });
        CatalogButton.Name = "ExploreDestinationCatalog";
        CatalogButton.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        content.AddChild(CatalogButton);
    }

    private void RefreshCatalogLabel()
    {
        CatalogButton.Text = CatalogOpen
            ? LunarPracticeGuide.Text("Destinos locales", "Local destinations")
            : LunarPracticeGuide.Text("Catálogo", "Catalogue");
        CatalogButton.TooltipText = CatalogOpen
            ? LunarPracticeGuide.Text("Volver a destinos locales", "Back to local destinations")
            : LunarPracticeGuide.Text("Explorar catálogo", "Browse catalogue");
    }

    private string CatalogReason()
        => LunarPracticeGuide.Text("Solo consulta. No planifica viajes.", "Inspect only. Does not plan trips.");

    private static IEnumerable<CelestialBody> CatalogueBodies(FlightSimulator flight)
        => flight.World.BodiesByDepth();

    private static string CatalogueName(CelestialBody body)
        => Localization.Current == Language.English
            ? body.CodeName.Replace('_', ' ')
            : body.DisplayName;
}
