using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text;
using RibbonKit.WinForms.Design.Protocol;

namespace RibbonKit.WinForms.Design;

internal static class RibbonMergeSourceCommitter
{
    private const string ContributionKind = "Contribution";
    private static readonly string[] ContributionProperties = ["Id", "Visible", "Enabled", "TargetTabId", "Order", "PreviewTabLabel"];

    internal static void SiteOwnedGroup(RibbonGroupContribution contribution)
    {
        if (contribution.Group.Site is null && contribution.Site?.GetService(typeof(INestedContainer)) is INestedContainer nested)
            nested.Add(contribution.Group, nameof(contribution.Group));
    }

    internal static RibbonMergeSourceSnapshot Read(RibbonMergeSource source, IDesignerHost host, bool artwork = false)
    {
        var elements = Models(source);
        var retained = elements.Values.ToHashSet();
        var used = host.Container.Components.Cast<IComponent>().Select(component => component.Site?.Name ?? "")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var snapshot = new RibbonMergeSourceSnapshot
        {
            RightToLeft = host.RootComponent is Control { RightToLeft: RightToLeft.Yes },
            ReservedNames = host.Container.Components.Cast<IComponent>().Where(component => component is not RibbonElement element || !retained.Contains(element))
                .Select(component => component.Site?.Name ?? "").Where(name => name.Length != 0).ToList()
        };
        foreach (var tab in source.Tabs) snapshot.Tabs.Add(Map(tab));
        foreach (var contribution in source.Groups) snapshot.Contributions.Add(Map(contribution));
        snapshot.Revision = Fingerprint(snapshot, source.Id);
        if (artwork)
            snapshot.ComboBaselines = RibbonBackstageSnapshot.FromJson<List<RibbonDesignNode>>(
                RibbonBackstageSnapshot.Json(snapshot.Nodes.Where(node => node.Kind == "ComboBox").ToList()));
        if ((host.GetService(typeof(ISelectionService)) as ISelectionService)?.PrimarySelection is RibbonElement selected)
            snapshot.SelectionKey = elements.FirstOrDefault(pair => ReferenceEquals(pair.Value, selected)).Key ?? "";

        foreach (var (kind, type) in RibbonDesignCommitter.Kinds.Where(pair => !RibbonDesignSnapshot.IsQuickAccessReference(pair.Key))
            .Append(new KeyValuePair<string, Type>(ContributionKind, typeof(RibbonGroupContribution))))
        {
            using var element = (RibbonElement)Activator.CreateInstance(type)!;
            snapshot.Templates.Add(new() { Kind = kind, Properties = Properties(element) });
            if (element is RibbonItem && TypeDescriptor.GetDefaultEvent(element) is { IsBrowsable: true } defaultEvent)
                snapshot.DefaultEvents.Add(kind, defaultEvent.Name);
        }
        return snapshot;

        RibbonDesignNode Map(RibbonElement element)
        {
            string key = Key(element);
            bool owned = element.Parent is RibbonGroupContribution;
            var result = new RibbonDesignNode
            {
                Key = key, Kind = element is RibbonGroupContribution ? ContributionKind : RibbonDesignCommitter.Kind(element),
                ComponentName = owned ? "" : element.Site?.Name ?? RibbonDesignCommitter.UniqueName(element.GetType().Name, used),
                Properties = Properties(element), Icon = RibbonDesignCommitter.ReadIcon(element),
                Choices = element is RibbonComboBoxItem combo ? combo.Items.ToList() : [],
                Children = Children(element).Select(Map).ToList()
            };
            if (artwork && element is RibbonItem item)
            {
                SaveImage(item.Image, snapshot.Images, key);
                SaveImage(item.LargeImage, snapshot.LargeImages, key);
            }
            return result;
        }
    }

