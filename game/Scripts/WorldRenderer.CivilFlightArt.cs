using System.Collections.Generic;
using Godot;
using Ors.Core.Parts;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal bool ShowCivilFlightArt { get; set; } = true;

    // Control A/B del banco visual: solo alterna los tres perfiles de recuperación.
    internal bool ShowRecoveryExterior { get; set; } = true;

    private readonly Dictionary<string, Texture2D?> _civilFlightProfiles = new();

    // Reusa exclusivamente perfiles originales de ORBITAL que ya son
    // ortográficos. No cambia la huella, la selección, la forma física ni
    // la marca, y deja los colores elegidos por el jugador intactos.
    private bool DrawCivilFlightProfile(PartInstance part, Vector2[] corners, Color tint)
    {
        if (!ShowCivilFlightArt || part.CustomColor is not null || ShortSideOf(corners) < 9
            || (part.IsEngine && part.Rotation != 0))
            return false;

        // Un motor girado se deja con representación neutra mientras el
        // simulador aún lo trata axialmente. No dibujar una tobera falsa.
        string? profile = part.Definition.Id switch
        {
            "capsule_small" => "capsule-small",
            "tank_2x4" => "tank-2x4",
            "tank_1x2" => "tank-1x2",
            "decoupler_2x1" => "decoupler-2x1",
            "engine_hawk" => "engine-hawk",
            "engine_kolibri" => "engine-kolibri",
            "heat_shield_2x1" => "heat-shield-2x1",
            "parachute_2x1" => "parachute-2x1",
            _ => null
        };
        if (profile is null) return false;
        bool recoveryExterior = ShowRecoveryExterior &&
            part.Definition.Id is ("capsule_small" or "heat_shield_2x1" or "parachute_2x1");
        if (recoveryExterior) profile += "-v2";
        if (!_civilFlightProfiles.TryGetValue(profile, out Texture2D? art))
        {
            string directory = recoveryExterior || part.Definition.Id is ("heat_shield_2x1" or "parachute_2x1")
                ? "Flight/Recovery" : "Editor/Parts/Assembly/Civil";
            art = GD.Load<Texture2D>($"res://Assets/{directory}/{profile}.svg");
            if (art is not null && (art.GetWidth() != part.Definition.Width * 64
                || art.GetHeight() != part.Definition.Height * 64))
                art = null; // No estirar un activo distinto de la huella declarada.
            _civilFlightProfiles[profile] = art;
        }
        if (art is null) return false;

        (Vector2 center, Vector2 size, float angle) = CivilFlightFrame(part.Rotation, corners);
        DrawSetTransform(center, angle);
        DrawTextureRect(art, new Rect2(-size * .5f, size), false, tint);
        DrawSetTransform(Vector2.Zero);
        return true;
    }

    // La proyección de vuelo invierte la orientación lateral respecto al
    // dibujo de la cuadrícula. La vertical del perfil se ancla de los
    // vértices superiores (3, 2) a los inferiores (0, 1): la punta siempre
    // está hacia el morro y la tobera hacia la cola.
    internal static (Vector2 Center, Vector2 Size, float Angle) CivilFlightFrame(int rotation, Vector2[] corners)
    {
        Vector2 axis = corners[0] - corners[1];
        Vector2 size = new(axis.Length(), (corners[3] - corners[0]).Length());
        if ((rotation & 1) != 0) size = new(size.Y, size.X);
        return ((corners[0] + corners[2]) * .5f, size, axis.Angle() - Mathf.Pi * .5f * rotation);
    }
}
