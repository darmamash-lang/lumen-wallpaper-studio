namespace WallpaperStudio;

public sealed class WallpaperImage(string path)
{
    public string Path { get; } = path;
    public string Name { get; } = System.IO.Path.GetFileNameWithoutExtension(path);
}