    internal static void SelectComponent(RibbonMergeSource source, IDesignerHost host, string id, bool editDefaultEvent)
    {
        var component = source.Tree().FirstOrDefault(element => element.Id == id && element.Site is not null);
        if (component is null)
        {
            if (editDefaultEvent) throw new InvalidOperationException("The selected component is no longer available in this merge source.");
            return;
        }
        var selection = (ISelectionService?)host.GetService(typeof(ISelectionService))
            ?? throw new InvalidOperationException("The designer selection service is unavailable.");
        selection.SetSelectedComponents(new[] { component }, SelectionTypes.Replace);
        if (!editDefaultEvent) return;
        if (component is not RibbonItem || TypeDescriptor.GetDefaultEvent(component) is not { IsBrowsable: true }
            || host.GetDesigner(component) is not { } designer)
            throw new InvalidOperationException("The default event editor is unavailable. Use Events in Visual Studio Properties for the selected component.");
        designer.DoDefaultAction();
    }

    private static void SaveImage(Image? image, Dictionary<string, string> images, string key)
    {
        if (image is null) return;
        using var stream = new MemoryStream();
        image.Save(stream, ImageFormat.Png);
        images.Add(key, Convert.ToBase64String(stream.ToArray()));
    }

    private static List<RibbonDesignProperty> Properties(RibbonElement element)
    {
        if (element is not RibbonGroupContribution)
            return RibbonDesignCommitter.Properties(element).Where(property =>
                property.Name is not ("ContentType" or "InRibbonPresenterType" or "DropDownPresenterType")).ToList();
        return ContributionProperties.Select(name =>
        {
            var descriptor = TypeDescriptor.GetProperties(element)[name]!;
            return new RibbonDesignProperty
            {
                Name = name, Category = name is "TargetTabId" or "PreviewTabLabel" or "Order" ? "Merge target" : descriptor.Category,
                Type = descriptor.PropertyType.Name, Description = name == "TargetTabId" ? "Exact stable ID of the host tab." : descriptor.Description,
                Value = descriptor.Converter.ConvertToInvariantString(descriptor.GetValue(element)) ?? ""
            };
        }).ToList();
    }

