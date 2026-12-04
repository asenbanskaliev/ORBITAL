using Godot;
using System;
using System.Collections.Generic;

namespace Ors.Game;

// Experimento opcional del catálogo, sin acceso al reloj, a guardados ni a físicas.
public partial class MapBrowser
{
    private const int PortraitSize = 160;
    private readonly Dictionary<string, PortraitEntry> _orbitalPortraits = new(StringComparer.Ordinal);
    private Button? _orbitalPortraitButton;
    private VBoxContainer? _orbitalPortraitCard;
    private TextureRect? _orbitalPortraitImage;
    private Label? _orbitalPortraitStatus;
    private PortraitEntry? _orbitalPortraitDisplayed;
    private bool _orbitalPortraitDesired;
    private Shader? _orbitalPortraitShader;
    private int _orbitalPortraitRequested;
    private int _orbitalPortraitCompleted;

    internal Button? OrbitalPortraitButton => _orbitalPortraitButton;
    internal TextureRect? OrbitalPortraitImage => _orbitalPortraitImage;
    internal Control? OrbitalPortraitCard => _orbitalPortraitCard;
    internal string? OrbitalPortraitStatus => _orbitalPortraitStatus?.Text;
    internal int OrbitalPortraitRequested => _orbitalPortraitRequested;
    internal int OrbitalPortraitCompleted => _orbitalPortraitCompleted;
    internal int OrbitalPortraitCount => _orbitalPortraits.Count;
    internal bool OrbitalPortraitForceUnavailableForTest { get; set; }
    internal bool OrbitalPortraitAllIdle => _orbitalPortraits.Count == 0
        || AllPortraitsDisabled();

    private bool AllPortraitsDisabled()
    {
        foreach (var entry in _orbitalPortraits.Values)
            if (entry.View.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)
                return false;
        return true;
    }

    private sealed class PortraitEntry
    {
        internal readonly SubViewport View;
        internal readonly Texture2D Texture;
        internal int Lease;
        internal bool Pending;
        internal bool Ready;
        internal PortraitEntry(SubViewport view)
        {
            View = view;
            Texture = view.GetTexture();
        }
    }

