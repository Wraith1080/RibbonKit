using Microsoft.DotNet.DesignTools.Protocol.Endpoints;
using RibbonKit.WinForms.Design.Protocol;

namespace RibbonKit.WinForms.Design;

[ExportRequestHandler(RibbonMergeSourceEndpoint.EndpointName)]
internal sealed class RibbonMergeSourceHandler : RequestHandler<RibbonMergeSourceRequest, RibbonMergeSourceResponse>
{
    public override RibbonMergeSourceResponse HandleRequest(RibbonMergeSourceRequest request)
    {
        try
        {
            if (request.Source is not RibbonMergeSource source) return new(error: "Select a RibbonMergeSource.");
            var host = GetDesignerHost(request.SessionId) ?? throw new InvalidOperationException("A designer session is required.");
            if (request.ComponentId.Length != 0)
            {
                RibbonMergeSourceCommitter.SelectComponent(source, host, request.ComponentId, request.EditDefaultEvent);
                return new();
            }
            if (request.Draft.Length == 0) return new(RibbonMergeSourceCommitter.Read(source, host, artwork: true).Serialize());
            var draft = RibbonMergeSourceSnapshot.Deserialize(request.Draft);
            if (request.Preview) return new(RibbonMergeSourcePreviewRenderer.Render(draft));
            RibbonMergeSourceCommitter.Apply(source, host, draft);
            return new();
        }
        catch (Exception error) { return new(error: error.Message); }
    }
}
