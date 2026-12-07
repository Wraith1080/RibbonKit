using System.Drawing.Imaging;
using System.Globalization;
using RibbonKit.WinForms.Design.Protocol;
using PreviewRibbon = RibbonKit.WinForms.Design.RibbonThemePreviewRenderer.PreviewRibbon;

namespace RibbonKit.WinForms.Design;

internal static class RibbonMergeSourcePreviewRenderer
{
    internal static string Render(RibbonMergeSourceSnapshot draft)
    {
        var artwork = new List<Image>();
        try
        {
            using var probe = Build(draft, artwork);
            using var pixels = new Bitmap(probe.Width, probe.Height, PixelFormat.Format24bppRgb);
            pixels.SetResolution(probe.DeviceDpi, probe.DeviceDpi);
            RibbonThemePreviewRenderer.PaintBitmap(pixels, probe.Theme.Background, probe.PaintPreview);
            using var stream = new MemoryStream();
            pixels.Save(stream, ImageFormat.Png);
            return Convert.ToBase64String(stream.ToArray());
        }
        finally { foreach (var image in artwork) image.Dispose(); }
    }

    internal static PreviewRibbon Build(RibbonMergeSourceSnapshot draft, List<Image> artwork)
    {
        var probe = new PreviewRibbon
        {
            Width = Math.Clamp(draft.PreviewWidth, 320, 2000),
            RightToLeft = draft.RightToLeft ? RightToLeft.Yes : RightToLeft.No,
            AnimationLevel = RibbonAnimationLevel.None,
            LayoutMode = draft.PreviewSimplified ? RibbonLayoutMode.Simplified : RibbonLayoutMode.Classic,
            QuickAccessVisible = false
        };
        try
        {
            probe.FileMenu.Visible = false;
            var originals = draft.ComboBaselines.ToDictionary(node => node.Key, StringComparer.Ordinal);
            RibbonTab? selected = null;
            foreach (var row in draft.Tabs)
            {
                var tab = (RibbonTab)BuildModel(row);
                probe.Tabs.Add(tab);
                if (ContainsSelection(row)) selected = tab;
            }
            var usedIds = draft.Nodes.Select(node => RibbonMergeSourceCommitter.Value(node, "Id")).ToHashSet(StringComparer.Ordinal);
            foreach (var target in draft.Contributions.GroupBy(RibbonMergeSourceSnapshot.TargetKey, StringComparer.Ordinal))
            {
                string label = target.Select(RibbonMergeSourceSnapshot.Label).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
                    ?? target.Key;
                var tab = new RibbonTab { Text = target.Key.Length == 0 ? "Unassigned" : label };
                while (!usedIds.Add(tab.Id)) tab.Id = "rk:" + Guid.NewGuid().ToString("N");
                probe.Tabs.Add(tab);
                foreach (var row in target.OrderBy(row => int.Parse(RibbonMergeSourceCommitter.Value(row, "Order"), CultureInfo.InvariantCulture)))
                {
                    var group = (RibbonGroup)BuildModel(row.Children.Single());
                    group.Visible &= bool.Parse(RibbonMergeSourceCommitter.Value(row, "Visible"));
                    group.Enabled &= bool.Parse(RibbonMergeSourceCommitter.Value(row, "Enabled"));
                    tab.Groups.Add(group);
                    if (ContainsSelection(row)) selected = tab;
                }
            }
            probe.SetDesignPreviewTab(selected ?? probe.Tabs.FirstOrDefault(tab => tab.Visible) ?? probe.Tabs.FirstOrDefault());
            return probe;

            bool ContainsSelection(RibbonDesignNode row) =>
                RibbonDesignSnapshot.Flatten([row]).Any(node => node.Key == draft.SelectionKey);
            RibbonElement BuildModel(RibbonDesignNode row)
            {
                var model = RibbonDesignCommitter.BuildProbe(row, originals, draft.Templates);
                try { CopyArtwork(model, row); return model; }
                catch { model.Dispose(); throw; }
            }
            void CopyArtwork(RibbonElement model, RibbonDesignNode row)
            {
                var icon = row.Icon.Kind == "Svg" ? new RibbonSvgIcon(row.Icon.Source, row.Icon.UseForegroundColor) : null;
                if (model is RibbonGroup group) group.Icon = icon;
                if (model is RibbonItem item)
                {
                    item.Icon = icon;
                    item.Image = ReadImage(draft.Images, row.Key);
                    item.LargeImage = ReadImage(draft.LargeImages, row.Key);
                }
                foreach (var (child, node) in RibbonDesignCommitter.ChildElements(model).Zip(row.Children.OrderBy(node => node.Kind == "DialogLauncher")))
                    CopyArtwork(child, node);
            }
            Image? ReadImage(Dictionary<string, string> values, string key)
            {
                if (!values.TryGetValue(key, out var encoded)) return null;
                using var stream = new MemoryStream(Convert.FromBase64String(encoded));
                using var source = Image.FromStream(stream);
                var image = new Bitmap(source);
                artwork.Add(image);
                return image;
            }
        }
        catch { probe.Dispose(); throw; }
    }
}
