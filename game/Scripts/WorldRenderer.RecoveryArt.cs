using System.Collections.Generic;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool ShowRecoveryArt { get; set; } = true;

    // Control A/B del banco visual: solo alterna los tres perfiles de recuperación.
    internal bool ShowRecoveryExterior { get; set; } = true;

    private readonly Dictionary<string, Texture2D?> _recoveryFlightProfiles = new();

    // Reusa exclusivamente perfiles originales de ORBITAL que ya son
    // ortográficos. No cambia la huella, la selección, la forma física ni
    // la marca, y deja los colores elegidos por el jugador intactos.
    private bool DrawRecoveryProfile(PartInstance part, Vector2[] corners, Color tint, RecoverySunLight? moduleSun = null, bool flushCentralCabin = false, Color? capPaint = null)
    {
        if (!ShowRecoveryArt || (part.CustomColor is not null && !flushCentralCabin) || ShortSideOf(corners) < 9)
            return false;

        string? profile = part.Definition.Id switch
        {
            "capsule_small" => flushCentralCabin
                ? (UseCatalogScaleForAudit ? "capsule-small-tapa-ras" : "capsule-small-tapa-ras-detalle")
                : "capsule-small",
            "heat_shield_2x1" => "heat-shield-2x1",
            "parachute_2x1" => "parachute-2x1",
            CentralRecoveryModule.Id => UsePriorClusterForAudit ? "cluster-central-anterior" : "cluster-central",
            _ => null
        };
        if (profile is null) return false;
        if (ShowRecoveryExterior && !flushCentralCabin && part.Definition.Id != CentralRecoveryModule.Id) profile += "-v2";
        if (!_recoveryFlightProfiles.TryGetValue(profile, out Texture2D? art))
        {
            art = GD.Load<Texture2D>($"res://Assets/Flight/Recovery/{profile}.svg");
            if (art is not null && (art.GetWidth() != part.Definition.Width * 64
                || art.GetHeight() != part.Definition.Height * 64))
                art = null; // No estirar un activo distinto de la huella declarada.
            _recoveryFlightProfiles[profile] = art;
        }
        if (art is null) return false;

        if (moduleSun is not null && !UseCatalogScaleForAudit && part.Definition.Id == "heat_shield_2x1")
        {
            // Solo una variación térmica mientras la propia pieza está caliente;
            // no se dibujan daños permanentes que el simulador no haya registrado.
            float glow = (float)System.Math.Clamp((part.Temperature - 120d) / 420d, 0d, 1d);
            tint *= Colors.White.Lerp(new Color(1f, .84f, .69f), glow * .32f);
        }
        if (flushCentralCabin && part.CustomColor is not null)
            tint *= PartColorOf(part).Lerp(Colors.White, .30f);

        (Vector2 center, Vector2 size, float angle) = RecoveryFlightFrame(part.Rotation, corners);
        if (moduleSun is RecoverySunLight sun)
        {
            Vector2 across = Vector2.Right.Rotated(angle);
            Vector2 localUp = Vector2.Up.Rotated(angle);
            Vector2[] points =
            [
                center + (-size * .5f).Rotated(angle),
                center + (new Vector2(size.X, -size.Y) * .5f).Rotated(angle),
                center + (size * .5f).Rotated(angle),
                center + (new Vector2(-size.X, size.Y) * .5f).Rotated(angle),
            ];
            Color left = SolarTint(sun, (-across + localUp * .27f).Normalized()) * tint;
            Color right = SolarTint(sun, (across + localUp * .27f).Normalized()) * tint;
            DrawPolygon(points, new Color[] { left, right, right, left },
                new Vector2[] { Vector2.Zero, Vector2.Right, Vector2.One, Vector2.Down }, art);
        }
        else
        {
            DrawSetTransform(center, angle);
            DrawTextureRect(art, new Rect2(-size * .5f, size), false, tint);
            DrawSetTransform(Vector2.Zero);
        }
        if (capPaint is Color paint)
        {
            // Solo un recubrimiento dentro de la ilustración del morro; nunca amplía la silueta.
            // Se deja intacta la argolla central y su marca clara en el perfil original.
            Vector2 Cap(float x, float y) => center + (new Vector2(x, y) / 128f - Vector2.One * .5f) * size;
            var paintTint = (paint * (moduleSun is RecoverySunLight solar ? SolarTint(solar, Vector2.Up) : Colors.White))
                .Lerp(tint, .18f);
            Vector2[] panel = [Cap(49, 8), Cap(54, 4), Cap(58, 4), Cap(57, 8)];
            Vector2[] other = [Cap(71, 4), Cap(75, 4), Cap(80, 8), Cap(72, 8)];
            for (int i = 0; i < panel.Length; i++)
            {
                panel[i] = center + (panel[i] - center).Rotated(angle);
                other[i] = center + (other[i] - center).Rotated(angle);
            }
            DrawColoredPolygon(panel, paintTint);
            DrawColoredPolygon(other, paintTint);
        }
        return true;
    }

    // La proyección de vuelo invierte la orientación lateral respecto al
    // dibujo de la cuadrícula. La vertical del perfil se ancla de los
    // vértices superiores (3, 2) a los inferiores (0, 1): la punta siempre
    // está hacia el morro y la tobera hacia la cola.
    internal static (Vector2 Center, Vector2 Size, float Angle) RecoveryFlightFrame(int rotation, Vector2[] corners)
    {
        Vector2 axis = corners[0] - corners[1];
        Vector2 size = new(axis.Length(), (corners[3] - corners[0]).Length());
        if ((rotation & 1) != 0) size = new(size.Y, size.X);
        return ((corners[0] + corners[2]) * .5f, size, axis.Angle() - Mathf.Pi * .5f * rotation);
    }
}
