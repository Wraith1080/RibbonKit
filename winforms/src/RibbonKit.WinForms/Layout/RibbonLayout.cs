namespace RibbonKit.WinForms.Layout;

internal enum TargetKind
{
    Tab, Group, Item, TabBack, TabNext, BodyBack, BodyNext, Minimize, QuickAccess, QuickAccessOverflow, OverflowUp, OverflowDown, FileMenu, ModalClose, MessageAction, MessageClose, MdiCaption
}
internal sealed record RibbonTarget(TargetKind Kind, RibbonElement? Element, Rectangle Bounds, Rectangle Clip, RibbonItemSize Size = RibbonItemSize.Large, bool ReserveIcon = false, bool DropDownPart = false, int LabelWidth = 0, string? AutomaticKeyTip = null, bool GalleryDropDown = false, bool Circular = false)
{
    internal Rectangle VisibleBounds => Rectangle.Intersect(Bounds, Clip);
    internal static Rectangle HoverBounds(IReadOnlyList<RibbonTarget> targets, RibbonElement? previous, RibbonElement? current)
    {
        // Both halves of a split command share hover chrome. Include every
        // visible part of the old and new commands in one paint request.
        var bounds = Rectangle.Empty;
        foreach (var target in targets)
        {
            if (target.Element is null || !ReferenceEquals(target.Element, previous) && !ReferenceEquals(target.Element, current)) continue;
            // Connected tabs and collapsed group frames can extend beyond
            // the hit area. Keep those paints within the header or body band.
            var visible = target.Kind switch
            {
                TargetKind.Item or TargetKind.QuickAccess => target.VisibleBounds,
                TargetKind.Tab or TargetKind.Group => target.Clip,
                _ => Rectangle.Empty
            };
            if (visible.IsEmpty) return Rectangle.Empty;
            if (visible.Width > 0 && visible.Height > 0)
                bounds = bounds.IsEmpty ? visible : Rectangle.Union(bounds, visible);
        }
        return bounds;
    }
    internal bool Contains(Point point) => VisibleBounds.Contains(point) && (!Circular || RibbonApplicationButtonMetrics.Contains(Bounds, point));
    internal bool Enabled => Kind == TargetKind.QuickAccess ? Element is not null && RibbonQuickAccess.Available(Element) : Element is not RibbonMenuSeparatorItem && (Element?.EffectiveEnabled ?? true);
    internal string Identity => (Element?.Id ?? Kind.ToString()) + (DropDownPart ? ":dropdown" : "");
    internal string TipText => DropDownPart
        ? string.Format(System.Globalization.CultureInfo.CurrentUICulture, RibbonLocalization.GetString("SplitOptionsFormat"), Caption)
        : Caption;
    private string Caption => (Kind == TargetKind.QuickAccess && Element is not null ? RibbonQuickAccess.Caption(Element) : Element?.DisplayText ?? "");
    internal string PreferredKeyTip => Element is RibbonQuickAccessDropDownReference { Source: RibbonSplitButtonItem } reference && DropDownPart
        ? reference.DropDownKeyTip.Length > 0 ? reference.DropDownKeyTip : reference.KeyTip.Length > 0 ? "" : AutomaticKeyTip ?? ""
        : DropDownPart && Element is RibbonSplitButtonItem split ? split.DropDownKeyTip
        : Element?.KeyTip is { Length: > 0 } authored ? authored : AutomaticKeyTip ?? "";
}
internal sealed record GroupSlot(RibbonGroup Group, Rectangle Bounds, bool Collapsed, Rectangle Frame);
internal sealed class RibbonLayoutSnapshot
{
    internal RibbonLayoutSnapshot Mirror(int width)
    {
        var axis = new Rectangle(0, 0, width, 0);
        Rectangle Flip(Rectangle rect) => RibbonDirection.Mirror(rect, axis);
        BodyBounds = Flip(BodyBounds);
        BodyFrameBounds = Flip(BodyFrameBounds);
        BodyViewport = Flip(BodyViewport);
        TabViewport = Flip(TabViewport);
        QuickAccessBounds = Flip(QuickAccessBounds);
        MessageBounds = Flip(MessageBounds);
        MdiIconBounds = Flip(MdiIconBounds);
        for (int i = 0; i < Targets.Count; i++) Targets[i] = RibbonDirection.Mirror(Targets[i], axis);
        for (int i = 0; i < Groups.Count; i++)
        {
            var group = Groups[i];
            Groups[i] = group with { Bounds = Flip(group.Bounds), Frame = Flip(group.Frame) };
        }
        for (int i = 0; i < SimplifiedDividers.Count; i++) SimplifiedDividers[i] = Flip(SimplifiedDividers[i]);
        for (int i = 0; i < Messages.Count; i++)
        {
            var row = Messages[i];
            Messages[i] = row with { Bounds = Flip(row.Bounds), Title = Flip(row.Title), Text = Flip(row.Text),
                Icon = Flip(row.Icon), Action = Flip(row.Action), Close = Flip(row.Close) };
        }
        return this;
    }

