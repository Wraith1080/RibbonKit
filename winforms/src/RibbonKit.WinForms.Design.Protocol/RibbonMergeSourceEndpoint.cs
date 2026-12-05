using System.Composition;
using Microsoft.DotNet.DesignTools.Protocol;
using Microsoft.DotNet.DesignTools.Protocol.DataPipe;
using Microsoft.DotNet.DesignTools.Protocol.Endpoints;

namespace RibbonKit.WinForms.Design.Protocol;

[Shared, ExportEndpoint]
public sealed class RibbonMergeSourceEndpoint : Endpoint<RibbonMergeSourceRequest, RibbonMergeSourceResponse>
{
    public const string EndpointName = "RibbonKit.EditMergeSource";
    public const string EditorName = "RibbonKitEditMergeSource";
    public override string Name => EndpointName;
    protected override RibbonMergeSourceRequest CreateRequest(IDataPipeReader reader) => new(reader);
    protected override RibbonMergeSourceResponse CreateResponse(IDataPipeReader reader) => new(reader);
}

// The SDK registers both message types globally, in addition to endpoint names.
// A second endpoint must not reuse the Edit Ribbon request/response types.
public sealed class RibbonMergeSourceRequest : Request
{
    public SessionId SessionId { get; private set; }
    public object? Source { get; private set; }
    public string Draft { get; private set; } = "";
    public bool Preview { get; private set; }
    public string ComponentId { get; private set; } = "";
    public bool EditDefaultEvent { get; private set; }
    public RibbonMergeSourceRequest(SessionId session, object source, string draft = "", bool preview = false,
        string componentId = "", bool editDefaultEvent = false)
    {
        SessionId = session;
        Source = source;
        Draft = draft;
        Preview = preview;
        ComponentId = componentId;
        EditDefaultEvent = editDefaultEvent;
    }
    public RibbonMergeSourceRequest(IDataPipeReader reader) : base(reader) { }
    protected override void ReadProperties(IDataPipeReader reader)
    {
        SessionId = reader.ReadSessionId(nameof(SessionId));
        Source = reader.ReadObject(nameof(Source));
        Draft = reader.ReadString(nameof(Draft)) ?? "";
        Preview = reader.ReadBoolean(nameof(Preview));
        ComponentId = reader.ReadString(nameof(ComponentId)) ?? "";
        EditDefaultEvent = reader.ReadBoolean(nameof(EditDefaultEvent));
    }
    protected override void WriteProperties(IDataPipeWriter writer)
    {
        writer.Write(nameof(SessionId), SessionId);
        writer.WriteObject(nameof(Source), Source);
        writer.Write(nameof(Draft), Draft);
        writer.Write(nameof(Preview), Preview);
        writer.Write(nameof(ComponentId), ComponentId);
        writer.Write(nameof(EditDefaultEvent), EditDefaultEvent);
    }
}
public sealed class RibbonMergeSourceResponse : Response
{
    public string Snapshot { get; private set; } = "";
    public string Error { get; private set; } = "";
    public RibbonMergeSourceResponse(string snapshot = "", string error = "") { Snapshot = snapshot; Error = error; }
    public RibbonMergeSourceResponse(IDataPipeReader reader) : base(reader) { }
    protected override void ReadProperties(IDataPipeReader reader)
    { Snapshot = reader.ReadString(nameof(Snapshot)) ?? ""; Error = reader.ReadString(nameof(Error)) ?? ""; }
    protected override void WriteProperties(IDataPipeWriter writer)
    { writer.Write(nameof(Snapshot), Snapshot); writer.Write(nameof(Error), Error); }
}
