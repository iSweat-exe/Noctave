namespace Noctave.Engine.Gameplay;

public enum HandMode
{
    Both,
    LeftOnly,
    RightOnly,
}

/// <summary>Per-song options: speed, hands, loop, wait and active modes. Mirrors the "Choix des modes" screen.</summary>
public sealed class GameOptions
{
    public int SpeedPercent { get; set; } = 100;
    public HandMode Hands { get; set; } = HandMode.Both;
    public bool Loop { get; set; }
    public int LoopStartBar { get; set; } = 1;
    public int LoopEndBar { get; set; } = 4;
    public bool ShowNames { get; set; } = true;
    public bool Wait { get; set; } = true;
    public bool Metronome { get; set; }
    public HashSet<string> Mods { get; } = new();

    public GameOptions Clone()
    {
        var c = (GameOptions)MemberwiseClone();
        c.Mods.Clear();
        foreach (var m in Mods) c.Mods.Add(m);
        return c;
    }

    public bool IsOn(string id) => id switch
    {
        "slow" => SpeedPercent < 100,
        "fast" => SpeedPercent > 100,
        "left" => Hands == HandMode.LeftOnly,
        "right" => Hands == HandMode.RightOnly,
        "loop" => Loop,
        "names" => ShowNames,
        "wait" => Wait,
        "click" => Metronome,
        _ => Mods.Contains(id),
    };

    private void Assign(string id, bool on)
    {
        switch (id)
        {
            case "slow" or "fast": if (!on) SpeedPercent = 100; break;
            case "left": Hands = on ? HandMode.LeftOnly : HandMode.Both; break;
            case "right": Hands = on ? HandMode.RightOnly : HandMode.Both; break;
            case "loop": Loop = on; break;
            case "names": ShowNames = on; break;
            case "wait": Wait = on; break;
            case "click": Metronome = on; break;
            default:
                if (on) Mods.Add(id); else Mods.Remove(id);
                break;
        }
    }

    /// <summary>Toggle a mod, cycling speeds for slow/fast and switching off conflicting ones.</summary>
    public void Flip(string id)
    {
        int n = SpeedPercent;
        if (id == "slow") SpeedPercent = n == 75 ? 50 : n < 75 ? 100 : 75;
        else if (id == "fast") SpeedPercent = n == 125 ? 150 : n > 125 ? 100 : 125;
        else
        {
            bool on = !IsOn(id);
            Assign(id, on);
            if (!on) return;
            foreach (var group in ModCatalog.Conflicts)
                if (Array.IndexOf(group, id) >= 0)
                    foreach (var other in group)
                        if (other != id) Assign(other, false);
        }
    }

    public double ScoreMultiplier()
    {
        double m = SpeedPercent switch { 100 => 1.0, 75 => 0.6, 50 => 0.3, 125 => 1.12, 150 => 1.25, _ => 1.0 };
        if (Hands != HandMode.Both) m *= 0.5;
        foreach (var mod in ActiveIds())
            if (ModCatalog.ScoreMultipliers.TryGetValue(mod, out double k)) m *= k;
        return m;
    }

    public bool IsRanked => !ActiveIds().Any(ModCatalog.Unranked.Contains) && SpeedPercent >= 100;

    public IEnumerable<string> ActiveIds() => ModCatalog.All.Where(m => IsOn(m.Id)).Select(m => m.Id);

    public string Summary()
    {
        var codes = ModCatalog.All.Where(m => IsOn(m.Id)).Select(m => m.Code).ToList();
        return codes.Count == 0 ? "Aucun mode" : string.Join(' ', codes);
    }
}
