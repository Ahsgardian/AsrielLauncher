namespace AsrielLauncher.Core;

public class ModItem
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public bool IsDirectory { get; set; }
    public string ModType { get; set; } = "Carpeta / Archivo";
    public string FolderLocation { get; set; } = string.Empty;
}