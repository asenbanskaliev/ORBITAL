using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private const string MapCreditIndexPath = "Assets/PlanetMaps/CREDITOS-MAPA.json";

    private sealed record MapCreditGroup(string Id, string Es, string En, string? Aviso,
        string? ResumenEs, string? ResumenEn, string? Referencia);
    private sealed record MapCreditIndex(int Version, MapCreditGroup[] Registros);

    private MapCreditGroup[] _mapCreditGroups = Array.Empty<MapCreditGroup>();
    private LinkButton? _mapCreditsLink;
    private AcceptDialog? _mapCreditsDialog;
    private OptionButton? _mapCreditsIndex;
    private RichTextLabel? _mapCreditsText;

    private static bool CreditsInEnglish => Localization.Current == Language.English;
    private static string CreditsTitle => CreditsInEnglish ? "Map credits" : "Créditos del mapa";
    private static byte[] MapCreditBytes(string relative) => Godot.FileAccess.GetFileAsBytes("res://" + relative);
    private static string MapCreditText(byte[] bytes) => Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');

    private void AddMapCreditsLink()
    {
        if (!Godot.FileAccess.FileExists("res://" + MapCreditIndexPath))
            return;

        _mapCreditsLink = new LinkButton
        {
            Name = "MapAssetCredits",
            Text = CreditsTitle,
            FocusMode = Control.FocusModeEnum.All,
        };
        _mapCreditsLink.AddThemeFontSizeOverride("font_size", 15);
        _mapCreditsLink.Pressed += OpenMapCredits;
        AddChild(_mapCreditsLink);
        _mapCreditsLink.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _mapCreditsLink.OffsetLeft = 18;
        _mapCreditsLink.OffsetTop = -39;
        _mapCreditsLink.OffsetRight = 174;
        _mapCreditsLink.OffsetBottom = -10;
    }

    private void RefreshMapCreditsLink()
    {
        if (_mapCreditsLink is not null)
            _mapCreditsLink.Text = CreditsTitle;
    }

    private void OpenMapCredits()
    {
        if (_mapCreditsDialog is null)
        {
            _mapCreditsDialog = new AcceptDialog { Name = "MapAssetCreditsDialog" };
            var column = new VBoxContainer { Name = "MapCreditsColumn" };
            column.AddThemeConstantOverride("separation", 10);
            _mapCreditsIndex = new OptionButton { Name = "MapCreditsIndex" };
            _mapCreditsIndex.ItemSelected += index => DisplayMapCredit((int)index);
            _mapCreditsText = new RichTextLabel
            {
                Name = "MapAssetAttribution",
                SelectionEnabled = true,
                ScrollActive = true,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            column.AddChild(_mapCreditsIndex);
            column.AddChild(_mapCreditsText);
            _mapCreditsDialog.AddChild(column);
            AddChild(_mapCreditsDialog);
        }

        try
        {
            var index = JsonSerializer.Deserialize<MapCreditIndex>(MapCreditText(MapCreditBytes(MapCreditIndexPath)),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            _mapCreditGroups = index is { Version: 1 } ? index.Registros ?? Array.Empty<MapCreditGroup>() : Array.Empty<MapCreditGroup>();
        }
        catch (JsonException)
        {
            _mapCreditGroups = Array.Empty<MapCreditGroup>();
        }

        _mapCreditsIndex!.Clear();
        foreach (var group in _mapCreditGroups)
            _mapCreditsIndex.AddItem(CreditsInEnglish ? group.En : group.Es);
        _mapCreditsIndex.Visible = _mapCreditGroups.Length > 0;
        if (_mapCreditsIndex.Visible)
            _mapCreditsIndex.Select(0);
        DisplayMapCredit(0);
        _mapCreditsDialog.Title = CreditsTitle;
        _mapCreditsDialog.GetOkButton().Text = CreditsInEnglish ? "Close" : "Cerrar";
        Vector2 size = GetViewportRect().Size;
        _mapCreditsText!.CustomMinimumSize = new Vector2(
            Mathf.Clamp(size.X - 80, 260, 640), Mathf.Clamp(size.Y - 150, 160, 310));
        _mapCreditsDialog.PopupCentered();
    }

    private void DisplayMapCredit(int index)
    {
        var group = (uint)index < (uint)_mapCreditGroups.Length ? _mapCreditGroups[index] : null;
        string? source = group?.Aviso is { } path ? MapCreditText(MapCreditBytes(path))
            : group is null ? null : (CreditsInEnglish ? group.ResumenEn : group.ResumenEs) + "\n\n" + group.Referencia;
        _mapCreditsText!.Text = string.IsNullOrWhiteSpace(source)
            ? (CreditsInEnglish ? "The attribution is not available in this copy." : "El aviso no está disponible en esta copia.")
            : FormatMapCredit(source);
        _mapCreditsText.ScrollToLine(0);
    }

    private static string FormatMapCredit(string markdown)
    {
        // Los avisos empaquetados son la fuente de verdad. Quitar el marcado
        // editorial, conservar hipervínculos completos y convertir filas de
        // tabla en bloques para que sean legibles en una ventana estrecha.
        var text = new StringBuilder();
        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.StartsWith('|'))
            {
                if (line.All(c => c is '|' or ':' or '-' or ' '))
                    continue;
                line = string.Join("\n", line.Trim('|').Split('|', StringSplitOptions.TrimEntries)) + "\n";
            }
            line = Regex.Replace(line, @"\[([^\]]+)\]\((https?://[^)]+)\)", "$1 — $2");
            text.AppendLine(line.TrimStart('#', ' ').Replace("**", "").Replace("`", ""));
        }
        return text.ToString();
    }

    private async void TestMapCreditsExport()
    {
        Language originalLanguage = Localization.Current;
        try
        {
            static void Need(bool condition, string problem)
            {
                if (!condition)
                    throw new InvalidOperationException(problem);
            }

            var root = GetTree().Root;
            string[] requested = (System.Environment.GetEnvironmentVariable("ORS_MAP_CREDIT_WINDOW") ?? "1280x720").Split('x');
            var size = new Vector2I(int.Parse(requested[0]), int.Parse(requested[1]));
            root.ContentScaleSize = size;
            root.Size = size;
            var language = System.Environment.GetEnvironmentVariable("ORS_MAP_CREDIT_LANG") == "en"
                ? Language.English : Language.Spanish;
            Localization.SetLanguage(language);
            RefreshMapCreditsLink();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            Need(_mapCreditsLink is not null && _mapCreditsLink.IsVisibleInTree()
                && _mapCreditsLink.Text == CreditsTitle, "el enlace del menú no aparece en su idioma");
            Rect2 link = _mapCreditsLink!.GetGlobalRect();
            Need(GetViewportRect().Encloses(link), "el enlace queda fuera de ventana");
            Vector2 point = link.GetCenter();
            foreach (bool pressed in new[] {true, false})
            {
                using var click = new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left, Pressed = pressed, Position = point, GlobalPosition = point,
                };
                GetViewport().PushInput(click, true);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Need(_mapCreditsDialog?.Visible == true && _mapCreditsDialog!.Title == CreditsTitle
                && _mapCreditsIndex?.ItemCount == _mapCreditGroups.Length && _mapCreditGroups.Length > 0,
                "el clic del menú no abrió las fichas del crédito");

            int exportedNotices = 0;
            PrintPackedHash(MapCreditIndexPath);
            for (int i = 0; i < _mapCreditGroups.Length; i++)
            {
                var group = _mapCreditGroups[i];
                ChooseCredit(i);
                Need(_mapCreditsIndex!.GetItemText(i) == (CreditsInEnglish ? group.En : group.Es)
                    && !string.IsNullOrWhiteSpace(_mapCreditsText!.Text)
                    && !_mapCreditsText.Text.Contains("**", StringComparison.Ordinal),
                    "no se presentó el texto de " + group.Id);
                if (group.Aviso is { } path)
                {
                    PrintPackedHash(path);
                    exportedNotices++;
                }
                else
                    Need(group.Referencia is { Length: > 0 } && _mapCreditsText!.Text.Contains(group.Referencia),
                        "falta el enlace de respaldo para " + group.Id);
            }

            int interiors = Array.FindIndex(_mapCreditGroups, g => g.Id == "interiores");
            Need(interiors >= 0, "falta el índice de planetas interiores");
            ChooseCredit(interiors);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var scroll = _mapCreditsText!.GetVScrollBar();
            double range = scroll.MaxValue - scroll.Page;
            Need(range > 0 && _mapCreditsText.Text.Contains("INOVE", StringComparison.Ordinal)
                && _mapCreditsText.Text.Contains("https://creativecommons.org/licenses/by/4.0/", StringComparison.Ordinal),
                "el aviso largo no tiene scroll o le falta atribución");
            scroll.Value = Math.Min(50, range);
            Need(scroll.Value > 0, "no se puede desplazar el aviso largo");
            scroll.Value = 0;

            string output = System.Environment.GetEnvironmentVariable("ORS_MAP_CREDIT_CAPTURE") ?? "";
            if (output.Length > 0)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var texture = _mapCreditsDialog!.GetTexture();
                using var image = texture.GetImage();
                Need(!image.IsEmpty() && image.GetWidth() >= 260 && image.GetHeight() >= 160
                    && image.SavePng(output) == Error.Ok, "no se pudo guardar la vista nativa del crédito");
            }
            _mapCreditsDialog!.Hide();
            GD.Print($"MAPCREDIT OK lang={(CreditsInEnglish ? "en" : "es")} groups={_mapCreditGroups.Length} notices={exportedNotices} mouse=True scroll=True");
            SelfTest.Quit(0);
        }
        catch (Exception problem)
        {
            GD.PrintErr("MAPCREDIT ERROR " + problem);
            SelfTest.Quit(1);
        }
        finally { Localization.SetLanguage(originalLanguage); }

        void ChooseCredit(int i)
        {
            _mapCreditsIndex!.Select(i);
            _mapCreditsIndex.EmitSignal(OptionButton.SignalName.ItemSelected, (long)i);
        }

        static void PrintPackedHash(string path)
        {
            byte[] data = MapCreditBytes(path);
            if (data.Length == 0)
                throw new InvalidOperationException("sin aviso en PCK: " + path);
            GD.Print($"MAPCREDIT PCK {Convert.ToHexString(SHA256.HashData(data))}  {path}");
        }
    }
}
