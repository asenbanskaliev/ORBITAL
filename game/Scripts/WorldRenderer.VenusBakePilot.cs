using Godot;

namespace Ors.Game;

public partial class WorldRenderer
{
    // Sin pantalla ni con el interruptor de comparación se usa el shader directo.
    internal readonly bool VenusNearBakeRequested = DisplayServer.GetName() != "headless"
        && OS.GetEnvironment("ORS_DIAG_VENUS_NEAR_BAKE") == "1";
    internal bool ForceVenusNearBakeOffForTest { get; set; }
    internal bool HoldVenusNearBakeCompletionForTest { get; set; }
    private const int VenusBakeMaxSide = 1550;
    private const ulong VenusBakeZoomSettleMs = 160;
    private const ulong VenusBakeTimeoutMs = 500;
    private SubViewport? _venusBakeView;
    private TextureRect? _venusBakeQuad;
    private CanvasItemMaterial? _venusBakeBlend;
    private bool _venusBakeInstallScheduled, _venusBakePending;
    private bool _venusBakeUnavailable;
    private ulong _venusBakePendingSince;
    private int _venusBakeSizeCandidate, _venusBakeReadySize, _venusBakeReadyPose = -1, _venusBakePendingPose;
    private ulong _venusBakeSizeStamp;
    internal int VenusNearBakeTextures => _venusBakeView is null ? 0 : 1;
    internal bool VenusNearBakeDisplayed { get; private set; }
    internal bool VenusNearBakeReadyForPose => VenusNearBakeDisplayed && _venusBakeReadyPose == VenusNearUpdates;
    internal int VenusNearBakeRequests { get; private set; }
    internal int VenusNearBakeCompletions { get; private set; }
    internal int VenusNearBakeTimeouts { get; private set; }

    private bool TryPrepareVenusBake(float diameter, bool freeze, ulong wall)
    {
        int side = Mathf.CeilToInt(diameter);
        if (!VenusNearBakeRequested || ForceVenusNearBakeOffForTest || _venusBakeUnavailable
            || side < 2 || side > VenusBakeMaxSide)
            return false;
        if (_venusBakePending && wall - _venusBakePendingSince >= VenusBakeTimeoutMs)
        {
            // No mostrar indefinidamente una pose antigua si el renderizador
            // deja de confirmar la textura. El shader directo sigue disponible.
            _venusBakeUnavailable = true;
            VenusNearBakeTimeouts++;
            ReleaseVenusBake();
            return false;
        }
        if (_venusBakeSizeCandidate != side)
        {
            _venusBakeSizeCandidate = side;
            _venusBakeSizeStamp = wall;
        }
        if (_venusBakeView is null)
        {
            if (!_venusBakeInstallScheduled && !freeze)
            {
                _venusBakeInstallScheduled = true;
                Callable.From(InstallVenusBake).CallDeferred();
            }
            return false;
        }
        if (!_venusBakePending && !freeze && wall - _venusBakeSizeStamp >= VenusBakeZoomSettleMs
            && (_venusBakeReadySize != side || _venusBakeReadyPose != VenusNearUpdates))
        {
            if (_venusBakeReadySize != side)
            {
                // No presentar una textura vacía mientras se redimensiona. El
                // material directo sigue dibujando la misma pose entretanto.
                _venusBakeReadySize = 0;
                _venusBakeView.Size = new Vector2I(side, side);
                _venusBakeQuad!.Size = new Vector2(side, side);
            }
            _venusBakePending = true;
            _venusBakePendingSince = wall;
            _venusBakePendingPose = VenusNearUpdates;
            VenusNearBakeRequests++;
            _venusBakeView.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
        // Una pose anterior sigue disponible, no se toma la textura por CPU.
        return _venusBakeReadySize == side;
    }

    private void InstallVenusBake()
    {
        if (!IsInsideTree() || _venusNearMaterial is null || _venusNearUv is null) return;
        var ownViewport = new SubViewport
        {
            Size = new Vector2I(2, 2),
            TransparentBg = true,
            World2D = new World2D(),
            Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        };
        _venusBakeQuad = new TextureRect
        {
            Texture = _venusNearUv,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = _venusNearMaterial,
            Size = new Vector2(2, 2),
        };
        AddChild(ownViewport);
        ownViewport.AddChild(_venusBakeQuad);
        _venusBakeView = ownViewport;
        _venusBakeBlend = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };
        RenderingServer.Singleton.FramePostDraw += VenusBakeFrameCompleted;
    }

    private void VenusBakeFrameCompleted()
    {
        if (!_venusBakePending || _venusBakeView is null || HoldVenusNearBakeCompletionForTest) return;
        _venusBakePending = false;
        _venusBakeReadySize = _venusBakeView.Size.X;
        _venusBakeReadyPose = _venusBakePendingPose;
        VenusNearBakeCompletions++;
        QueueRedraw();
    }

    private void ReleaseVenusBake()
    {
        if (_venusBakeView is { } view)
        {
            RenderingServer.Singleton.FramePostDraw -= VenusBakeFrameCompleted;
            if (!view.IsQueuedForDeletion()) view.QueueFree();
        }
        _venusBakeView = null;
        _venusBakeQuad = null;
        _venusBakeBlend = null;
        _venusBakePending = _venusBakeInstallScheduled = VenusNearBakeDisplayed = false;
        _venusBakeReadyPose = -1;
        _venusBakeReadySize = _venusBakeSizeCandidate = 0;
    }
}
