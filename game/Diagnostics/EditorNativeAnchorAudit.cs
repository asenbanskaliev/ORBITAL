using System;
using System.IO;
using System.Linq;
using Godot;
using Ors.Core.Text;

namespace Ors.Game;

// Escena diagnóstica separada: ejecuta el editor real y no cambia su dibujo.
public partial class EditorNativeAnchorAudit : Editor
{
    public override async void _Ready()
    {
        try
        {
            string output = OS.GetEnvironment("ORS_MATRIZ_VISUAL_EVIDENCIAS");
            string profile = OS.GetEnvironment("ORS_MATRIZ_VISUAL_PERFIL");
            bool english = OS.GetEnvironment("ORS_MATRIZ_VISUAL_INGLES") == "1";
            if (!Directory.Exists(output) || !Directory.Exists(profile)
                || Directory.EnumerateFileSystemEntries(profile).Any())
                throw new InvalidOperationException("La auditoría requiere un perfil vacío y una carpeta de evidencias.");
            GameFlow.UseUserDataDir(profile);
            GameFlow.Settings.UiLanguage = english ? Language.English : Language.Spanish;
            GetWindow().ContentScaleSize = new Vector2I(1280, 720);
            GetWindow().Size = english ? new Vector2I(1920, 1080) : new Vector2I(1280, 720);
            base._Ready();
            await RunNativeAnchorAudit(output, english);
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}

