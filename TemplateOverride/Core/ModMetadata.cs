using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Web;
using Range=SemanticVersioning.Range;
using Version=SemanticVersioning.Version;
#pragma warning disable CS8764 // 返回类型的为 Null 性与重写成员不匹配(可能是由于为 Null 性特性)。

namespace TemplateOverride.Core;

[Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 1)]
public record ModMetadata: AbstractModMetadata, IModWebMetadata {
    public override string ModGuid { get; init; } = "com.suntion.templateoverride";
    public override string Name { get; init; } = "TemplateOverride";
    public override string Author { get; init; } = "Suntion";
    public override List<string>? Contributors { get; init; }
    public override Version Version { get; init; } = new("0.0.1");
    public override Range SptVersion { get; init; } = new("~4.0.8");

    public override List<string>? Incompatibilities { get; init; }
    public override Dictionary<string, Range>? ModDependencies { get; init; }
    public override string? Url { get; init; }
    public override bool? IsBundleMod { get; init; } = false;
    public override string? License { get; init; } = "CC-BY-SA";
}