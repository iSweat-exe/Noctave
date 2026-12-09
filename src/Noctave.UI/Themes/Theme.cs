namespace Noctave.UI.Themes;

/// <summary>Entry point to the theme tokens (a single dark theme today; the skin editor overrides a few colours).</summary>
public sealed class Theme
{
    public static Theme Current { get; } = new();

    public float CornerRadius { get; set; } = 14;

    /// <summary>"Rond" / "Net" / "Carré" in the skin editor.</summary>
    public static float RadiusFor(string name) => name switch { "Carré" => 2, "Net" => 6, _ => 10 };
}
