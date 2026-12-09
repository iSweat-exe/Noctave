using Microsoft.Xna.Framework;
using Noctave.Engine.Songs;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>Virtualised list of song rows (86 px, slanted left edge, difficulty tone strip).</summary>
public sealed class SongListView : UIElement
{
    public const float RowHeight = 86, RowGap = 6;

    private List<SongInfo> _items = new();
    private float _scroll, _scrollTarget;
    private int _hover = -1;

    public Func<SongInfo, bool>? IsFavorite { get; set; }
    public SongInfo? Selected { get; set; }
    public Action<SongInfo>? Picked { get; set; }
    public Action<SongInfo>? Activated { get; set; }
    public IReadOnlyList<SongInfo> Items => _items;
    public override bool Interactive => true;

    private DateTime _lastClick;
    private SongInfo? _lastClicked;

    public void SetItems(IEnumerable<SongInfo> items)
    {
        _items = items.ToList();
        _scrollTarget = Math.Clamp(_scrollTarget, 0, MaxScroll);
    }

    private float ContentHeight => _items.Count * (RowHeight + RowGap) + 24;
    private float MaxScroll => MathF.Max(0, ContentHeight - Bounds.H);

    public void ScrollToSelected()
    {
        int i = Selected is null ? -1 : _items.IndexOf(Selected);
        if (i < 0) return;
        float top = i * (RowHeight + RowGap);
        if (top < _scrollTarget) _scrollTarget = top;
        else if (top + RowHeight > _scrollTarget + Bounds.H - 24) _scrollTarget = top + RowHeight - Bounds.H + 24;
        _scrollTarget = Math.Clamp(_scrollTarget, 0, MaxScroll);
    }

    public void Move(int delta)
    {
        if (_items.Count == 0) return;
        int i = Selected is null ? -1 : _items.IndexOf(Selected);
        i = Math.Clamp(i + delta, 0, _items.Count - 1);
        Selected = _items[i];
        Picked?.Invoke(Selected);
        ScrollToSelected();
    }

    public override bool OnWheel(UIContext ctx, float delta)
    {
        _scrollTarget = Math.Clamp(_scrollTarget - delta * 140, 0, MaxScroll);
        return true;
    }

    private int IndexAt(Vector2 p)
    {
        float y = p.Y - Rect.Y + _scroll - 4;
        int i = (int)(y / (RowHeight + RowGap));
        if (i < 0 || i >= _items.Count) return -1;
        return y - i * (RowHeight + RowGap) <= RowHeight ? i : -1;
    }

    public override void Update(UIContext ctx)
    {
        _scrollTarget = Math.Clamp(_scrollTarget, 0, MaxScroll);
        _scroll += (_scrollTarget - _scroll) * (1 - MathF.Exp(-ctx.Dt * 16));
        if (MathF.Abs(_scrollTarget - _scroll) < 0.2f) _scroll = _scrollTarget;
        _hover = ctx.Hot == this ? IndexAt(ctx.Mouse) : -1;
    }

    public override void OnClick(UIContext ctx)
    {
        int i = IndexAt(ctx.Mouse);
        if (i < 0) return;
        var song = _items[i];
        bool dbl = _lastClicked == song && (DateTime.UtcNow - _lastClick).TotalMilliseconds < 380;
        _lastClicked = song; _lastClick = DateTime.UtcNow;
        Selected = song;
        Picked?.Invoke(song);
        if (dbl) Activated?.Invoke(song);
    }

    /// <summary>Rounded on the left only: the row runs off the right edge of the list, so its right corners are clipped away.</summary>
    private static void LeftRounded(Renderer2D r, RectF row, float radius, Color fill, Color border, float borderWidth)
    {
        r.PushClip(row);
        r.RoundRect(new RectF(row.X, row.Y, row.W + 40, row.H), radius, fill, border, borderWidth);
        r.PopClip();
    }

    private static string Decimal(double v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        r.PushClip(Rect);
        int sel = Selected is null ? -1 : _items.IndexOf(Selected);
        int first = Math.Max(0, (int)((_scroll - 4) / (RowHeight + RowGap)));
        int last = Math.Min(_items.Count - 1, (int)((_scroll + Rect.H) / (RowHeight + RowGap)));
        var inner = new Color(27, 36, 45, 247);
        for (int i = first; i <= last; i++)
        {
            var s = _items[i];
            bool isSel = i == sel;
            float y = Rect.Y + 4 + i * (RowHeight + RowGap) - _scroll;
            // The design fans the rows out from the selected one: 50 px in, then 14 px more per row of distance.
            float indent = isSel || sel < 0 ? 0 : 50 + 14 * MathF.Max(0, Math.Abs(i - sel) - 1);
            if (i == _hover && !isSel) indent -= 8;
            var row = new RectF(Rect.X + indent, y, Rect.W - indent, RowHeight);
            var tone = ColorUtil.FromArgb(SongInfo.ToneFor(s.Stars));
            LeftRounded(r, row, 18, tone, isSel ? Color.White : tone, 2);
            LeftRounded(r, new RectF(row.X + 38, row.Y + 2, row.W - 38, RowHeight - 4), 14, isSel ? new Color(74, 90, 105) : inner, Color.Transparent, 0);
            bool fav = IsFavorite?.Invoke(s) ?? false;
            Icons.Draw(r, fav ? Icon.Heart : Icon.Note, row.X + 10, row.CenterY - 10, 20, Colors.PanelDeep);

            float tx = row.X + 56;
            r.Text(s.Title, new RectF(tx, row.Y + 17, row.W - 80, 27), 20, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
            float tw = r.MeasureText(s.Title, 20, FontWeight.Black);
            r.Text(s.By, new RectF(tx + tw + 16, row.Y + 22, MathF.Max(0, row.W - 80 - tw - 16), 20), 15, FontWeight.Bold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);

            var pill = new RectF(tx, row.Y + 50, 56, 20);
            r.RoundRect(pill, 10, tone);
            Icons.Draw(r, Icon.Star, pill.X + 8, pill.CenterY - 6, 12, Colors.PanelDeep);
            r.Text(Decimal(s.Stars), new RectF(pill.X + 24, pill.Y, 30, pill.H), 13, FontWeight.Black, Colors.PanelDeep, HAlign.Left, VAlign.Middle);
            int lit = Math.Clamp((int)Math.Round(s.Stars, MidpointRounding.AwayFromZero), 1, 5);
            for (int d = 0; d < 5; d++)
                r.Circle(tx + 66 + d * 17 + 5.5f, row.Y + 54 + 5.5f, 5.5f, d < lit ? tone : new Color(86, 99, 111));
        }
        r.PopClip();
        if (MaxScroll > 0)
        {
            float trackH = Rect.H - 8;
            float thumbH = MathF.Max(40, trackH * Rect.H / ContentHeight);
            float ty = Rect.Y + 4 + (trackH - thumbH) * (_scroll / MaxScroll);
            r.RoundRect(new RectF(Rect.Right - 6, ty, 4, thumbH), 2, Colors.Alpha(Colors.Tile, 0.7f));
        }
    }
}
