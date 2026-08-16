using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;
using AsrielLauncher.Core;

namespace AsrielLauncher.Services;

public class SteamScannerService : ISteamScannerService
{
    // AppIDs de herramientas y componentes conocidos que NO son juegos
    private static readonly HashSet<int> IgnoredAppIds = new()
    {
        1007,   // Steamworks SDK Redist
        228980, // Steamworks Common Redistributables
        250820  // SteamVR (quítalo de aquí si sí quieres mostrar SteamVR)
    };

    // Palabras clave en el nombre para descartar ejecutables del sistema
    private static readonly string[] IgnoredKeywords = new[]
    {
        "Steamworks",
        "Redistributable",
        "Redist",
        "Proton",
        "Steam Linux Runtime"
    };

    public async Task<List<SteamGame>> ScanGamesAsync()
    {
        return await Task.Run(() =>
        {
            var rawGames = new List<SteamGame>();
            string? steamPath = GetSteamPathFromRegistry();

            if (string.IsNullOrEmpty(steamPath) || !Directory.Exists(steamPath))
            {
                return rawGames;
            }

            var libraryFolders = GetLibraryFolders(steamPath);

            foreach (var library in libraryFolders)
            {
                string steamAppsDir = Path.Combine(library, "steamapps");
                if (!Directory.Exists(steamAppsDir)) continue;

                foreach (var acfFile in Directory.GetFiles(steamAppsDir, "appmanifest_*.acf"))
                {
                    var game = ParseAcfFile(acfFile, steamAppsDir);
                    if (game != null)
                    {
                        rawGames.Add(game);
                    }
                }
            }

            // Aplicar Filtros: Sin herramientas, sin duplicados por AppId y ordenado por Nombre
            return rawGames
                .Where(g => !IgnoredAppIds.Contains(g.AppId))
                .Where(g => !IgnoredKeywords.Any(k => g.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .DistinctBy(g => g.AppId)
                .OrderBy(g => g.Name)
                .ToList();
        });
    }

    private string? GetSteamPathFromRegistry()
    {
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
        {
            if (key?.GetValue("SteamPath") is string path && Directory.Exists(path))
            {
                return path;
            }
        }

        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
        {
            if (key?.GetValue("InstallPath") is string path && Directory.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private List<string> GetLibraryFolders(string steamPath)
    {
        // Normalizamos la ruta a minúsculas/Path absoluto para evitar duplicar carpetas por formato de texto
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) 
        { 
            Path.GetFullPath(steamPath) 
        };

        string vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");

        if (File.Exists(vdfPath))
        {
            try
            {
                string content = File.ReadAllText(vdfPath);
                var matches = Regex.Matches(content, @"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase);

                foreach (Match match in matches)
                {
                    if (match.Groups.Count > 1)
                    {
                        string folder = match.Groups[1].Value.Replace(@"\\", @"\");
                        if (Directory.Exists(folder))
                        {
                            folders.Add(Path.GetFullPath(folder));
                        }
                    }
                }
            }
            catch
            {
                // Conserva al menos la ruta principal
            }
        }

        return folders.ToList();
    }

    private SteamGame? ParseAcfFile(string acfFilePath, string steamAppsDir)
    {
        try
        {
            string content = File.ReadAllText(acfFilePath);

            string? appIdStr = GetVdfValue(content, "appid");
            string? name = GetVdfValue(content, "name");
            string? installDir = GetVdfValue(content, "installdir");

            if (int.TryParse(appIdStr, out int appId) && !string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(installDir))
            {
                string fullInstallPath = Path.GetFullPath(Path.Combine(steamAppsDir, "common", installDir));

                return new SteamGame
                {
                    AppId = appId,
                    Name = name,
                    InstallPath = fullInstallPath,
                    ExecutablePath = fullInstallPath
                };
            }
        }
        catch
        {
            // Ignorar archivos no válidos
        }

        return null;
    }

    private string? GetVdfValue(string content, string key)
    {
        var match = Regex.Match(content, $@"""{key}""\s+""([^""]+)""", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }
}