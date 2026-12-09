namespace Noctave.Engine.Gameplay;

public enum ModCategory
{
    Reduce,
    Increase,
    Training,
    Convert,
}

public sealed record ModDefinition(string Id, string Code, string Name, string Description, ModCategory Category)
{
    /// <summary>Background / ink colour pair (ARGB) of the active badge, from the design.</summary>
    public (uint bg, uint fg) Colors => Category switch
    {
        ModCategory.Reduce => (0xFF89E219, 0xFF173303),
        ModCategory.Increase => (0xFFFF6B6B, 0xFF3D0808),
        ModCategory.Training => (0xFF1CB0F6, 0xFF06293B),
        _ => (0xFFCE82FF, 0xFF2C0B45),
    };
}

public static class ModCatalog
{
    public static readonly ModDefinition[] All =
    {
        new("slow", "RA", "Ralenti", "Défile à 75 %, puis à 50 %.", ModCategory.Reduce),
        new("wait", "AT", "Attente", "Les notes attendent la bonne touche.", ModCategory.Reduce),
        new("nofail", "SE", "Sans échec", "Impossible de rater le morceau.", ModCategory.Reduce),
        new("names", "NN", "Noms des notes", "Do, Ré, Mi affichés sur les notes.", ModCategory.Reduce),
        new("guide", "TG", "Touches guidées", "La prochaine touche s’allume.", ModCategory.Reduce),
        new("melody", "ML", "Mélodie seule", "Uniquement la mélodie principale.", ModCategory.Reduce),
        new("fast", "AC", "Accéléré", "Défile à 125 %, puis à 150 %.", ModCategory.Increase),
        new("sudden", "MS", "Mort subite", "Une fausse note et c’est terminé.", ModCategory.Increase),
        new("perfect", "PF", "Sans faute", "Seul un score parfait compte.", ModCategory.Increase),
        new("hidden", "FA", "Notes fantômes", "Les notes s’effacent avant le clavier.", ModCategory.Increase),
        new("torch", "LT", "Lampe torche", "Vue réduite autour des notes.", ModCategory.Increase),
        new("memory", "MM", "De mémoire", "Aucune note ne tombe : joue par cœur.", ModCategory.Increase),
        new("strict", "TS", "Tempo strict", "Chaque note doit tomber en rythme.", ModCategory.Increase),
        new("left", "MG", "Main gauche", "L’appli joue la main droite.", ModCategory.Training),
        new("right", "MD", "Main droite", "L’appli joue la main gauche.", ModCategory.Training),
        new("loop", "BC", "Boucle", "Répète un passage choisi.", ModCategory.Training),
        new("demo", "DM", "Démonstration", "Regarde et écoute le morceau.", ModCategory.Training),
        new("click", "MT", "Métronome", "Un clic marque la pulsation.", ModCategory.Training),
        new("mirror", "MR", "Miroir", "Le morceau est inversé sur le clavier.", ModCategory.Convert),
        new("random", "HS", "Hasard", "Les notes changent de touche.", ModCategory.Convert),
        new("domaj", "DO", "Tout en Do", "Transposé sans touches noires.", ModCategory.Convert),
        new("single", "SA", "Sans accords", "Une seule note à la fois.", ModCategory.Convert),
        new("staff", "PO", "Partition", "Les notes s’affichent sur une portée.", ModCategory.Convert),
    };

    public static string CategoryTitle(ModCategory c) => c switch
    {
        ModCategory.Reduce => "Réduire la difficulté",
        ModCategory.Increase => "Augmenter la difficulté",
        ModCategory.Training => "Entraînement",
        _ => "Conversion",
    };

    public static ModDefinition Get(string id) => All.First(m => m.Id == id);

    /// <summary>Modes that cannot be active together.</summary>
    public static readonly string[][] Conflicts =
    {
        new[] { "nofail", "sudden", "perfect" },
        new[] { "hidden", "memory" },
        new[] { "demo", "nofail" },
        new[] { "demo", "sudden" },
        new[] { "demo", "perfect" },
        new[] { "demo", "wait" },
        new[] { "wait", "strict" },
        new[] { "wait", "sudden" },
    };

    public static readonly Dictionary<string, double> ScoreMultipliers = new()
    {
        ["wait"] = .8, ["nofail"] = .5, ["names"] = .9, ["guide"] = .9, ["melody"] = .6, ["hidden"] = 1.06,
        ["torch"] = 1.12, ["memory"] = 1.2, ["strict"] = 1.08, ["demo"] = 0, ["domaj"] = .8, ["single"] = .7,
    };

    /// <summary>Modes that remove the score from the online leaderboard.</summary>
    public static readonly HashSet<string> Unranked = new()
    {
        "slow", "wait", "nofail", "guide", "melody", "left", "right", "loop", "demo", "random", "domaj", "single",
    };
}
