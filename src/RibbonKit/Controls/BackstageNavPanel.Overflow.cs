using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace RibbonKit.Controls;

public partial class BackstageNavPanel
{
    private readonly record struct RailEntry(BackstageTabItem Item, double Height, bool Square);

    private RailEntry[] _railEntries = [];
    private double _moreHeight;

    private Size MeasureNavigation(Backstage owner, Size available)
    {
        var more = owner.NavigationMoreButton!;

        var items = InternalChildren.OfType<BackstageTabItem>().Where(item => item.Visibility != Visibility.Collapsed).ToArray();
        bool WantsTile(BackstageTabItem item) => item.NavigationLayout switch
        {
            BackstageNavigationEntryLayout.Row => false,
            BackstageNavigationEntryLayout.IconAboveText => true,
            _ => owner.NavigationItemLayout == BackstageNavigationItemLayout.IconAboveText && item.Icon is not null,
        };

        int tileCount = items.Count(WantsTile);
        int minimumTiles = Math.Min(owner.MinimumVisibleSquareItems, tileCount);
        bool useTiles = tileCount > 0 && available.Width >= 64 && available.Height >= minimumTiles * available.Width;
        var tileMetrics = BackstageSquareTileMetrics.FromWidth(available.Width);
        double naturalWidth = 0;
        _railEntries = MeasureEntries(useTiles);

        double height = GetRailHeight();
        if (useTiles && height > available.Height)
        {
            var kept = FitOverflowEntries(available.Height, out _);
            if (kept.Count(entry => entry.Square) < minimumTiles)
            {
                _railEntries = MeasureEntries(false);
                height = GetRailHeight();
            }
        }

        owner.UpdateNaturalNavigationWidth(this, naturalWidth);
        return new Size(available.Width, Math.Min(height, available.Height));

        RailEntry[] MeasureEntries(bool square)
        {
            BackstageNavigationChrome.SetIsCenteredRow(more, square);
            more.Measure(new Size(available.Width, double.PositiveInfinity));
            _moreHeight = more.DesiredSize.Height;
            naturalWidth = more.DesiredSize.Width;

            return items.Select(item =>
            {
                bool tile = square && WantsTile(item);
                bool centeredRow = square && !tile;
                if (tile) BackstageNavigationChrome.SetSquareTileMetrics(item, tileMetrics);
                if (BackstageNavigationChrome.GetIsSquare(item) != tile) BackstageNavigationChrome.SetIsSquare(item, tile);
                if (BackstageNavigationChrome.GetIsCenteredRow(item) != centeredRow)
                    BackstageNavigationChrome.SetIsCenteredRow(item, centeredRow);
                if (double.IsNaN(owner.NavigationWidth))
                {
                    item.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    naturalWidth = Math.Max(naturalWidth, item.DesiredSize.Width);
                }
                item.Measure(new Size(available.Width, tile ? available.Width : double.PositiveInfinity));
                return new RailEntry(item, tile ? available.Width : item.DesiredSize.Height, tile);
            }).ToArray();
        }
    }

    private Size ArrangeNavigation(Backstage owner, Size finalSize)
    {
        double height = finalSize.Height;
        bool overflow = GetRailHeight() > height + 0.01;
        double bottom = overflow ? Math.Max(0, height - _moreHeight) : height;
        RailEntry? promoted = null;
        List<RailEntry> kept = overflow ? FitOverflowEntries(height, out promoted) : [.. _railEntries];
        var visible = kept.Select(entry => entry.Item).ToHashSet();
        var hidden = OrderEntries().Where(entry => !visible.Contains(entry.Item)).Select(entry => entry.Item).ToArray();
        owner.SetNavigationOverflow(hidden);
        bool moveFocus = hidden.Any(item => item.IsKeyboardFocusWithin);

        if (promoted is { } selected)
        {
            bottom -= selected.Height;
            Place(selected, bottom);
        }
        var trailing = kept.Where(entry => entry.Item.Placement == BackstageItemPlacement.Bottom && entry != promoted).ToArray();
        for (int i = trailing.Length - 1; i >= 0; i--)
        {
            var entry = trailing[i];
            bottom -= entry.Height;
            Place(entry, bottom);
        }

        double top = 0;
        foreach (var entry in kept.Where(entry => entry.Item.Placement == BackstageItemPlacement.Top && entry != promoted))
        {
            Place(entry, top);
            top += entry.Height;
        }

        double divider = top > 0 && bottom - top > 1 && (overflow || trailing.Length > 0)
            ? Math.Max(top, bottom - FooterDividerGap + 1) : -1;
        if (_dividerY != divider)
        {
            _dividerY = divider;
            InvalidateVisual();
        }
        foreach (var entry in _railEntries.Where(entry => !visible.Contains(entry.Item)))
        {
            if (!entry.Item.IsNavigationOverflowed) BackstageNavigationChrome.SetIsOverflowed(entry.Item, true);
            entry.Item.Arrange(new Rect(0, height, finalSize.Width, entry.Height));
        }
        if (moveFocus)
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (owner.NavigationMoreButton is { IsVisible: true } more
                    && hidden.Any(item => item.IsKeyboardFocusWithin)) Keyboard.Focus(more);
            }));

        return finalSize;

        void Place(RailEntry entry, double y)
        {
            if (entry.Item.IsNavigationOverflowed) BackstageNavigationChrome.SetIsOverflowed(entry.Item, false);
            entry.Item.Arrange(new Rect(0, Math.Max(0, y), finalSize.Width, entry.Height));
        }
    }

    private List<RailEntry> FitOverflowEntries(double height, out RailEntry? promoted)
    {
        double room = Math.Max(0, height - _moreHeight);
        var kept = FitEntries(Math.Max(0, room - FooterDividerGap), out promoted);
        // If the rail is very short, use the divider space to keep a navigation row
        // or the selected page above More.
        if (kept.Count == 0 || (!kept.Any(entry => entry.Item.IsSelected)
            && _railEntries.Any(entry => entry.Item.IsSelected && entry.Height <= room)))
        {
            return FitEntries(room, out promoted);
        }
        return kept;
    }

    private double GetRailHeight()
    {
        double height = _railEntries.Sum(entry => entry.Height);
        if (_railEntries.Any(entry => entry.Item.Placement == BackstageItemPlacement.Top)
            && _railEntries.Any(entry => entry.Item.Placement == BackstageItemPlacement.Bottom)) height += FooterDividerGap;
        return height;
    }

    private IEnumerable<RailEntry> OrderEntries() => _railEntries.OrderBy(entry => entry.Item.Placement);

    private List<RailEntry> FitEntries(double room, out RailEntry? promoted)
    {
        var kept = new List<RailEntry>();
        double used = 0;
        foreach (var entry in OrderEntries())
        {
            if (used + entry.Height > room + 0.01) break;
            kept.Add(entry);
            used += entry.Height;
        }

        promoted = null;
        foreach (var entry in _railEntries)
        {
            if (!entry.Item.IsSelected || kept.Contains(entry) || entry.Height > room) continue;
            while (kept.Count > 0 && used + entry.Height > room)
            {
                used -= kept[^1].Height;
                kept.RemoveAt(kept.Count - 1);
            }
            kept.Add(entry);
            promoted = entry;
            break;
        }

        return kept;
    }
}
