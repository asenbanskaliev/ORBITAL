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
    private bool DrawRecoveryProfile(PartInstance part, Vector2[] corners, Color tint, RecoverySunLight? moduleSun = null, bool flushCentralCabin = false)
    {
        if (!ShowRecoveryArt || part.CustomColor is not null || ShortSideOf(corners) < 9)
            return false;

        string? profile = part.Definition.Id switch
        {
            "capsule_small" => flushCentralCabin ? "capsule-small-tapa-ras" : "capsule-small",
            "heat_shield_2x1" => "heat-shield-2x1",
            "parachute_2x1" => "parachute-2x1",
            RecoveryClusterPrototype.Id => UsePriorClusterForAudit ? "cluster-central-anterior" : "cluster-central",
            _ => null
        };
        if (profile is null) return false;
        if (ShowRecoveryExterior && !flushCentralCabin && part.Definition.Id != RecoveryClusterPrototype.Id) profile += "-v2";
        if (!_recoveryFlightProfiles.TryGetValue(profile, out Texture2D? art))
        {
            art = GD.Load<Texture2D>($"res://Assets/Flight/Recovery/{profile}.svg");
            if (art is not null && (art.GetWidth() != part.Definition.Width * 64
                || art.GetHeight() != part.Definition.Height * 64))
                art = null; // No estirar un activo distinto de la huella declarada.
            _recoveryFlightProfiles[profile] = art;
        }
        if (art is null) return false;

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
