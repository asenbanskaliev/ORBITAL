using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

public partial class Menu
{
    private const string TritonCreditPath = "res://Assets/PlanetMaps/TRITON-CREDITO.md";
    private LinkButton? _mapCreditsLink;
    private AcceptDialog? _mapCreditsDialog;
    private RichTextLabel? _mapCreditsText;

    private static bool CreditsInEnglish => Localization.Current == Language.English;
    private static string CreditsTitle => CreditsInEnglish ? "Map credits" : "Créditos del mapa";

    private void AddMapCreditsLink()
    {
        if (!Godot.FileAccess.FileExists(TritonCreditPath))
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
        byte[] source = Godot.FileAccess.GetFileAsBytes(TritonCreditPath);
        if (source.Length == 0)
            return;

        if (_mapCreditsDialog is null)
        {
            _mapCreditsDialog = new AcceptDialog { Name = "MapAssetCreditsDialog" };
            _mapCreditsText = new RichTextLabel
            {
                Name = "MapAssetAttribution",
                SelectionEnabled = true,
                ScrollActive = true,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            _mapCreditsDialog.AddChild(_mapCreditsText);
            AddChild(_mapCreditsDialog);
        }

        // Una sola fuente de atribución. Presentar los enlaces como texto
        // seleccionable permite copiar la URL sin salir del juego.
        string text = Encoding.UTF8.GetString(source).TrimStart('\uFEFF');
        _mapCreditsText!.Text = Regex.Replace(text, @"\[([^\]]+)\]\((https?://[^)]+)\)", "$1 — $2")
            .Replace("**", "").Replace("`", "").Replace("# ", "");
        _mapCreditsDialog.Title = CreditsTitle;
        _mapCreditsDialog.GetOkButton().Text = CreditsInEnglish ? "Close" : "Cerrar";
        Vector2 size = GetViewportRect().Size;
        _mapCreditsText.CustomMinimumSize = new Vector2(
            Mathf.Clamp(size.X - 80, 260, 640), Mathf.Clamp(size.Y - 120, 160, 310));
        _mapCreditsDialog.PopupCentered();
    }

    private async void TestTritonExportCredit()
    {
        Language originalLanguage = Localization.Current;
        try
        {
            byte[] data = Godot.FileAccess.GetFileAsBytes(TritonCreditPath);
            if (data.Length == 0 || _mapCreditsLink is null || !_mapCreditsLink.IsVisibleInTree())
                throw new System.InvalidOperationException("No se puede consultar el crédito empaquetado");
            Localization.SetLanguage(Language.Spanish);
            RefreshMapCreditsLink();
            if (_mapCreditsLink.Text != "Créditos del mapa")
                throw new System.InvalidOperationException("Falta el enlace en español");
            Localization.SetLanguage(Language.English);
            RefreshMapCreditsLink();
            if (_mapCreditsLink.Text != "Map credits")
                throw new System.InvalidOperationException("Falta el enlace en inglés");
            _mapCreditsLink.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            string visible = _mapCreditsText?.Text ?? "";
            if (_mapCreditsDialog?.Visible != true || _mapCreditsDialog.Title != "Map credits"
                || !visible.Contains("Michael T. Bland")
                || !visible.Contains("https://creativecommons.org/licenses/by/4.0/")
                || !visible.Contains("https://upload.wikimedia.org/wikipedia/commons/9/95/Triton.usgs23.png"))
                throw new System.InvalidOperationException("El diálogo no muestra la atribución completa");
            _mapCreditsDialog.Hide();
            string sha = System.Convert.ToHexString(SHA256.HashData(data));
            GD.Print($"TRITON CREDIT OK PCK={sha} bytes={data.Length} dialog=True ES=True EN=True");
            SelfTest.Quit(0);
        }
        catch (System.Exception error)
        {
            GD.PrintErr("TRITON CREDIT ERROR " + error.Message);
            SelfTest.Quit(1);
        }
        finally { Localization.SetLanguage(originalLanguage); }
    }
}