    private static IEnumerable<RibbonElement> Children(RibbonElement element) =>
        element is RibbonGroupContribution contribution ? [contribution.Group] : RibbonDesignCommitter.ChildElements(element);
    private static string Key(RibbonElement element) => element.Parent is RibbonGroupContribution owner
        ? "group:" + RibbonDesignCommitter.Key(owner) : RibbonDesignCommitter.Key(element);
    private static Dictionary<string, RibbonElement> Models(RibbonMergeSource source)
    {
        IEnumerable<RibbonElement> Walk(RibbonElement element) => Children(element).SelectMany(Walk).Prepend(element);
        return source.Tabs.Cast<RibbonElement>().Concat(source.Groups).SelectMany(Walk).ToDictionary(Key, StringComparer.Ordinal);
    }
    private static string Fingerprint(RibbonMergeSourceSnapshot snapshot, string sourceId) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sourceId + RibbonBackstageSnapshot.Json(snapshot.Tabs)
            + RibbonBackstageSnapshot.Json(snapshot.Contributions))));

    private static void Validate(RibbonMergeSource source, RibbonMergeSourceSnapshot before, RibbonMergeSourceSnapshot draft)
    {
        if (before.Revision != draft.Revision)
            throw new ArgumentException("The merge source changed while the editor was open. Cancel and reopen Edit Merge Source.");
        var originals = before.Nodes.ToDictionary(node => node.Key, StringComparer.Ordinal);
        var existingOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        void RecordOwners(IEnumerable<RibbonDesignNode> nodes, string parent)
        {
            foreach (var node in nodes) { existingOwners.Add(node.Key, parent); RecordOwners(node.Children, node.Key); }
        }
        RecordOwners(before.Tabs, "Tabs");
        RecordOwners(before.Contributions, "Groups");
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var ids = new HashSet<string>(StringComparer.Ordinal) { source.Id };
        var names = before.ReservedNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Check(draft.Tabs, ["Tab"], "Tabs");
        Check(draft.Contributions, [ContributionKind], "Groups");

        void Check(IEnumerable<RibbonDesignNode> nodes, string[] kinds, string parent)
        {
            foreach (var node in nodes)
            {
                if (!kinds.Contains(node.Kind) || string.IsNullOrWhiteSpace(node.Key) || !keys.Add(node.Key))
                    throw new ArgumentException("Invalid item or duplicate item in the merge source structure.");
                bool ownedGroup = node.Kind == "Group" && parent != "Tabs" && draft.Contributions.Any(row => row.Key == parent);
                if (originals.TryGetValue(node.Key, out var original))
                {
                    if (original.Kind != node.Kind || existingOwners[node.Key] != parent)
                        throw new ArgumentException("Existing items must keep their type and owner.");
                }
                else if (!node.Key.StartsWith("new:", StringComparison.Ordinal))
                    throw new ArgumentException("Invalid new item identity.");
                if (ownedGroup ? node.ComponentName.Length != 0 : string.IsNullOrWhiteSpace(node.ComponentName) || !names.Add(node.ComponentName))
                    throw new ArgumentException("Each component needs a unique component name.");
                var template = before.Templates.Single(item => item.Kind == node.Kind);
                if (node.Properties.Count != template.Properties.Count
                    || !template.Properties.Select(property => property.Name).ToHashSet(StringComparer.Ordinal)
                        .SetEquals(node.Properties.Select(property => property.Name)))
                    throw new ArgumentException("Unsupported or incomplete properties for " + node.Kind + ".");
                string id = Value(node, "Id");
                if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                    throw new ArgumentException("Each declaration needs a unique, nonempty Id.");
                if (node.SourceKey.Length != 0 || node.Kind != "ComboBox" && node.Choices.Count > 0)
                    throw new ArgumentException("Invalid command data.");
                if (node.Icon.Kind is not ("None" or "Svg" or "Custom")
                    || node.Icon.Kind == "Custom" && (original is null || !RibbonDesignCommitter.SameIcon(original.Icon, node.Icon))
                    || node.Icon.Kind != "None" && node.Kind is ("Tab" or ContributionKind))
                    throw new ArgumentException("Unsupported icon for " + node.Kind + ".");
                if (node.Kind == ContributionKind && node.Children.Count != 1)
                    throw new ArgumentException("A contribution owns exactly one group.");
                if (node.Children.Count(child => child.Kind == "DialogLauncher") > 1)
                    throw new ArgumentException("A group can have only one dialog launcher.");
                Check(node.Children, node.Kind == ContributionKind ? ["Group"] : RibbonDesignSnapshot.ChildKinds(node.Kind), node.Key);
            }
        }
    }

    internal static bool Apply(RibbonMergeSource source, IDesignerHost host, RibbonMergeSourceSnapshot draft)
    {
        var before = Read(source, host);
        Validate(source, before, draft);
        if (Fingerprint(draft, source.Id) == before.Revision) return false;
        var existing = Models(source);
        var originals = before.Nodes.ToDictionary(node => node.Key, StringComparer.Ordinal);
        var owners = draft.Contributions.ToDictionary(node => node.Children.Single().Key, StringComparer.Ordinal);
        var nodes = draft.Nodes.ToArray();
        var names = new RibbonComponentNames(host, nodes.Where(node => !owners.ContainsKey(node.Key))
            .Select(node => ((IComponent?)existing.GetValueOrDefault(node.Key), node.ComponentName)));
        var icons = new Dictionary<string, RibbonSvgIcon>();
        foreach (var node in nodes.Where(node => node.Icon.Kind == "Svg"))
            if (!originals.TryGetValue(node.Key, out var original) || !RibbonDesignCommitter.SameIcon(original.Icon, node.Icon))
                icons.Add(node.Key, new RibbonSvgIcon(node.Icon.Source, node.Icon.UseForegroundColor));
        foreach (var node in draft.Tabs.Concat(draft.Contributions.Select(row => row.Children.Single())))
        { using var probe = RibbonDesignCommitter.BuildProbe(node, originals, before.Templates); }
        foreach (var contribution in draft.Contributions)
        {
            using var probe = new RibbonGroupContribution();
            foreach (var property in contribution.Properties)
            {
                var descriptor = TypeDescriptor.GetProperties(probe)[property.Name]!;
                descriptor.SetValue(probe, RibbonDesignCommitter.ConvertValue(descriptor, property.Value));
            }
        }

        var changes = (IComponentChangeService?)host.GetService(typeof(IComponentChangeService))
            ?? throw new InvalidOperationException("The designer change service is unavailable.");
        using var transaction = host.CreateTransaction("Edit Merge Source");
        var target = new Dictionary<string, RibbonElement>(existing, StringComparer.Ordinal);
        try
        {
            foreach (var node in nodes)
            {
                if (owners.TryGetValue(node.Key, out var owner))
                {
                    var contribution = (RibbonGroupContribution)target[owner.Key];
                    SiteOwnedGroup(contribution);
                    target[node.Key] = contribution.Group;
                }
                else if (!target.ContainsKey(node.Key))
                    target.Add(node.Key, (RibbonElement)host.CreateComponent(node.Kind == ContributionKind
                        ? typeof(RibbonGroupContribution) : RibbonDesignCommitter.Kinds[node.Kind], node.ComponentName));
                else if (target[node.Key].Site is null)
                    host.Container.Add(target[node.Key], node.ComponentName);
            }

            var collections = new List<(RibbonElement Owner, string Property, IList Items, List<RibbonDesignNode> Rows)>
            {
                (source, nameof(source.Tabs), source.Tabs, draft.Tabs),
                (source, nameof(source.Groups), source.Groups, draft.Contributions)
            };
            var rowsByKey = nodes.ToDictionary(node => node.Key, StringComparer.Ordinal);
            foreach (var node in nodes)
            {
                var element = target[node.Key];
                if (RibbonDesignCommitter.Collection(element) is { } items)
                    collections.Add((element, RibbonDesignCommitter.CollectionName(element), items, node.Children.Where(child => child.Kind != "DialogLauncher").ToList()));
            }
            var modified = collections.Where(collection => !collection.Items.Cast<RibbonElement>()
                .SequenceEqual(collection.Rows.Select(row => target[row.Key]))).ToArray();
            foreach (var (owner, property, _, _) in modified)
                changes.OnComponentChanging(owner, TypeDescriptor.GetProperties(owner)[property]!);
            var attachLaunchers = RibbonDesignCommitter.StageDialogLaunchers(target, nodes, changes);
            foreach (var (_, _, items, rows) in modified)
            {
                var remaining = rows.Select(row => target[row.Key]).ToHashSet();
                for (int i = items.Count - 1; i >= 0; i--)
                    if (!remaining.Contains((RibbonElement)items[i]!)) items.RemoveAt(i);
            }

            // Move IDs out of the way first if an authored edit exchanges identities.
            var desiredIds = nodes.Select(node => Value(node, "Id")).ToHashSet(StringComparer.Ordinal);
            foreach (var node in nodes)
            {
                var element = target[node.Key];
                if (element.Id != Value(node, "Id") && desiredIds.Contains(element.Id))
                    Set(element, TypeDescriptor.GetProperties(element)[nameof(element.Id)]!, "rk:" + Guid.NewGuid().ToString("N"));
            }
            foreach (var node in nodes)
            {
                var element = target[node.Key];
                originals.TryGetValue(node.Key, out var original);
                if (node.Kind is not ("Tab" or ContributionKind)
                    && !RibbonDesignCommitter.SameIcon(original?.Icon ?? new RibbonDesignIcon(), node.Icon))
                    Set(element, TypeDescriptor.GetProperties(element)["Icon"]!, icons.GetValueOrDefault(node.Key));
                bool choicesChanged = element is RibbonComboBoxItem combo && !combo.Items.SequenceEqual(node.Choices);
                if (choicesChanged && element is RibbonComboBoxItem choice)
                {
                    var descriptor = TypeDescriptor.GetProperties(choice)[nameof(choice.Items)]!;
                    changes.OnComponentChanging(choice, descriptor);
                    choice.Items.Clear();
                    choice.Items.AddRange(node.Choices.ToArray());
                    changes.OnComponentChanged(choice, descriptor, null, null);
                }
                foreach (var property in node.Properties)
                {
                    if (element is RibbonComboBoxItem && property.Name is "Value" or "SelectedIndex") continue;
                    if (original is not null && Value(original, property.Name) == property.Value) continue;
                    ApplyProperty(element, property);
                }
                if (element is RibbonComboBoxItem selection && RibbonDesignCommitter.SelectionProperty(selection, node,
                    original ?? before.Templates.Single(template => template.Kind == node.Kind), choicesChanged) is { } selected)
                    ApplyProperty(element, selected);
            }
            foreach (var (owner, property, items, rows) in modified)
            {
                for (int index = 0; index < rows.Count; index++)
                {
                    var item = target[rows[index].Key];
                    if (index < items.Count && ReferenceEquals(item, items[index])) continue;
                    int previous = items.IndexOf(item);
                    if (previous >= 0) items.RemoveAt(previous);
                    items.Insert(index, item);
                }
                changes.OnComponentChanged(owner, TypeDescriptor.GetProperties(owner)[property]!, null, null);
            }
            attachLaunchers();
            DestroyDeleted(existing.Where(pair => !rowsByKey.ContainsKey(pair.Key)).Select(pair => pair.Value), host, changes);
            names.Apply(changes);
            transaction.Commit();
            return true;
        }
        catch { transaction.Cancel(); throw; }

        void ApplyProperty(RibbonElement element, RibbonDesignProperty property)
        {
            var descriptor = element is RibbonGroupContribution ? TypeDescriptor.GetProperties(element)[property.Name]!
                : RibbonDesignCommitter.CheckedProperty(element, property.Name);
            Set(element, descriptor, RibbonDesignCommitter.ConvertValue(descriptor, property.Value));
        }
        void Set(RibbonElement element, PropertyDescriptor descriptor, object? value)
        {
            object? old = descriptor.GetValue(element);
            if (Equals(old, value)) return;
            changes.OnComponentChanging(element, descriptor);
            descriptor.SetValue(element, value);
            changes.OnComponentChanged(element, descriptor, old, value);
        }
    }

    private static void DestroyDeleted(IEnumerable<RibbonElement> deleted, IDesignerHost host, IComponentChangeService changes)
    {
        RibbonElement? removing = null;
        ComponentEventHandler snapshotTaken = (_, args) =>
        {
            if (removing is { } owner && ReferenceEquals(args.Component, owner)) DetachItems(owner);
        };
        changes.ComponentRemoving += snapshotTaken;
        try
        {
            foreach (var element in deleted)
            {
                if (element.Parent is RibbonGroupContribution || element.IsDisposed) continue;
                if (ReferenceEquals(element.Site?.Container, host.Container))
                {
                    // Undo serializes the owner's complete subtree at ComponentRemoving.
                    // Release the child components after that snapshot so the host can
                    // record their removal separately and recreate them before the owner.
                    removing = element;
                    host.DestroyComponent(element);
                    removing = null;
                }
                else
                {
                    DetachItems(element);
                    element.Dispose();
                }
            }
        }
        finally { changes.ComponentRemoving -= snapshotTaken; }

        static void DetachItems(RibbonElement element)
        {
            var owner = element is RibbonGroupContribution contribution ? contribution.Group : element;
            RibbonDesignCommitter.Collection(owner)?.Clear();
        }
    }

    internal static string Value(RibbonDesignNode node, string name) => node.Properties.Single(property => property.Name == name).Value;
}
