namespace Noctave.Engine.Skins;

/// <summary>Built-in skins, using the exact positions of the design's "Éditeur de skins" screen.</summary>
public static class SkinFactory
{
    private static SkinElement E(string id, string type, string name, float x, float y, float w, float h,
        string? color = null, string? ink = null, string? text = null, float o = 100) =>
        new() { Id = id, Type = type, Name = name, X = x, Y = y, W = w, H = h, O = o, Color = color, Ink = ink, Text = text };

    public static List<SkinElement> DefaultGame() => new()
    {
        E("keyboard", "Keyboard", "Clavier", 0, 874, 1920, 206),
        E("hitline", "Hitline", "Ligne de frappe", 0, 868, 1920, 6),
        E("progress", "Progress", "Avancement", 0, 0, 1920, 10),
        E("energy", "Energy", "Barre d’énergie", 24, 30, 520, 34),
        E("info", "Info", "Infos du morceau", 24, 76, 360, 101),
        E("board", "Board", "Classement", 24, 230, 292, 318),
        E("score", "Score", "Score", 1456, 28, 440, 76),
        E("acc", "Acc", "Précision", 1590, 114, 236, 52),
        E("pause", "Pause", "Bouton pause", 1840, 112, 56, 56),
        E("mods", "Mods", "Modes actifs", 1760, 180, 136, 40),
        E("timing", "Timing", "Barre de rythme", 780, 34, 360, 34),
        E("judge", "Judge", "Jugement", 760, 80, 400, 72),
        E("combo", "Combo", "Combo", 28, 722, 340, 136),
        E("counts", "Counts", "Compteurs", 1696, 694, 200, 154),
    };

    public static List<SkinElement> DefaultHome() => new()
    {
        E("deco", "Deco", "Notes décoratives", 0, 64, 1920, 420),
        E("keys", "Keyboard", "Clavier décoratif", 0, 930, 1920, 150, o: 35),
        E("line", "Hitline", "Ligne jaune", 0, 924, 1920, 6, o: 35),
        E("topbar", "Topbar", "Barre du haut", 0, 0, 1920, 64),
        E("midi", "Midi", "Piano MIDI", 1621, 10, 44, 44),
        E("profile", "Profile", "Profil", 1689, 12, 130, 40),
        E("clock", "Clock", "Horloge", 1792, 12, 104, 40),
        E("band", "Shape", "Bandeau central", 0, 490, 1920, 200, color: "#141b22"),
        E("tSet", "Tile", "Tuile Réglages", 425, 490, 190, 200, "#56636f", "#ffffff", "Réglages"),
        E("tTrain", "Tile", "Tuile Entraînement", 615, 490, 340, 200, "#58cc02", "#173303", "Entraînement"),
        E("tRank", "Tile", "Tuile Ranked", 955, 490, 340, 200, "#ffc800", "#3d2f00", "Ranked"),
        E("tQuit", "Tile", "Tuile Quitter", 1295, 490, 200, 200, "#ff4b4b", "#2b0505", "Quitter"),
        E("skinBtn", "Pill", "Bouton Skins", 800, 730, 320, 60, "#ce82ff", "#2a0a45", "Personnaliser mon skin"),
    };

    public static SkinDefinition CreateDefault() => new()
    {
        Id = "default",
        Name = "Noctave (défaut)",
        Game = DefaultGame(),
        Home = DefaultHome(),
    };

    public static SkinDefinition CreateMinimal()
    {
        var s = CreateDefault();
        s.Id = "minimal";
        s.Name = "Minimal";
        s.Theme.Bg = "#0d1217";
        s.Theme.Sparks = "Aucune";
        s.Game.RemoveAll(e => e.Id is "board" or "counts" or "info" or "mods" or "timing");
        return s;
    }

    public static SkinFile CreateDefaultFile()
    {
        var mine = CreateDefault();
        mine.Id = "s1";
        mine.Name = "Mon skin";
        return new SkinFile { Skins = { CreateDefault(), mine, CreateMinimal() }, Current = "default" };
    }
}
