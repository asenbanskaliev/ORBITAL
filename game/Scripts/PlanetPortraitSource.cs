using Godot;

namespace Ors.Game;

// Un productor compartido, dos propietarios de caché: el retrato voluntario
// conserva su propio contador y no se abre al dar volumen al mapa.
internal static class PlanetPortraitSource
{
    internal const int TextureSize = 160;
    internal const float CameraExtent = 2.37f;

    internal static SubViewport Build(Node owner, bool lunar, Shader shader)
    {
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, Size = new Vector2I(TextureSize, TextureSize),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = Viewport.Msaa.Msaa2X,
        };
        owner.AddChild(world);
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("lunar", lunar);
        world.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 48, Rings = 32 },
            MaterialOverride = material,
        });
        world.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, Size = CameraExtent,
            Position = new Vector3(0, 0, 4), Current = true,
        });
        return world;
    }
}
