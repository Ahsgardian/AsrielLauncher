using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AsrielLauncher.Core;

namespace AsrielLauncher.Services;

public class ModScannerService : IModScannerService
{
    private static readonly string[] PossibleModFolderNames = new[]
    {
        "mods", "Mods", "MODS", "~mods", "Plugins", "plugins", "scripts", "Scripts", "BepInEx", "UE4SS"
    };

    private static readonly string[] ValidModExtensions = new[]
    {
        ".pak", ".dll", ".zip", ".rar", ".7z", ".mod", ".asi", ".lua", ".ini"
    };

    public List<ModItem> GetInstalledMods(string gameInstallPath)
    {
        var mods = new List<ModItem>();

        if (string.IsNullOrEmpty(gameInstallPath) || !Directory.Exists(gameInstallPath))
            return mods;

        try
        {
            var rootDir = new DirectoryInfo(gameInstallPath);

            // Buscar carpetas de mods en la raíz del juego o subdirectorios de 1° y 2° nivel
            var candidateDirs = new List<DirectoryInfo>();

            try
            {
                var topLevelDirs = rootDir.GetDirectories();
                foreach (var dir in topLevelDirs)
                {
                    if (PossibleModFolderNames.Any(p => dir.Name.Equals(p, StringComparison.OrdinalIgnoreCase)) ||
                        dir.Name.ToLower().Contains("mod"))
                    {
                        candidateDirs.Add(dir);
                    }

                    // Buscar también un nivel más abajo (ej: Binaries/Win64/Mods o Content/Paks/~mods)
                    try
                    {
                        foreach (var subDir in dir.GetDirectories())
                        {
                            if (PossibleModFolderNames.Any(p => subDir.Name.Equals(p, StringComparison.OrdinalIgnoreCase)) ||
                                subDir.Name.ToLower().Contains("mod"))
                            {
                                candidateDirs.Add(subDir);
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }

            foreach (var modDir in candidateDirs.DistinctBy(d => d.FullName.ToLower()))
            {
                // A) Subcarpetas dentro de la carpeta mod (mods en carpetas independientes)
                try
                {
                    foreach (var subDir in modDir.GetDirectories())
                    {
                        mods.Add(new ModItem
                        {
                            Name = subDir.Name,
                            Path = subDir.FullName,
                            IsDirectory = true,
                            ModType = "Carpeta de Mod",
                            FolderLocation = modDir.Name
                        });
                    }
                }
                catch { }

                // B) Archivos de mod sueltos dentro de la carpeta de mods (.pak, .dll, etc.)
                try
                {
                    foreach (var file in modDir.GetFiles())
                    {
                        if (ValidModExtensions.Contains(file.Extension.ToLower()))
                        {
                            mods.Add(new ModItem
                            {
                                Name = file.Name,
                                Path = file.FullName,
                                IsDirectory = false,
                                ModType = $"Archivo ({file.Extension.ToUpper().TrimStart('.')})",
                                FolderLocation = modDir.Name
                            });
                        }
                    }
                }
                catch { }
            }

            return mods.DistinctBy(m => m.Path.ToLower()).OrderBy(m => m.Name).ToList();
        }
        catch
        {
            return mods;
        }
    }
}