using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using Microsoft.DotNet.DesignTools.Client;
using RibbonKit.WinForms.Design.Protocol;

namespace RibbonKit.WinForms.Design.Client;

internal sealed class RibbonMergeSourceEditor : UITypeEditor
{
    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context) => UITypeEditorEditStyle.Modal;

    public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
    {
        if (context?.Instance is not { } source || provider is null) return value;
        var client = provider.GetRequiredService<IDesignToolsClient>();
        var session = provider.GetRequiredService<DesignerSession>();
        var sender = client.Protocol.GetEndpoint<RibbonMergeSourceEndpoint>().GetSender(client);
        var response = sender.SendRequest(new RibbonMergeSourceRequest(session.Id, source));
        if (response.Error.Length != 0)
        {
            MessageBox.Show(response.Error, "Edit Merge Source", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return value;
        }
        using var dialog = new RibbonMergeSourceDialog(RibbonMergeSourceSnapshot.Deserialize(response.Snapshot),
            context.PropertyDescriptor?.Name == "Groups",
            draft =>
            {
                var result = sender.SendRequest(new RibbonMergeSourceRequest(session.Id, source, draft.Serialize()));
                return result.Error.Length == 0 ? null : result.Error;
            },
            draft =>
            {
                var result = sender.SendRequest(new RibbonMergeSourceRequest(session.Id, source, draft.Serialize(), preview: true));
                if (result.Error.Length != 0) throw new InvalidOperationException(result.Error);
                return result.Snapshot;
            });
        if (provider.GetRequiredService<IWindowsFormsEditorService>().ShowDialog(dialog) == DialogResult.OK
            && dialog.AcceptedComponentId is { Length: > 0 } componentId)
        {
            bool editDefaultEvent = dialog.EditDefaultEventRequested;
            void SelectAccepted()
            {
                try
                {
                    var result = sender.SendRequest(new RibbonMergeSourceRequest(session.Id, source,
                        componentId: componentId, editDefaultEvent: editDefaultEvent));
                    if (result.Error.Length != 0)
                        MessageBox.Show(result.Error, "Edit Merge Source", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message, "Edit Merge Source", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            // Let VS finish restoring the editor's property owner before selecting the command.
            if (SynchronizationContext.Current is { } ui) ui.Post(_ => SelectAccepted(), null);
            else SelectAccepted();
        }
        return value;
    }
}
