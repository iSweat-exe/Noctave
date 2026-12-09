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

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        r.PushClip(Rect);
        int first = Math.Max(0, (int)((_scroll - 4) / (RowHeight + RowGap)));
        int last = Math.Min(_items.Count - 1, (int)((_scroll + Rect.H) / (RowHeight + RowGap)));
        for (int i = first; i <= last; i++)
        {
            var s = _items[i];
            bool sel = s == Selected;
            float y = Rect.Y + 4 + i * (RowHeight + RowGap) - _scroll;
            float indent = sel ? 0 : 28;
            if (i == _hover && !sel) indent = 12;
            var row = new RectF(Rect.X + indent, y, Rect.W - indent, RowHeight);
            var tone = ColorUtil.FromArgb(SongInfo.ToneFor(s.Stars));
            var border = sel ? tone : Colors.Border;
            r.RoundRect(row, 18, sel ? Colors.PanelRaised : Colors.Panel, border, 2);
            // tone strip with icon
            r.PushClip(new RectF(row.X, row.Y, 40, row.H));
            r.RoundRect(row, 18, tone);
            r.PopClip();
            bool fav = IsFavorite?.Invoke(s) ?? false;
            Icons.Draw(r, fav ? Icon.Heart : Icon.Note, row.X + 8, row.CenterY - 10, 20, Colors.PanelDeep);
            float tx = row.X + 60;
            r.Text(s.Title, new RectF(tx, row.Y + 12, row.W - 80 - 150, 30), 20, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
            r.Text(s.By, new RectF(tx, row.Y + 12, row.W - 70, 30), 15, FontWeight.Bold, Colors.InkMuted, HAlign.Right, VAlign.Middle, true);
            var pill = new RectF(tx, row.Y + 50, 74, 22);
            r.RoundRect(pill, 11, tone);
            Icons.Draw(r, Icon.Star, pill.X + 8, pill.CenterY - 6.5f, 13, Colors.PanelDeep);
            r.Text(s.Stars.ToString("0.0"), new RectF(pill.X + 24, pill.Y, 46, pill.H), 13, FontWeight.Black, Colors.PanelDeep, HAlign.Left, VAlign.Middle);
            for (int d = 0; d < 4; d++)
            {
                bool filled = s.Stars > d + 0.5 || (d == 0);
                r.Circle(tx + 96 + d * 17 + 5.5f, row.Y + 61, 5.5f, s.Stars >= d + 1 ? tone : Colors.Track);
            }
            r.Text(s.Level + " · " + s.FormatDuration(), new RectF(tx + 176, row.Y + 50, row.W - 260, 22), 14, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
        }
        r.PopClip();
        if (MaxScroll > 0)
        {
            float trackH = Rect.H - 8;
            float thumbH = MathF.Max(40, trackH * Rect.H / ContentHeight);
            float ty = Rect.Y + 4 + (trackH - thumbH) * (_scroll / MaxScroll);
            r.RoundRect(new RectF(Rect.Right - 7, ty, 5, thumbH), 3, Colors.Tile);
        }
    }
}
