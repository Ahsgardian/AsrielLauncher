using AsrielLauncher.Core;

namespace AsrielLauncher.Services;

public interface ISteamScannerService
{
    Task<List<SteamGame>> ScanGamesAsync();
}
