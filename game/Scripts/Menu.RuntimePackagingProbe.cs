using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Ors.Game;

public partial class Menu
{
    // Se llama únicamente durante la prueba optativa del menú en la exportación.
    private static void PrintRuntimePackagingProbe()
    {
        if (!OperatingSystem.IsWindows())
            return;

        // Nombre de archivo nativo, no una clave de la interfaz del juego.
        string runtimeModuleName = System.IO.Path.ChangeExtension("coreclr", ".dll");
        using Process process = Process.GetCurrentProcess();
        string[] modules = process.Modules.Cast<ProcessModule>()
            .Where(module => string.Equals(module.ModuleName, runtimeModuleName, StringComparison.OrdinalIgnoreCase))
            .Select(module => module.FileName).ToArray();
        int runtimeVariables = System.Environment.GetEnvironmentVariables().Keys.Cast<string>().Count(key =>
            key.StartsWith("DOTNET_", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("COREHOST_", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("CORECLR_", StringComparison.OrdinalIgnoreCase));
        GD.Print("RUNTIMEPACKAGE " + JsonSerializer.Serialize(new
        {
            coreclr = modules.Length == 1 ? modules[0] : null,
            runtimeVariables,
            path = System.Environment.GetEnvironmentVariable("PATH"),
        }));
    }
}
