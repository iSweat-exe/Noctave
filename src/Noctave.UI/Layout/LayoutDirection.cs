namespace Noctave.UI.Layout;

public enum LayoutDirection
{
    /// <summary>Children keep their own X/Y/W/H (absolute positioning, like the design's artboards).</summary>
    None,
    Row,
    Column,
}

public enum CrossAlign
{
    Start,
    Center,
    End,
    Stretch,
}

public enum MainAlign
{
    Start,
    Center,
    End,
    SpaceBetween,
}