    private void InstallOrbitalPortrait(VBoxContainer content)
    {
        if (System.Environment.GetEnvironmentVariable("ORS_EXPERIMENTAL_ORBITAL_PORTRAIT") != "1")
            return;
        _orbitalPortraitButton = ButtonFor(() =>
        {
            var state = ReadState();
            if (!state.Allowed || !state.MapOpen || !CatalogOpen || !SupportsPortrait(_inspected?.CodeName))
                return;
            _orbitalPortraitDesired = !_orbitalPortraitDesired;
            RefreshOrbitalPortrait(true);
        });
        _orbitalPortraitButton.Name = "OrbitalPortraitToggle";
        _orbitalPortraitButton.CustomMinimumSize = new Vector2(0, 34);
        _orbitalPortraitButton.Hide();
        content.AddChild(_orbitalPortraitButton);

        _orbitalPortraitCard = new VBoxContainer { Name = "OrbitalPortraitCard", MouseFilter = Control.MouseFilterEnum.Ignore };
        _orbitalPortraitCard.Hide();
        content.AddChild(_orbitalPortraitCard);
        _orbitalPortraitImage = new TextureRect
        {
            Name = "OrbitalPortraitImage",
            CustomMinimumSize = new Vector2(0, 130),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _orbitalPortraitCard.AddChild(_orbitalPortraitImage);
        _orbitalPortraitStatus = Readout(_orbitalPortraitCard);
        InstallOrbitalMotion(_orbitalPortraitCard);
    }

    private static bool SupportsPortrait(string? name) => name is "Earth" or "Moon";

    private void RefreshOrbitalPortrait(bool active)
    {
        if (_orbitalPortraitButton is null || _orbitalPortraitCard is null || _orbitalPortraitImage is null || _orbitalPortraitStatus is null)
            return;
        string? selected = _inspected?.CodeName;
        bool eligible = active && CatalogOpen && SupportsPortrait(selected);
        if (!active || !CatalogOpen) _orbitalPortraitDesired = false;
        _orbitalPortraitButton.Visible = eligible;
        SetPortraitText(_orbitalPortraitButton, _orbitalPortraitDesired
            ? LunarPracticeGuide.Text("Ocultar vista 3D", "Hide 3D preview")
            : LunarPracticeGuide.Text("Ver planeta en 3D", "View planet in 3D"));
        if (!eligible || !_orbitalPortraitDesired)
        {
            HideOrbitalPortrait();
            return;
        }

        _orbitalPortraitCard.Show();
        if (OrbitalPortraitForceUnavailableForTest || DisplayServer.GetName() == "headless")
        {
            CancelPortraitDraw(_orbitalPortraitDisplayed);
            _orbitalPortraitDisplayed = null;
            _orbitalPortraitImage.Hide();
            SetPortraitText(_orbitalPortraitStatus, LunarPracticeGuide.Text("Vista 3D no disponible. Datos del mapa intactos.", "3D preview unavailable. Map data remains available."));
            return;
        }

        if (!_orbitalPortraits.TryGetValue(selected!, out var entry))
        {
            _orbitalPortraitShader ??= GD.Load<Shader>("res://Shaders/qa_planet_look.gdshader");
            if (_orbitalPortraitShader is null)
            {
                _orbitalPortraitImage.Hide();
                SetPortraitText(_orbitalPortraitStatus, LunarPracticeGuide.Text("Vista 3D no disponible. Datos del mapa intactos.", "3D preview unavailable. Map data remains available."));
                return;
            }
            entry = BuildOrbitalPortrait(selected == "Moon", _orbitalPortraitShader);
            _orbitalPortraits.Add(selected!, entry);
        }
        if (!ReferenceEquals(entry, _orbitalPortraitDisplayed))
        {
            CancelPortraitDraw(_orbitalPortraitDisplayed);
            _orbitalPortraitDisplayed = entry;
            _orbitalPortraitImage.Texture = entry.Texture;
        }

        _orbitalPortraitImage.Visible = entry.Ready;
        SetPortraitText(_orbitalPortraitStatus, entry.Ready
            ? LunarPracticeGuide.Text("Vista estilizada · iluminación fija", "Stylized preview · fixed lighting")
            : LunarPracticeGuide.Text("Preparando vista 3D…", "Preparing 3D preview…"));
        if (!entry.Ready && !entry.Pending)
            RequestOrbitalPortrait(entry);
    }

    private static void SetPortraitText(Button button, string value)
    { if (button.Text != value) button.Text = value; }
    private static void SetPortraitText(Label label, string value)
    { if (label.Text != value) label.Text = value; }

    private void HideOrbitalPortrait()
    {
        _orbitalPortraitCard!.Hide();
        _orbitalPortraitImage!.Hide();
        if (_orbitalMotionSource is not null) ResetOrbitalMotion();
        if (_orbitalPortraitDisplayed is null) return;
        CancelPortraitDraw(_orbitalPortraitDisplayed);
        _orbitalPortraitDisplayed = null;
        _orbitalPortraitImage.Texture = null;
    }

    private static void CancelPortraitDraw(PortraitEntry? entry)
    {
        if (entry is not { Pending: true }) return;
        entry.Pending = false;
        entry.Lease++;
        entry.View.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
    }

    private async void RequestOrbitalPortrait(PortraitEntry entry)
    {
        int lease = ++entry.Lease;
        entry.Pending = true;
        entry.View.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        _orbitalPortraitRequested++;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (lease != entry.Lease || !GodotObject.IsInstanceValid(entry.View)) return;
        entry.View.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        entry.Pending = false;
        entry.Ready = true;
        _orbitalPortraitCompleted++;
    }

    private PortraitEntry BuildOrbitalPortrait(bool lunar, Shader shader)
    {
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(PortraitSize, PortraitSize),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            Msaa3D = Viewport.Msaa.Msaa2X,
        };
        AddChild(world);
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("lunar", lunar);
        world.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 48, Rings = 32 },
            MaterialOverride = material,
        });
        world.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = 2.37f,
            Position = new Vector3(0, 0, 4), Current = true,
        });
        return new PortraitEntry(world);
    }
}
