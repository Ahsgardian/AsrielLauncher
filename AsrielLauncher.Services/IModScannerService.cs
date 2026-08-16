using System.Collections.Generic;
using AsrielLauncher.Core;

namespace AsrielLauncher.Services;

public interface IModScannerService
{
    List<ModItem> GetInstalledMods(string gameInstallPath);
}