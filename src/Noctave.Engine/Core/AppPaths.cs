namespace Noctave.Engine.Core;

/// <summary>Per-user storage locations (%APPDATA%\Noctave on Windows).</summary>
public static class AppPaths
{
    private static string? _root;

    public static string Root
    {
        get
        {
            if (_root is null)
            {
                _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Noctave");
                Directory.CreateDirectory(_root);
            }
            return _root;
        }
        set => _root = value;
    }

    public static string Settings => Path.Combine(Root, "settings.json");
    public static string Piano => Path.Combine(Root, "piano.json");
    public static string Skins => Path.Combine(Root, "skins.json");
    public static string Songs
    {
        get
        {
            string dir = Path.Combine(Root, "songs");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
    public static string Logs
    {
        get
        {
            string dir = Path.Combine(Root, "logs");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
}
