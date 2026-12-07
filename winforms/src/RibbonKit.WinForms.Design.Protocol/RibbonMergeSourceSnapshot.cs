using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace RibbonKit.WinForms.Design.Protocol;

[DataContract]
public sealed class RibbonMergeSourceSnapshot
{
    [DataMember] public string Revision { get; set; } = "";
    [DataMember] public string SelectionKey { get; set; } = "";
    [DataMember] public List<RibbonDesignNode> Tabs { get; set; } = new();
    [DataMember] public List<RibbonDesignNode> Contributions { get; set; } = new();
    [DataMember] public List<RibbonDesignNode> Templates { get; set; } = new();
    [DataMember] public Dictionary<string, string> DefaultEvents { get; set; } = new();
    [DataMember] public List<string> ReservedNames { get; set; } = new();
    [DataMember] public Dictionary<string, string> Images { get; set; } = new();
    [DataMember] public Dictionary<string, string> LargeImages { get; set; } = new();
    [DataMember] public List<RibbonDesignNode> ComboBaselines { get; set; } = new();
    [DataMember] public int PreviewWidth { get; set; } = 720;
    [DataMember(EmitDefaultValue = false)] public bool PreviewSimplified { get; set; }
    [DataMember] public bool RightToLeft { get; set; }

    public IEnumerable<RibbonDesignNode> Nodes => RibbonDesignSnapshot.Flatten(Tabs.Concat(Contributions));
    public static string Target(RibbonDesignNode contribution) =>
        contribution.Properties.Single(property => property.Name == "TargetTabId").Value;
    public static string Label(RibbonDesignNode contribution) =>
        contribution.Properties.Single(property => property.Name == "PreviewTabLabel").Value;
    public static string TargetKey(RibbonDesignNode contribution) =>
        string.IsNullOrWhiteSpace(Target(contribution)) ? "" : Target(contribution);

    public string Serialize() => RibbonBackstageSnapshot.Json(this);
    public static RibbonMergeSourceSnapshot Deserialize(string json) => RibbonBackstageSnapshot.FromJson<RibbonMergeSourceSnapshot>(json);
}