    internal Rectangle BodyBounds { get; set; }
    internal Rectangle BodyFrameBounds { get; set; }
    internal Rectangle QuickAccessBounds { get; set; }
    internal Rectangle MdiIconBounds { get; set; }
    internal Rectangle MessageBounds { get; set; }
    internal List<MeasuredMessage> Messages { get; } = [];
    internal List<RibbonElement> QuickAccessOverflowItems { get; } = [];
    internal List<RibbonTarget> Targets { get; } = [];
    internal List<GroupSlot> Groups { get; } = [];
    internal List<Rectangle> SimplifiedDividers { get; } = [];
    internal Rectangle BodyViewport
    {
        get; set;
    }
    internal int BodyExtent
    {
        get; set;
    }
    internal int TabExtent
    {
        get; set;
    }
    internal Rectangle TabViewport
    {
        get; set;
    }
}
internal sealed record MeasuredItem(RibbonItem Item, Rectangle Bounds, RibbonItemSize Size, bool ReserveIcon = false, int LabelWidth = 0, bool GalleryDropDown = false);
internal sealed record MeasuredGroup(int Width, List<MeasuredItem> Items);

internal sealed partial class RibbonLayoutEngine
{
    internal const int CommandTopInset = 6;
    internal const int CommandBottomInset = 8;
    internal const int CommandVerticalInset = CommandTopInset + CommandBottomInset;
    internal const int GroupSideInset = 6;
    internal const int CollapsedGroupSideInset = 3;
    internal const int CollapsedGroupCaptionInset = 5;
    internal const int GroupDividerWidth = 1;
    private readonly Dictionary<(RibbonGroup Group, int State, int Dpi, bool IncludeCaption), MeasuredGroup> _cache = [];
    internal void Clear() => _cache.Clear();
    private static int LargeItemWidth(RibbonItem item, Font font, int dpi, RibbonTheme theme)
    {
        int S(double n) => Scale(n, dpi);
        int label = RibbonCaptionLayout.TextWidth(item.Text, font);
        var metrics = RibbonDensityMetrics.For(item.Ribbon?.Density ?? RibbonDensity.Compact);
        int padding = item is RibbonDropDownItem and not RibbonSplitButtonItem ? 30 : 14;
        int width = Math.Clamp(label + S(padding + (metrics.Touch ? 8 : 0)), S(metrics.LargeWidth), S(Math.Max(metrics.LargeWidth, theme.LargeButtonMaxWidth)));
        if (item is RibbonSplitButtonItem { Layout: RibbonSplitButtonLayout.Horizontal })
            width = RibbonCommandSplitMetrics.For(item.Ribbon?.Density ?? RibbonDensity.Compact, theme).MeasureWidth(width, dpi, true);
        return width;
    }
    internal static int Scale(double value, int dpi) => (int)Math.Round(value * dpi / 96d);
    internal MeasuredGroup Measure(RibbonGroup group, int state, Font font, int dpi, RibbonTheme theme, bool includeCaption = true)
    {
        var key = (group, state, dpi, includeCaption);
        if (_cache.TryGetValue(key, out var cached))
            return cached;
        int S(double n) => Scale(n, dpi);
        var metrics = RibbonDensityMetrics.For(group.Ribbon?.Density ?? RibbonDensity.Compact);
        var chrome = new RibbonChromeMetrics(theme, group.Ribbon?.Density ?? RibbonDensity.Compact);
        if (state == 3)
        {
            int caption = RibbonCaptionLayout.TextWidth(group.DisplayText, font);
            int desired = caption + S(2 * (CollapsedGroupSideInset + CollapsedGroupCaptionInset));
            int width = Math.Clamp(desired, S(metrics.Touch ? 80 : 62), S(theme.CollapsedGroupMaxWidth));
            width += 2 * Math.Max(0, S(chrome.GroupPadding(true)) - S(CollapsedGroupSideInset));
            return _cache[key] = new(width + GroupDividerWidth, []);
        }
        int side = S(chrome.GroupPadding()), columnGap = chrome.ColumnGap();
        int x = side, row = 0, columnWidth = 0, columnStart = 0;
        int fontLogical = (int)Math.Ceiling(font.Height * 96d / dpi);
        bool fields = group.Items.Any(i => i.Visible && RibbonEditorLayout.IsField(i, i is RibbonComboBoxItem ? i.SizePolicy.At(state) : RibbonItemSize.Medium));
        int rowLogical = RibbonEditorLayout.CommandRowLogical(font, dpi, group.Ribbon?.Density ?? RibbonDensity.Compact, theme, fields), captionLogical = Math.Max(20, fontLogical + 6);
        var contentMetrics = new RibbonCommandContentMetrics(theme);
        bool padded = group.Items.Any(i => i.Visible && RibbonCommandContentMetrics.Applies(i, RibbonCommandContentMetrics.Size(i, state)));
        if (padded) rowLogical = Math.Max(rowLogical, contentMetrics.RowLogical(font, dpi));
        int commandHeight = S(theme.BodyHeight - captionLogical - CommandVerticalInset);
        if (fields && RibbonEditorMetrics.HasHeightOverride(theme) || padded && contentMetrics.HasVertical) commandHeight = Math.Max(commandHeight, S(3 * rowLogical));
        bool explicitRows = group.Layout != RibbonGroupLayout.Columns, hasLarge = false;
        int rowCount = group.Layout == RibbonGroupLayout.ThreeRows ? 3 : 2;
        int occupiedRows = 0;
        int[] rowWidths = new int[rowCount];
        var items = new List<MeasuredItem>();
        void FinishColumn()
        {
            if (explicitRows)
            {
                x += rowWidths.Max();
                Array.Clear(rowWidths);
                columnStart = items.Count;
                return;
            }
            if (row == 0)
                return;
            bool reserve = items.Skip(columnStart).Any(entry => entry.Item is RibbonCheckBoxItem or RibbonRadioButtonItem || entry.Item.Icon is not null || entry.Item.Image is not null || entry.Item.LargeImage is not null);
            int labelWidth = items.Skip(columnStart).Where(entry => RibbonEditorLayout.IsField(entry.Item, entry.Size))
                .Select(entry => RibbonEditorLayout.LabelWidth(entry.Item, font, dpi)).DefaultIfEmpty(0).Max();
            foreach (var entry in items.Skip(columnStart).Where(entry => RibbonEditorLayout.IsField(entry.Item, entry.Size)))
                columnWidth = Math.Max(columnWidth, (entry.Item is RibbonComboBoxItem { ShowLabel: false } ? 0 : labelWidth)
                    + RibbonEditorLayout.InputWidth((IRibbonEditorItem)entry.Item, dpi, group.Ribbon?.Density ?? RibbonDensity.Compact, font, 6));
            for (int index = columnStart; index < items.Count; index++)
            {
                var entry = items[index];
                items[index] = entry with
                {
                    Bounds = entry.Bounds with
                    {
                        Width = entry.Size == RibbonItemSize.Small ? entry.Bounds.Width : columnWidth
                    },
                    ReserveIcon = reserve,
                    LabelWidth = RibbonEditorLayout.IsField(entry.Item, entry.Size) && entry.Item is not RibbonComboBoxItem { ShowLabel: false } ? labelWidth : 0
                };
            }
            x += columnWidth + S(columnGap);
            row = 0;
            columnWidth = 0;
            columnStart = items.Count;
        }
        foreach (var item in group.Items.Where(i => i.Visible))
        {
            if (item is RibbonMenuSeparatorItem)
            {
                FinishColumn();
                items.Add(new(item, new(x, S(CommandTopInset), S(9), commandHeight), RibbonItemSize.Small));
                x += S(9 + columnGap);
                columnStart = items.Count;
                continue;
            }
            var size = item is RibbonComboBoxItem ? item.SizePolicy.At(state) == RibbonItemSize.Small ? RibbonItemSize.Small : RibbonItemSize.Medium
                : item is IRibbonEditorItem or RibbonCheckBoxItem or RibbonRadioButtonItem ? RibbonItemSize.Medium : item.SizePolicy.At(state);
            // A reduced in-ribbon gallery stays a full-column command. Its
            // strip/dropdown presentation is independent of the painted size.
            bool galleryDropDown = item is RibbonGalleryItem { IsInRibbon: true } && size != RibbonItemSize.Large;
            if (galleryDropDown) size = RibbonItemSize.Large;
            bool large = size == RibbonItemSize.Large;
            int label = TextRenderer.MeasureText(item.Text, font, new Size(1000, 1000), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
            bool dropDownOnly = item is RibbonDropDownItem and not RibbonSplitButtonItem;
            int width = large ? LargeItemWidth(item, font, dpi, theme) : size == RibbonItemSize.Small ? S(metrics.SmallWidth) : Math.Max(S(metrics.MediumWidth), Math.Min(S(180 + (metrics.Touch ? 16 : 0)), label + S(metrics.CaptionPadding)));
            if (item is RibbonComboBoxItem && size == RibbonItemSize.Small) width = S(metrics.SmallWidth + 12);
            if (item is IRibbonEditorItem editor && RibbonEditorLayout.IsField(item, size))
                width = RibbonEditorLayout.LabelWidth(item, font, dpi) + RibbonEditorLayout.InputWidth(editor, dpi, group.Ribbon?.Density ?? RibbonDensity.Compact, font, 6);
            if (large && !galleryDropDown && item is RibbonGalleryItem { IsInRibbon: true } gallery)
            {
                var spacing = new RibbonGalleryMetrics(theme, group.Ribbon?.Density ?? RibbonDensity.Compact);
                width = S(gallery.InRibbonColumnCount * Math.Max(gallery.TileWidth, metrics.GalleryWidth) + spacing.UtilityWidth + 3 * spacing.ContentPadding);
            }
            int contentExtra = RibbonCommandContentMetrics.Applies(item, size) ? contentMetrics.ExtraWidth(dpi) : 0;
            if (item is RibbonSplitButtonItem && !large)
                width = RibbonCommandSplitMetrics.For(group.Ribbon?.Density ?? RibbonDensity.Compact, theme).MeasureWidth(width, dpi, false, contentExtra: contentExtra);
            else
            {
                width += contentExtra;
                if (dropDownOnly && !large) width += S(metrics.CommandDropDownArrow);
            }
            if (large)
            {
                FinishColumn();
                hasLarge = true;
                items.Add(new(item, new(x, S(CommandTopInset), width, commandHeight), size, GalleryDropDown: galleryDropDown));
                x += width + S(columnGap);
                columnStart = items.Count;
            }
            else
            {
                if (explicitRows)
                {
                    int itemRow = Math.Min((int)item.Row, rowCount - 1);
                    int labelWidth = RibbonEditorLayout.IsField(item, size) ? RibbonEditorLayout.LabelWidth(item, font, dpi) : 0;
                    bool reserve = item is RibbonCheckBoxItem or RibbonRadioButtonItem || item.Icon is not null || item.Image is not null || item.LargeImage is not null;
                    items.Add(new(item, new(x + rowWidths[itemRow], S(CommandTopInset + itemRow * rowLogical), width, S(rowLogical - 1)), size, reserve, labelWidth));
                    rowWidths[itemRow] += width + S(columnGap);
                }
                else
                {
                    items.Add(new(item, new(x, S(CommandTopInset + row * rowLogical), width, S(rowLogical - 1)), size));
                    columnWidth = Math.Max(columnWidth, width);
                    occupiedRows = Math.Max(occupiedRows, ++row);
                    if (row == 3) FinishColumn();
                }
            }
        }
        FinishColumn();
        if (explicitRows || !hasLarge && occupiedRows == 2)
        {
            int bandRows = explicitRows ? rowCount : 2;
            int verticalOffset = Math.Max(0, (commandHeight - S((bandRows - 1) * rowLogical) - S(rowLogical - 1)) / 2);
            for (int index = 0; index < items.Count; index++)
                if (items[index] is { Size: not RibbonItemSize.Large, Item: not RibbonMenuSeparatorItem } entry)
                    items[index] = entry with { Bounds = entry.Bounds with { Y = entry.Bounds.Y + verticalOffset } };
        }
        int header = includeCaption ? TextRenderer.MeasureText(group.DisplayText, font).Width + S(20) : 0;
        if (includeCaption && group.VisibleLauncher is not null)
            header += RibbonGroupPanelMetrics.LauncherWidth(dpi, group.Ribbon?.Density ?? RibbonDensity.Compact);
        // Drop the final column gap. The divider has its own device-pixel lane.
        int contentWidth = items.Count == 0 ? 0 : items.Max(i => i.Bounds.Right) - side;
        int groupWidth = Math.Max(contentWidth + 2 * side, header);
        if ((groupWidth - contentWidth) % 2 != 0) groupWidth++;
        int offset = (groupWidth - contentWidth) / 2 - side;
        if (offset != 0)
        {
            // A column of buttons can use the caption's spare width. Preserve
            // natural widths in mixed layouts and keep small icons at their measured size.
            bool stretch = items.All(item => item.Bounds.Left == side && item.Item is
                (RibbonButtonItem and not (RibbonCheckBoxItem or RibbonRadioButtonItem) or RibbonDropDownItem and not RibbonGalleryItem { IsInRibbon: true }))
                && items.Any(item => item.Size is RibbonItemSize.Large or RibbonItemSize.Medium);
            for (int i = 0; i < items.Count; i++)
            {
                var bounds = items[i].Bounds;
                if (!stretch) bounds.X += offset;
                else if (items[i].Size is RibbonItemSize.Large or RibbonItemSize.Medium) bounds.Width = groupWidth - 2 * side;
                items[i] = items[i] with { Bounds = bounds };
            }
        }
        return _cache[key] = new(groupWidth + GroupDividerWidth, items);
    }
    internal RibbonLayoutSnapshot Build(RibbonControl ribbon, int tabOffset, int bodyOffset)
    {
        var result = new RibbonLayoutSnapshot();
        int dpi = ribbon.DeviceDpi;
        int S(double n) => Scale(n, dpi);
        int tabHeight = S(ribbon.LayoutTheme.TabHeight), tabTop = ribbon.WindowCaptionHeight;
        var placement = ribbon.EffectiveQuickAccessPosition;
        var client = ribbon.ClientRectangle;
        var tabs = ribbon.GetPresentedTabs().Where(t => t.Visible || ReferenceEquals(t, ribbon.DesignPreviewTab)).ToArray();
        var chrome = new RibbonChromeMetrics(ribbon.Theme, ribbon.Density);
        var headerMetrics = RibbonPresentationResolver.Header(ribbon.Theme).ResolveMetrics(ribbon.Theme, ribbon.Density);
        var widths = tabs.Select(t => Math.Max(S(headerMetrics.TabMinimum), TextRenderer.MeasureText(t.DisplayText, ribbon.Font).Width + S(2 * headerMetrics.TabPadding))).ToArray();
        var action = ribbon.HeaderAction;
        var metrics = RibbonDensityMetrics.For(ribbon.Density);
        var mdiItems = ribbon.MdiCaptionItems.ToArray();
        var (actionWidth, mdiIconWidth, mdiButtonWidth) = RibbonHeaderButtonLayout.Measure(ribbon, mdiItems.Length);
        int tabTotal = widths.Sum(), utilityWidth = actionWidth + mdiIconWidth + mdiItems.Length * mdiButtonWidth;
        int tabsStart = 0;
        if (ribbon.HasFileMenu)
        {
            if (ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb)
            {
                var bounds = RibbonApplicationButtonMetrics.Measure(ribbon);
                if (!bounds.IsEmpty)
                {
                    var appearance = ribbon.Theme.ApplicationButtonAppearance ?? RibbonApplicationButtonAppearanceSettings.Default;
                    int shadow = RibbonApplicationButtonMetrics.ShadowPadding(appearance, dpi);
                    var clip = Rectangle.Intersect(client, Rectangle.Inflate(bounds, shadow, shadow));
                    result.Targets.Add(new(TargetKind.FileMenu, ribbon.FileMenu, bounds, clip, Circular: true));
                    tabsStart = Math.Min(client.Width, RibbonApplicationButtonMetrics.Reservation(ribbon));
                }
            }
            else
            {
                int keepQuickAccess = ribbon.ShowQuickAccess && placement == RibbonQuickAccessPosition.TabRow ? S(metrics.QuickAccessButton + 2 * chrome.QuickAccessPadding) : 0;
                int available = Math.Max(0, client.Width - utilityWidth - S(24) - keepQuickAccess);
                int margin = Math.Min(S(ribbon.LayoutTheme.BodyMargin.Left), available);
                int width = Math.Min(Math.Max(S(headerMetrics.FileMinimum), TextRenderer.MeasureText(ribbon.FileMenu.Text, ribbon.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width + S(2 * headerMetrics.TabPadding)), available - margin);
                if (width > 0)
                {
                    var bounds = new Rectangle(tabsStart + margin, tabTop, width, tabHeight);
                    result.Targets.Add(new(TargetKind.FileMenu, ribbon.FileMenu, bounds, bounds));
                    tabsStart = bounds.Right;
                }
            }
        }
        if (ribbon.ShowQuickAccess)
        {
            bool below = placement == RibbonQuickAccessPosition.BelowRibbon;
            int available = below ? client.Width : Math.Min(S(ribbon.QuickAccessMaxWidth), Math.Max(0, client.Width - tabsStart - utilityWidth - S(24)));
            var slot = placement == RibbonQuickAccessPosition.TitleBar ? ribbon.WindowHost!.QuickAccessSlot(ribbon) : below ? RibbonQuickAccessLayout.BelowBounds(new(client.Width, Math.Max(0, client.Height - ribbon.MessageHeight)), ribbon.QuickAccessHeight, ribbon.LayoutTheme.BodyMargin, ribbon.JoinBelowRibbonQuickAccess, dpi)
                : new Rectangle(tabsStart, tabTop, available, tabHeight);
            var quickAccess = RibbonQuickAccessLayout.Build(ribbon, slot, below);
            result.QuickAccessBounds = quickAccess.QuickAccessBounds;
            result.QuickAccessOverflowItems.AddRange(quickAccess.QuickAccessOverflowItems);
            result.Targets.AddRange(quickAccess.Targets);
            if (placement == RibbonQuickAccessPosition.TabRow) tabsStart += result.QuickAccessBounds.Width;
        }
        int tabsWidth = Math.Max(0, client.Width - utilityWidth - tabsStart);
        bool tabOverflow = tabTotal > tabsWidth;
        // Keep part of a tab reachable when the utility and two full-size
        // scrollers would otherwise consume the complete narrow tab strip.
        int tabScrollWidth = tabOverflow ? Math.Min(headerMetrics.HeaderScrollWidth(dpi, tabHeight), Math.Max(0, (tabsWidth - S(24)) / 2)) : 0;
        var tabViewport = new Rectangle(tabsStart + tabScrollWidth, tabTop, Math.Max(0, tabsWidth - 2 * tabScrollWidth), tabHeight);
        result.TabExtent = tabTotal;
        result.TabViewport = tabViewport;
        int tx = tabViewport.Left - Math.Clamp(tabOffset, 0, Math.Max(0, tabTotal - tabViewport.Width));
        for (int i = 0; i < tabs.Length; i++)
        {
            result.Targets.Add(new(TargetKind.Tab, tabs[i], new(tx, tabTop, widths[i], tabHeight), tabViewport));
            tx += widths[i];
        }
        if (tabOverflow)
        {
            var tabsClip = new Rectangle(tabsStart, tabTop, tabsWidth, tabHeight);
            result.Targets.Add(new(TargetKind.TabBack, null, new(tabsStart, tabTop, tabScrollWidth, tabHeight), tabsClip));
            result.Targets.Add(new(TargetKind.TabNext, null, new(tabsStart + tabsWidth - tabScrollWidth, tabTop, tabScrollWidth, tabHeight), tabsClip));
        }
        int utilityLeft = client.Width - utilityWidth;
        if (action is { } header) result.Targets.Add(new(header.Kind, header.Element, new(utilityLeft, tabTop, actionWidth, tabHeight), client));
        int mdiLeft = utilityLeft + actionWidth;
        if (mdiIconWidth > 0)
        {
            int side = Math.Min(S(16), tabHeight);
            result.MdiIconBounds = new(mdiLeft + (mdiIconWidth - side) / 2, tabTop + (tabHeight - side) / 2, side, side);
            mdiLeft += mdiIconWidth;
        }
        foreach (var item in mdiItems)
        {
            if (mdiButtonWidth == 0) break;
            var bounds = new Rectangle(mdiLeft, tabTop, mdiButtonWidth, tabHeight);
            result.Targets.Add(new(TargetKind.MdiCaption, item, bounds, bounds));
            mdiLeft += mdiButtonWidth;
        }
        if (!ribbon.IsMinimized && ribbon.DisplaySelectedTab is { } selected)
        {
            var bodyLayout = BuildBody(ribbon, selected, client.Width, bodyOffset, tabTop + tabHeight);
            result.BodyBounds = bodyLayout.BodyBounds; result.BodyViewport = bodyLayout.BodyViewport; result.BodyExtent = bodyLayout.BodyExtent;
            result.BodyFrameBounds = ribbon.JoinBelowRibbonQuickAccess && !result.QuickAccessBounds.IsEmpty
                ? Rectangle.Union(result.BodyBounds, result.QuickAccessBounds) : result.BodyBounds;
            result.Groups.AddRange(bodyLayout.Groups);
            result.SimplifiedDividers.AddRange(bodyLayout.SimplifiedDividers);
            result.Targets.AddRange(bodyLayout.Targets.SelectMany(t => RibbonSplitLayout.Expand(t, dpi, false)));
        }
        var messages = RibbonMessageLayout.Measure(ribbon, ribbon.MessageWidth, dpi);
        if (messages.Height > 0)
        {
            int left = ribbon.JoinMessageBar ? Math.Min(client.Width, S(ribbon.LayoutTheme.BodyMargin.Left)) : 0;
            int top = client.Height - messages.Height - (ribbon.JoinMessageBar ? S(ribbon.LayoutTheme.BodyMargin.Bottom) : 0);
            result.MessageBounds = new(left, top, ribbon.MessageWidth, messages.Height);
            int index = 0;
            foreach (var measured in messages.Rows)
            {
                var row = RibbonMessageLayout.Offset(measured, left, top); result.Messages.Add(row); index++;
                if (!row.Action.IsEmpty) result.Targets.Add(new(TargetKind.MessageAction, row.Message.Action, row.Action, row.Bounds, RibbonItemSize.Medium, AutomaticKeyTip: $"M{index}A"));
                if (!row.Close.IsEmpty) result.Targets.Add(new(TargetKind.MessageClose, row.Message.Close, row.Close, row.Bounds, RibbonItemSize.Small, AutomaticKeyTip: $"M{index}X"));
            }
        }
        return ribbon.IsRtl ? result.Mirror(client.Width) : result;
    }
    internal RibbonLayoutSnapshot BuildBody(RibbonControl ribbon, RibbonTab selected, int width, int bodyOffset, int top = 0)
    {
        if (ribbon.LayoutMode == RibbonLayoutMode.Simplified) return BuildSimplified(ribbon, selected, width, bodyOffset, top);
        var result = new RibbonLayoutSnapshot();
        int dpi = ribbon.DeviceDpi;
        int S(double n) => Scale(n, dpi);
        int bodyHeight = S(ribbon.LayoutTheme.BodyHeight);
        int scrollWidth = S(RibbonDensityMetrics.For(ribbon.Density).ScrollButton);
        var groups = ribbon.GetPresentedGroups(selected).Where(g => g.Visible).ToArray();
        var maps = groups.Select(g => RibbonQuickAccess.RetainsGroup(g) ? new[] { 3 } : !g.CanResize ? new[] { 0 } : g.ReductionMode switch { RibbonGroupReductionMode.Resize => new[] { 0, 1, 2 }, RibbonGroupReductionMode.ResizeThenCollapse => new[] { 0, 1, 2, 3 }, _ => new[] { 0, 3 } }).ToArray();
        var tables = groups.Select((g, i) => maps[i].Select(s => (double)Measure(g, s, ribbon.Font, dpi, ribbon.LayoutTheme).Width).ToArray()).ToArray();
        var order = groups.Select((g, i) => (g, i)).Where(p => p.g.CanResize && !RibbonQuickAccess.RetainsGroup(p.g))
            .OrderByDescending(p => p.g.ReductionPriority.HasValue).ThenByDescending(p => p.g.ReductionPriority ?? int.MinValue)
            .ThenByDescending(p => p.g.ReductionPriority.HasValue ? 0 : tables[p.i][0]).ThenByDescending(p => p.i).Select(p => p.i).ToArray();
        var margin = ribbon.LayoutTheme.BodyMargin;
        var body = new Rectangle(S(margin.Left), top + S(margin.Top),
            Math.Max(0, width - S(margin.Left) - S(margin.Right)), bodyHeight);
        result.BodyBounds = body;
        result.BodyFrameBounds = body;
        var chrome = new RibbonChromeMetrics(ribbon.Theme, ribbon.Density);
        int inset = Math.Min(S(chrome.BodyInset()), body.Width / 2);
        int available = Math.Max(0, body.Width - 2 * inset);
        int[] states = ReductionAlgorithm.ComputeStates(available, tables, order);
        int total = groups.Select((g, i) => (int)tables[i][states[i]]).Sum();
        bool overflow = total > available;
        if (overflow)
        {
            available = Math.Max(0, available - 2 * scrollWidth);
            states = ReductionAlgorithm.ComputeStates(available, tables, order);
            total = groups.Select((g, i) => (int)tables[i][states[i]]).Sum();
        }
        var viewport = new Rectangle(body.Left + inset + (overflow ? scrollWidth : 0), body.Top, available, bodyHeight);
        result.BodyViewport = viewport;
        result.BodyExtent = total;
        int x = viewport.Left - Math.Clamp(bodyOffset, 0, Math.Max(0, total - available));
        for (int i = 0; i < groups.Length; i++)
        {
            int state = maps[i][states[i]];
            var measure = Measure(groups[i], state, ribbon.Font, dpi, ribbon.LayoutTheme);
            var bounds = new Rectangle(x, body.Top, measure.Width, bodyHeight);
            var frame = bounds;
            if (state == 3)
            {
                int side = Math.Min(S(chrome.GroupPadding(true)), Math.Max(0, (bounds.Width - GroupDividerWidth) / 2));
                bounds = Rectangle.FromLTRB(bounds.Left + side, bounds.Top + S(CommandTopInset),
                    bounds.Right - GroupDividerWidth - side, bounds.Bottom - S(CommandBottomInset));
            }
            result.Groups.Add(new(groups[i], bounds, state == 3, frame));
            if (state == 3)
                result.Targets.Add(new(TargetKind.Group, groups[i], bounds, viewport));
            else
            {
                foreach (var item in measure.Items)
                    result.Targets.Add(new(TargetKind.Item, item.Item, new(x + item.Bounds.X, body.Top + item.Bounds.Y, item.Bounds.Width, item.Bounds.Height), viewport, item.Size, item.ReserveIcon, LabelWidth: item.LabelWidth, GalleryDropDown: item.GalleryDropDown));
                if (groups[i].VisibleLauncher is { } launcher)
                {
                    var caption = RibbonGroupPanelMetrics.CaptionBounds(bounds, ribbon.Font, dpi);
                    var button = RibbonGroupPanelMetrics.LauncherBounds(caption, dpi, ribbon.Density);
                    if (!button.IsEmpty && ribbon.Theme.BodyAppearance?.GroupPanel is { HasOverrides: true } panel)
                    {
                        var label = RibbonGroupPanelMetrics.Resolve(frame, caption, panel, dpi).Caption;
                        if (label.Width > 0 && label.Height > 0)
                            button.Y = Math.Clamp(label.Top + (label.Height - button.Height) / 2, caption.Top, caption.Bottom - button.Height);
                    }
                    result.Targets.Add(new(TargetKind.Item, launcher, button, viewport, RibbonItemSize.Small));
                }
            }
            x += measure.Width;
        }
        if (overflow)
        {
            int scrollInset = Math.Min(S(Math.Min(ribbon.LayoutTheme.BodyScrollButtonVerticalInset, ribbon.LayoutTheme.BodyHeight)), bodyHeight / 2);
            int scrollHeight = bodyHeight - 2 * scrollInset;
            result.Targets.Add(new(TargetKind.BodyBack, null, new(body.Left + inset, body.Top + scrollInset, scrollWidth, scrollHeight), body));
            result.Targets.Add(new(TargetKind.BodyNext, null, new(body.Right - inset - scrollWidth, body.Top + scrollInset, scrollWidth, scrollHeight), body));
        }
        return result;
    }
}
