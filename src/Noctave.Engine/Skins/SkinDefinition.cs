using Noctave.Engine.Core;

namespace Noctave.Engine.Skins;

public enum SkinScreen
{
    Game,
    Home,
}

/// <summary>One positioned element of a screen (1920×1080 design space).</summary>
public sealed class SkinElement
{
    public string Id { get; set; } = "";
    /// <summary>Keyboard, Hitline, Progress, Energy, Info, Board, Score, Acc, Pause, Mods, Timing, Judge, Combo, Counts,
    /// Deco, Topbar, Midi, Profile, Clock, Shape, Tile, Pill, Text, Image.</summary>
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public float W { get; set; }
    public float H { get; set; }
    /// <summary>Scale in percent.</summary>
    public float S { get; set; } = 100;
    /// <summary>Rotation in degrees.</summary>
    public float R { get; set; }
    /// <summary>Opacity in percent.</summary>
    public float O { get; set; } = 100;
    public bool Hidden { get; set; }
    public bool Locked { get; set; }
    public string? Color { get; set; }
    public string? Ink { get; set; }
    public string? Text { get; set; }

    public SkinElement Clone() => (SkinElement)MemberwiseClone();
}

public sealed class SkinTheme
{
    public string Right { get; set; } = "#89e219";
    public string Left { get; set; } = "#1cb0f6";
    public string Line { get; set; } = "#ffc800";
    public string Bg { get; set; } = "#1b242d";
    public string Radius { get; set; } = "Rond";
    public string Sparks { get; set; } = "Légères";

    public SkinTheme Clone() => (SkinTheme)MemberwiseClone();
}

public sealed class SkinDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public SkinTheme Theme { get; set; } = new();
    public List<SkinElement> Game { get; set; } = new();
    public List<SkinElement> Home { get; set; } = new();

    public List<SkinElement> Elements(SkinScreen screen) => screen == SkinScreen.Game ? Game : Home;

    public SkinElement? Find(SkinScreen screen, string id) => Elements(screen).FirstOrDefault(e => e.Id == id);

    public bool IsVisible(SkinScreen screen, string id)
    {
        var e = Find(screen, id);
        return e is { Hidden: false };
    }

    public SkinDefinition Clone() => new()
    {
        Id = Id,
        Name = Name,
        Theme = Theme.Clone(),
        Game = Game.Select(e => e.Clone()).ToList(),
        Home = Home.Select(e => e.Clone()).ToList(),
    };
}

public sealed class SkinFile
{
    public List<SkinDefinition> Skins { get; set; } = new();
    public string Current { get; set; } = "default";

    public static SkinFile Load()
    {
        var file = JsonStore.Load<SkinFile>(AppPaths.Skins);
        if (file is null || file.Skins.Count == 0) return SkinFactory.CreateDefaultFile();
        // The default skin is always rebuilt: it is read-only.
        file.Skins.RemoveAll(s => s.Id == "default");
        file.Skins.Insert(0, SkinFactory.CreateDefault());
        if (file.Skins.All(s => s.Id != file.Current)) file.Current = "default";
        return file;
    }

    public void Save() => JsonStore.Save(AppPaths.Skins, this);

    public SkinDefinition CurrentSkin => Skins.FirstOrDefault(s => s.Id == Current) ?? Skins[0];
}

/// <summary>Colour parsing for skin colours ("#rrggbb" or "#aarrggbb").</summary>
public static class SkinColor
{
    public static uint Parse(string? hex, uint fallback = 0xFFFFFFFF)
    {
        if (string.IsNullOrEmpty(hex)) return fallback;
        string h = hex.TrimStart('#');
        if (h.Length == 6 && uint.TryParse(h, System.Globalization.NumberStyles.HexNumber, null, out uint rgb)) return 0xFF000000 | rgb;
        if (h.Length == 8 && uint.TryParse(h, System.Globalization.NumberStyles.HexNumber, null, out uint argb)) return argb;
        return fallback;
    }

    public static string ToHex(uint argb) => $"#{argb & 0xFFFFFF:x6}";
}
