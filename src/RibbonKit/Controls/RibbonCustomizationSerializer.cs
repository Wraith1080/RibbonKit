using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using RibbonKit.Localization;

namespace RibbonKit.Controls;

/// <summary>
/// Saves and restores a ribbon's user customization (tab order/visibility/renames, custom
/// tabs, custom groups anywhere, custom-group commands, group layout/icon, item sizes, and
/// the quick access toolbar) as JSON — so customizations survive restarts, and so Reset /
/// Import / Export are just Apply of a different string.
/// </summary>
/// <remarks>
/// <para>
/// <b>Identity.</b> Everything is keyed by <see cref="Ribbon.CommandIdProperty"/> — a stable
/// string the app assigns to the built-in tabs, groups, and commands it wants persistable
/// (proxies reference their source command by this id, so a saved "custom group contains Bold"
/// survives even though the proxy object does not). Custom tabs/groups created by
/// <see cref="RibbonCustomizePage"/> or <see cref="RibbonSimplifiedCustomizePage"/>
/// auto-get a generated id. Elements without an id are left
/// alone: not serialized, never moved/removed by <see cref="Apply"/>.
/// </para>
/// <para>
/// <b>Typical flow.</b> At startup, after the ribbon is built: capture a baseline with
/// <see cref="Serialize"/> (for Reset), then <see cref="Apply"/> the saved JSON if present.
/// On change/close, <see cref="Serialize"/> and store. <see cref="Apply"/> reconciles from ANY
/// state, so passing the baseline resets, and passing an imported string imports.
/// </para>
/// </remarks>
public static class RibbonCustomizationSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Captures classic structure, QAT and simplified selections with group identity in a separate versioned section. Stable tab/command IDs enable restart persistence; group IDs preserve assignments, with source-only fallback for untagged built-in groups.</summary>
    public static string Serialize(Ribbon ribbon)
    {
        ArgumentNullException.ThrowIfNull(ribbon);
        return JsonSerializer.Serialize(BuildLayout(ribbon), Options);
    }

    /// <summary>
    /// Reconciles <paramref name="ribbon"/> to match a JSON layout produced by
    /// <see cref="Serialize"/>: reorders/hides/renames built-in tabs and groups, rebuilds custom
    /// tabs/groups and their proxy commands, and rebuilds the QAT. Robust from any starting state
    /// (so it doubles as Reset when given a baseline). Missing ids are skipped; unknown
    /// (non-persisted) elements are preserved at the end of their parent. Silently ignores an
    /// empty/invalid string.
    /// </summary>
    public static void Apply(Ribbon ribbon, string? json)
    {
        ArgumentNullException.ThrowIfNull(ribbon);
        if (!TryReadLayout(json, out var layout)) return;
        List<RibbonMergeSource> merged = ribbon.UnmergeAllForRebuild();
        try { ApplyLayout(ribbon, layout!); }
        finally { ribbon.RemergeAfterRebuild(merged); }
    }

    internal static void ApplyUserLayout(Ribbon ribbon, string? json)
    {
        if (!ribbon.CanUserCustomizeRibbon || !TryReadLayout(json, out var layout)) return;
        List<RibbonMergeSource> merged = ribbon.UnmergeAllForRebuild();
        try { ApplyLayout(ribbon, layout!, userInitiated: true); }
        finally { ribbon.RemergeAfterRebuild(merged); }
    }

    internal static RibbonLayoutDto CaptureLayout(Ribbon ribbon) => BuildLayout(ribbon);
    internal static string WriteLayout(RibbonLayoutDto layout) => JsonSerializer.Serialize(layout, Options);
    internal static bool TryReadLayout(string? json, out RibbonLayoutDto? layout)
    {
        layout = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            // System.Text.Json ignores unknown properties. Without a small shape check, a valid
            // but unrelated object such as { "theme": "dark" } deserializes to an empty layout
            // and destructively clears every customization and QAT item. Every document produced
            // by Serialize has both arrays (including older files), so require that signature.
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty(nameof(RibbonLayoutDto.Tabs), out JsonElement tabs)
                || tabs.ValueKind != JsonValueKind.Array
                || !root.TryGetProperty(nameof(RibbonLayoutDto.QuickAccess), out JsonElement quickAccess)
                || quickAccess.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            if (root.TryGetProperty(nameof(RibbonLayoutDto.Simplified), out JsonElement simplified)
                && simplified.ValueKind != JsonValueKind.Null
                && (simplified.ValueKind != JsonValueKind.Object
                    || !simplified.TryGetProperty(nameof(SimplifiedDto.Version), out JsonElement version)
                    || version.ValueKind != JsonValueKind.Number
                    || !version.TryGetInt32(out int schemaVersion)
                    || (schemaVersion is 1 or 2 && (!simplified.TryGetProperty(nameof(SimplifiedDto.Tabs), out JsonElement selections)
                        || selections.ValueKind != JsonValueKind.Array
                        || selections.EnumerateArray().Any(tab => tab.ValueKind != JsonValueKind.Object
                            || !tab.TryGetProperty(nameof(SimplifiedTabDto.Commands), out JsonElement commands)
                            || commands.ValueKind != JsonValueKind.Array)))))
                return false;

            layout = root.Deserialize<RibbonLayoutDto>(Options);
        }
        catch (JsonException)
        {
            return false; // Corrupt/foreign string — leave the ribbon as-is.
        }

        if (layout is null || !IsValid(layout))
        {
            return false;
        }

        return true;
    }

    private static bool IsValid(RibbonLayoutDto layout)
    {
        if (layout.Tabs is null
            || layout.QuickAccess is null
            || (layout.QuickAccessPosition is { } position && !Enum.IsDefined(position)))
        {
            return false;
        }

        var tabIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (TabDto? tab in layout.Tabs)
        {
            if (tab?.Groups is null)
            {
                return false;
            }
            if (tab.Id is { Length: > 0 } tabId && !tabIds.Add(tabId)) return false;
            var groupIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (GroupDto? group in tab.Groups)
            {
                if (group is null || !Enum.IsDefined(group.Layout))
                {
                    return false;
                }
                if (group.Id is { Length: > 0 } groupId && !groupIds.Add(groupId)) return false;

                if (group.Commands is null)
                {
                    continue; // Built-in groups and older files omit this collection.
                }

                foreach (CommandDto? command in group.Commands)
                {
                    if (command is null || !Enum.IsDefined(command.Size))
                    {
                        return false;
                    }
                }
            }
        }

        if (layout.Simplified is { Version: 1 or 2 } simplified &&
            (simplified.Tabs is null || simplified.Tabs.Any(tab => tab?.Commands is null ||
                tab.Commands.Any(command => command is null || command.Size is not (RibbonControlSize.Small or RibbonControlSize.Medium)))))
            return false;
        return layout.QuickAccess.All(item => item is not null);
    }

    // Applies only the QAT scope, preserving live tab/group objects and session-only selections.
    internal static void ApplyQuickAccessLayout(Ribbon ribbon, RibbonLayoutDto layout, bool userInitiated = false)
    {
        BuildIdentity(ribbon, out var sources, out _, out _);
        var declared = ribbon.DeclaredQuickAccessCommands.Concat(ribbon.QuickAccessItems.OfType<FrameworkElement>())
            .Where(item => Ribbon.GetQuickAccessSource(item) is null && Ribbon.GetCommandId(item) is not null)
            .GroupBy(item => Ribbon.GetCommandId(item)!).ToDictionary(group => group.Key, group => group.First());
        if (!userInitiated || ribbon.CanUserCustomizeQuickAccess)
        {
            ribbon.QuickAccessItems.Clear();
            foreach (var item in layout.QuickAccess)
            {
                if (item.Ref is null) continue;
                if (declared.TryGetValue(item.Ref, out var original)) ribbon.QuickAccessItems.Add(original);
                else if (sources.TryGetValue(item.Ref, out var source) && !ribbon.IsInQuickAccess(source))
                    ribbon.QuickAccessItems.Add(ribbon.CreateCommandProxy(source, RibbonControlSize.Small));
            }
        }
        if ((!userInitiated || ribbon.CanUserRepositionQuickAccess) && layout.QuickAccessPosition is { } position) ribbon.SetCurrentValue(Ribbon.QuickAccessPositionProperty, position);
        if ((!userInitiated || ribbon.CanUserToggleQuickAccessVisibility) && layout.IsQuickAccessVisible is { } visible) ribbon.SetCurrentValue(Ribbon.IsQuickAccessVisibleProperty, visible);
    }

    // ---- Serialize ---------------------------------------------------------------

    private static RibbonLayoutDto BuildLayout(Ribbon ribbon)
    {
        BuildIdentity(ribbon, out _, out Dictionary<FrameworkElement, string> idOf, out Dictionary<string, ImageSource> iconById);
        var layout = new RibbonLayoutDto();

        foreach (RibbonTab tab in ribbon.Tabs)
        {
            if (tab.IsContextual)
            {
                continue; // App-driven visibility; never persisted.
            }

            // Merged tabs belong to a transient child (an MDI document, a plug-in). Persisting
            // their order or visibility would restore stale state into a ribbon whose source is
            // gone — and a group a source contributed into a HOST tab would come back as a user
            // customization, which is worse. Skip both (plan §5.2).
            if (Ribbon.GetIsMerged(tab))
            {
                continue;
            }

            string? tabId = Ribbon.GetCommandId(tab);
            bool tabCustom = Ribbon.GetIsCustom(tab);
            if (!tabCustom && tabId is null)
            {
                continue; // Unidentifiable built-in tab — can't be re-found on load.
            }

            var tabDto = new TabDto
            {
                Id = tabId,
                IsCustom = tabCustom,
                Header = tab.Header?.ToString(),
                // NOT tab.Visibility: a modal tab hides every other tab with Visibility, so
                // capturing the live value while Print Preview is open would persist the whole
                // ribbon as hidden and restore a one-tab ribbon on the next run. The ribbon
                // reports the pre-modal ("authored") value here.
                Visible = ribbon.GetAuthoredVisibility(tab) == Visibility.Visible,
            };

            foreach (RibbonGroup group in tab.Groups)
            {
                // A group a merge source injected into this HOST tab must not be captured as part
                // of the tab's layout — on restore it would be re-created as a user customization
                // belonging to a child that may not even be loaded (plan §5.2).
                if (Ribbon.GetIsMerged(group))
                {
                    continue;
                }

                string? groupId = Ribbon.GetCommandId(group);
                bool groupCustom = Ribbon.GetIsCustom(group);
                if (!groupCustom && groupId is null)
                {
                    continue;
                }

                var groupDto = new GroupDto
                {
                    Id = groupId,
                    IsCustom = groupCustom,
                    Header = group.Header?.ToString(),
                    Layout = group.Layout,
                };

                if (groupCustom)
                {
                    groupDto.IconCommandId = FindIconId(group.Icon, iconById);
                    groupDto.Commands = new List<CommandDto>();
                    foreach (FrameworkElement proxy in group.Items.OfType<FrameworkElement>())
                    {
                        FrameworkElement source = Ribbon.GetQuickAccessSource(proxy) ?? proxy;

                        // Prefer the app-assigned CommandId; fall back to the auto-derived
                        // path id so a proxy of an UNTAGGED built-in still round-trips.
                        string? sourceId = idOf.TryGetValue(source, out string? id) ? id : Ribbon.GetCommandId(source);
                        if (sourceId is null)
                        {
                            continue; // Source can't be re-found on load — skip this proxy.
                        }

                        groupDto.Commands.Add(new CommandDto
                        {
                            SourceId = sourceId,
                            Header = HeaderOf(proxy),
                            Size = SizeOf(proxy),
                        });
                    }
                }

                tabDto.Groups.Add(groupDto);
            }

            layout.Tabs.Add(tabDto);
        }

        foreach (object item in ribbon.QuickAccessItems)
        {
            if (item is not FrameworkElement element)
            {
                continue;
            }

            // Proxies of a merge source's commands are never persisted: the source may not be
            // present on the next run, and the proxy would restore pointing at nothing. They are
            // parked (disabled) rather than deleted while the source is away — plan §5.4.
            if (Ribbon.GetMergeSource(element) is not null)
            {
                continue;
            }

            // A proxy persists its SOURCE's id (explicit or auto-derived); a hand-declared item
            // persists its OWN id.
            FrameworkElement? proxySource = Ribbon.GetQuickAccessSource(element);
            string? refId = proxySource is not null
                ? (idOf.TryGetValue(proxySource, out string? sid) ? sid : Ribbon.GetCommandId(proxySource))
                : Ribbon.GetCommandId(element);
            if (refId is not null)
            {
                layout.QuickAccess.Add(new QatDto { Ref = refId });
            }
        }

        layout.QuickAccessPosition = ribbon.QuickAccessPosition;
        layout.IsQuickAccessVisible = ribbon.IsQuickAccessVisible;
        layout.Simplified = new SimplifiedDto();
        foreach (var pair in ribbon.SimplifiedOverrides)
        {
            if (Ribbon.GetCommandId(pair.Key) is not { Length: > 0 } tabId) continue;
            var commands = pair.Value.Where(choice => Ribbon.GetCommandId(choice.Source) is { Length: > 0 }
                && choice.Group is { } group && !Ribbon.GetIsMerged(group)
                && Ribbon.GetMergeSource(choice.Source) is null && !Ribbon.GetIsMerged(choice.Source));
            layout.Simplified.Tabs.Add(new SimplifiedTabDto
            {
                TabId = tabId,
                Commands = commands.Select(choice => new SimplifiedCommandDto
                { SourceId = Ribbon.GetCommandId(choice.Source), GroupId = Ribbon.GetCommandId(choice.Group!), Size = choice.Size }).ToList(),
            });
        }
        return layout;
    }

    // ---- Apply -------------------------------------------------------------------

    private static void ApplyLayout(Ribbon ribbon, RibbonLayoutDto layout, bool userInitiated = false)
    {
        // An absent/unknown optional section preserves choices across rebuilt custom identities.
        var retainedSelections = layout.Simplified is not { Version: 1 or 2 }
            ? ribbon.SimplifiedOverrides.Select(pair => new KeyValuePair<RibbonTab, List<SimplifiedCommandChoice>>(pair.Key, pair.Value.ToList())).ToList()
            : null;
        // 1. Catalog identity → live element, from the CURRENT ribbon (custom-group proxies are
        //    excluded by the catalog, so `sources` holds only real command controls + QAT items).
        //    `sources` is keyed by BOTH the app's explicit CommandId AND the auto-derived path id,
        //    so a saved proxy resolves whichever id form it was serialized with.
        BuildIdentity(ribbon, out Dictionary<string, FrameworkElement> sources, out _, out Dictionary<string, ImageSource> iconById);

        var builtInTabs = new Dictionary<string, RibbonTab>();
        foreach (RibbonTab tab in ribbon.Tabs)
        {
            if (!Ribbon.GetIsCustom(tab) && Ribbon.GetCommandId(tab) is { } tabId)
            {
                builtInTabs.TryAdd(tabId, tab);
            }
        }

        // Hand-declared QAT items are also re-addable sources (keyed by their own id).
        var declaredQat = new Dictionary<string, FrameworkElement>();
        foreach (FrameworkElement fe in ribbon.DeclaredQuickAccessCommands.Concat(ribbon.QuickAccessItems.OfType<FrameworkElement>()))
        {
            if (Ribbon.GetQuickAccessSource(fe) is null && Ribbon.GetCommandId(fe) is { } id)
            {
                declaredQat.TryAdd(id, fe);
                sources.TryAdd(id, fe);
            }
        }

        // 2. Strip existing customizations back to the built-in skeleton.
        foreach (RibbonTab custom in ribbon.Tabs.Where(Ribbon.GetIsCustom).ToList())
        {
            ribbon.Tabs.Remove(custom);
        }

        foreach (RibbonTab tab in ribbon.Tabs)
        {
            foreach (RibbonGroup customGroup in tab.Groups.Where(Ribbon.GetIsCustom).ToList())
            {
                tab.Groups.Remove(customGroup);
            }
        }

        // 3. Build the desired tab list (creating custom tabs, configuring built-in ones).
        var desiredTabs = new List<RibbonTab>();
        foreach (TabDto tabDto in layout.Tabs)
        {
            RibbonTab? tab;
            if (tabDto.IsCustom)
            {
                tab = new RibbonTab
                {
                    Header = tabDto.Header ?? RibbonLocalization.GetString(RibbonString.NewTab),
                };
                Ribbon.SetIsCustom(tab, true);
                if (tabDto.Id is not null)
                {
                    Ribbon.SetCommandId(tab, tabDto.Id);
                }
            }
            else if (tabDto.Id is not null && builtInTabs.TryGetValue(tabDto.Id, out tab))
            {
                if (tabDto.Header is not null)
                {
                    tab.Header = tabDto.Header;
                }
            }
            else
            {
                continue; // Built-in tab no longer exists.
            }

            tab.Visibility = tabDto.Visible ? Visibility.Visible : Visibility.Collapsed;
            ReconcileGroups(ribbon, tab, tabDto, sources, iconById);
            desiredTabs.Add(tab);
        }

        // 4. Reorder tabs to match, preserving any current tab the layout didn't mention
        //    (a newly-shipped built-in tab, or a contextual tab) at the end.
        var extraTabs = ribbon.Tabs.Where(t => !desiredTabs.Contains(t)).ToList();
        ribbon.Tabs.Clear();
        foreach (RibbonTab tab in desiredTabs)
        {
            ribbon.Tabs.Add(tab);
        }

        foreach (RibbonTab tab in extraTabs)
        {
            ribbon.Tabs.Add(tab);
        }

        // 5. Rebuild the QAT in the saved order.
        // Custom groups were recreated above. Resolve group references to their
        // final objects, never to the discarded pre-Apply group.
        BuildIdentity(ribbon, out var currentSources, out _, out _);
        foreach (var key in sources.Where(pair => pair.Value is RibbonGroup).Select(pair => pair.Key).ToArray())
            sources.Remove(key);
        foreach (var pair in currentSources.Where(pair => pair.Value is RibbonGroup))
            sources[pair.Key] = pair.Value;
        if (!userInitiated || ribbon.CanUserCustomizeQuickAccess)
        {
            ribbon.QuickAccessItems.Clear();
            foreach (QatDto qat in layout.QuickAccess)
            {
                if (qat.Ref is null)
                {
                    continue;
                }

                if (declaredQat.TryGetValue(qat.Ref, out FrameworkElement? declared))
                {
                    ribbon.QuickAccessItems.Add(declared);
                }
                else if (sources.TryGetValue(qat.Ref, out FrameworkElement? source) && !ribbon.IsInQuickAccess(source))
                {
                    ribbon.QuickAccessItems.Add(ribbon.CreateCommandProxy(source, RibbonControlSize.Small));
                }
            }

        }

        // 6. Restore the QAT placement (title bar / above / below). Null in older files → keep current.
        if ((!userInitiated || ribbon.CanUserRepositionQuickAccess) && layout.QuickAccessPosition is { } position)
        {
            ribbon.QuickAccessPosition = position;
        }
        // Older layouts have no visibility preference; preserve the consumer's current value.
        if ((!userInitiated || ribbon.CanUserToggleQuickAccessVisibility) && layout.IsQuickAccessVisible is { } visible)
            ribbon.SetCurrentValue(Ribbon.IsQuickAccessVisibleProperty, visible);

        if (layout.Simplified is { Version: 1 or 2 } simplified)
        {
            ribbon.ResetSimplifiedOverrides();
            var seenTabs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var saved in simplified.Tabs)
            {
                if (saved.TabId is not { Length: > 0 } tabId || !seenTabs.Add(tabId)) continue;
                RibbonTab? tab = ribbon.Tabs.FirstOrDefault(tab => Ribbon.GetCommandId(tab) == tabId
                    && RibbonCustomizePage.IsCustomizableTab(tab));
                if (tab is null) continue;
                var available = Ribbon.SimplifiedSources(tab, true);
                ribbon.SetSimplifiedChoices(tab, saved.Commands.Select(command =>
                    (command, source: available.FirstOrDefault(entry => command.SourceId is { Length: > 0 }
                        && Ribbon.GetCommandId(entry.Control) == command.SourceId
                        && (simplified.Version == 1 || command.GroupId is null || (command.GroupId is { Length: > 0 } && Ribbon.GetCommandId(entry.Group) == command.GroupId)))))
                    .Where(pair => pair.source is not null)
                    .Select(pair => new SimplifiedCommandChoice(pair.source!.Control, pair.command.Size, pair.source.Group)), false);
            }
            ribbon.NotifySimplifiedCustomizationChanged();
        }
        else if (retainedSelections is { Count: > 0 })
        {
            ribbon.ResetSimplifiedOverrides();
            foreach (var saved in retainedSelections)
            {
                var tab = ribbon.Tabs.Contains(saved.Key) ? saved.Key : ribbon.Tabs.FirstOrDefault(candidate =>
                    Ribbon.GetCommandId(saved.Key) is { Length: > 0 } id && Ribbon.GetCommandId(candidate) == id && RibbonCustomizePage.IsCustomizableTab(candidate));
                if (tab is null) continue;
                var available = Ribbon.SimplifiedSources(tab, true);
                var choices = new List<SimplifiedCommandChoice>();
                foreach (var choice in saved.Value)
                {
                    var groupId = choice.Group is null ? null : Ribbon.GetCommandId(choice.Group);
                    var source = available.FirstOrDefault(entry => Ribbon.SameSimplifiedCommand(entry.Control, choice.Source)
                        && (choice.Group is null || entry.Group == choice.Group || (groupId is { Length: > 0 } && Ribbon.GetCommandId(entry.Group) == groupId)));
                    if (source is not null) choices.Add(new SimplifiedCommandChoice(source.Control, choice.Size, source.Group));
                }
                ribbon.SetSimplifiedChoices(tab, choices, false);
            }
            ribbon.NotifySimplifiedCustomizationChanged();
        }
    }

    private static void ReconcileGroups(
        Ribbon ribbon,
        RibbonTab tab,
        TabDto tabDto,
        Dictionary<string, FrameworkElement> sources,
        Dictionary<string, ImageSource> iconById)
    {
        var builtInGroups = new Dictionary<string, RibbonGroup>();
        foreach (RibbonGroup group in tab.Groups)
        {
            if (!Ribbon.GetIsCustom(group) && Ribbon.GetCommandId(group) is { } gid)
            {
                builtInGroups.TryAdd(gid, group);
            }
        }

        var desiredGroups = new List<RibbonGroup>();
        foreach (GroupDto groupDto in tabDto.Groups)
        {
            RibbonGroup? group;
            if (groupDto.IsCustom)
            {
                group = new RibbonGroup
                {
                    Header = groupDto.Header ?? RibbonLocalization.GetString(RibbonString.NewGroup),
                };
                Ribbon.SetIsCustom(group, true);
                if (groupDto.Id is not null)
                {
                    Ribbon.SetCommandId(group, groupDto.Id);
                }

                group.Layout = groupDto.Layout == RibbonGroupLayout.Default
                    ? RibbonGroupLayout.Stacked
                    : groupDto.Layout;

                if (groupDto.IconCommandId is not null && iconById.TryGetValue(groupDto.IconCommandId, out ImageSource? icon))
                {
                    group.Icon = icon;
                }

                foreach (CommandDto commandDto in groupDto.Commands ?? new List<CommandDto>())
                {
                    if (commandDto.SourceId is null || !sources.TryGetValue(commandDto.SourceId, out FrameworkElement? source)
                        || source is RibbonGroup)
                    {
                        continue;
                    }

                    FrameworkElement proxy = ribbon.CreateCommandProxy(source, commandDto.Size);
                    if (commandDto.Header is not null)
                    {
                        SetHeader(proxy, commandDto.Header);
                    }

                    group.Items.Add(proxy);
                }
            }
            else if (groupDto.Id is not null && builtInGroups.TryGetValue(groupDto.Id, out group))
            {
                if (groupDto.Header is not null)
                {
                    group.Header = groupDto.Header;
                }
            }
            else
            {
                continue;
            }

            desiredGroups.Add(group);
        }

        var extraGroups = tab.Groups.Where(g => !desiredGroups.Contains(g)).ToList();
        tab.Groups.Clear();
        foreach (RibbonGroup group in desiredGroups)
        {
            tab.Groups.Add(group);
        }

        foreach (RibbonGroup group in extraGroups)
        {
            tab.Groups.Add(group);
        }
    }

    // ---- Helpers -----------------------------------------------------------------

    /// <summary>
    /// Walks the ribbon once and builds the identity maps every command persists through:
    /// <list type="bullet">
    /// <item><paramref name="byId"/>: id → live control, registered under BOTH the app's explicit
    /// <see cref="Ribbon.CommandIdProperty"/> (when set) AND an auto-derived path id
    /// (<c>auto:tab/group/caption#index</c>) — so a saved proxy resolves whichever form it used;</item>
    /// <item><paramref name="idOf"/>: control → the id to serialize (explicit preferred, else auto);</item>
    /// <item><paramref name="iconById"/>: id → icon, so a custom group's icon (harvested from a
    /// command's icon) round-trips by that command's id.</item>
    /// </list>
    /// The auto id makes tagging OPTIONAL: an app need not assign a CommandId to every command for
    /// it to be addable to a custom group and survive a restart. Explicit ids are still preferred
    /// (they're stable across built-in reorders/renames); the auto id is the fallback. Proxies are
    /// excluded by the catalog, so only real controls get ids, and the per-group index is stable
    /// because custom groups (all-proxy) contribute no controls.
    /// </summary>
    internal static void BuildIdentity(
        Ribbon ribbon,
        out Dictionary<string, FrameworkElement> byId,
        out Dictionary<FrameworkElement, string> idOf,
        out Dictionary<string, ImageSource> iconById)
    {
        byId = new Dictionary<string, FrameworkElement>();
        idOf = new Dictionary<FrameworkElement, string>();
        iconById = new Dictionary<string, ImageSource>();
        iconById.Add(RibbonCustomizePage.DefaultGroupIconKey, RibbonCommandCatalog.DefaultGroupIcon(ribbon));

        foreach (RibbonTab tab in ribbon.Tabs)
        {
            string tabKey = Ribbon.GetCommandId(tab) ?? tab.Header?.ToString() ?? "tab";
            var groupOccurrences = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (RibbonGroup group in tab.Groups)
            {
                string groupKey = Ribbon.GetCommandId(group) ?? group.Header?.ToString() ?? "group";
                groupOccurrences.TryGetValue(groupKey, out int groupOrdinal);
                groupOccurrences[groupKey] = groupOrdinal + 1;
                string groupAutoId = $"auto:group:{tabKey}/{groupKey}#{groupOrdinal}";
                string? groupId = Ribbon.GetCommandId(group);
                idOf.TryAdd(group, groupId ?? groupAutoId);
                byId.TryAdd(groupAutoId, group);
                if (groupId is not null) byId.TryAdd(groupId, group);
                // A custom group usually borrows one of the catalog's command/group icons. Do
                // not register the custom group's own id for that image: FindIconId would then
                // persist a self-reference that cannot exist yet when the group is rebuilt.
                if (!Ribbon.GetIsCustom(group)
                    && Ribbon.GetCommandId(group) is { } gid
                    && group.Icon is { } gi)
                {
                    iconById.TryAdd(gid, gi);
                }

                int index = 0;
                int comboIndex = 0;
                int galleryIndex = 0;
                int optionIndex = 0;
                foreach (FrameworkElement control in RibbonCommandCatalog.CollectControls(group))
                {
                    string? explicitId = Ribbon.GetCommandId(control);
                    RibbonCommandEntry described = RibbonCommandCatalog.Describe(control);
                    // Keep new command types from shifting existing persisted ids.
                    string autoId = control switch
                    {
                        RibbonComboBox => $"auto:combo:{tabKey}/{groupKey}/{described.DisplayName}#{comboIndex++}",
                        RibbonGallery => $"auto:gallery:{tabKey}/{groupKey}/{described.DisplayName}#{galleryIndex++}",
                        RibbonCheckBox or RibbonRadioButton => $"auto:option:{tabKey}/{groupKey}/{described.DisplayName}#{optionIndex++}",
                        _ => $"auto:{tabKey}/{groupKey}/{described.DisplayName}#{index++}",
                    };

                    idOf.TryAdd(control, explicitId ?? autoId);
                    if (explicitId is not null)
                    {
                        byId.TryAdd(explicitId, control);
                    }

                    byId.TryAdd(autoId, control);

                    if (described.Icon is { } ci)
                    {
                        if (explicitId is not null)
                        {
                            iconById.TryAdd(explicitId, ci);
                        }

                        iconById.TryAdd(autoId, ci);
                    }
                }
            }
        }

        // Removed QAT-only commands still resolve for custom-group proxies and Reset.
        // Explicit ids keep this independent of QAT order and the localized caption.
        foreach (FrameworkElement control in ribbon.DeclaredQuickAccessCommands)
        {
            if (Ribbon.GetCommandId(control) is not { } id)
            {
                continue;
            }

            byId.TryAdd(id, control);
            idOf.TryAdd(control, id);
            if (RibbonCommandCatalog.Describe(control).Icon is { } icon)
            {
                iconById.TryAdd(id, icon);
            }
        }
    }

    internal static string? FindIconId(ImageSource? icon, Dictionary<string, ImageSource> iconById)
    {
        if (icon is null)
        {
            return null;
        }

        foreach (KeyValuePair<string, ImageSource> pair in iconById)
        {
            if (ReferenceEquals(pair.Value, icon))
            {
                return pair.Key;
            }
        }

        return null;
    }

    private static string? HeaderOf(FrameworkElement element) => element switch
    {
        RibbonButton b => b.Header,
        RibbonToggleButton t => t.Header,
        RibbonDropDownButton d => d.Header,
        _ => null,
    };

    private static RibbonControlSize SizeOf(FrameworkElement element) => element switch
    {
        RibbonButton b => b.Size,
        RibbonToggleButton t => t.Size,
        RibbonDropDownButton d => d.Size,
        _ => RibbonControlSize.Medium,
    };

    private static void SetHeader(FrameworkElement element, string header)
    {
        switch (element)
        {
            case RibbonButton b:
                b.Header = header;
                break;
            case RibbonToggleButton t:
                t.Header = header;
                break;
            case RibbonDropDownButton d:
                d.Header = header;
                break;
        }
    }

    // ---- DTOs --------------------------------------------------------------------

    internal sealed class RibbonLayoutDto
    {
        public List<TabDto> Tabs { get; set; } = new();

        public List<QatDto> QuickAccess { get; set; } = new();

        /// <summary>The QAT placement (title bar / above / below). Null in older files → left as-is.</summary>
        public RibbonQuickAccessPosition? QuickAccessPosition { get; set; }

        public bool? IsQuickAccessVisible { get; set; }

        public SimplifiedDto? Simplified { get; set; }
    }

    internal sealed class SimplifiedDto
    {
        public int Version { get; set; } = 2;
        public List<SimplifiedTabDto> Tabs { get; set; } = new();
    }

    internal sealed class SimplifiedTabDto
    {
        public string? TabId { get; set; }
        public List<SimplifiedCommandDto> Commands { get; set; } = new();
    }

    internal sealed class SimplifiedCommandDto
    {
        public string? SourceId { get; set; }
        public string? GroupId { get; set; }
        public RibbonControlSize Size { get; set; } = RibbonControlSize.Medium;
    }

    internal sealed class TabDto
    {
        public string? Id { get; set; }

        public bool IsCustom { get; set; }

        public string? Header { get; set; }

        public bool Visible { get; set; } = true;

        public List<GroupDto> Groups { get; set; } = new();
    }

    internal sealed class GroupDto
    {
        public string? Id { get; set; }

        public bool IsCustom { get; set; }

        public string? Header { get; set; }

        public string? IconCommandId { get; set; }

        public RibbonGroupLayout Layout { get; set; }

        public List<CommandDto>? Commands { get; set; }
    }

    internal sealed class CommandDto
    {
        public string? SourceId { get; set; }

        public string? Header { get; set; }

        public RibbonControlSize Size { get; set; }
    }

    internal sealed class QatDto
    {
        public string? Ref { get; set; }
    }
}
