using SPTarkov.Server.Core.Models.Spt.Mod;

namespace FleaUI.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.sptkitchen.fleaui";
    public string Name { get; init; } = "FleaUI";
    public string Author { get; init; } = "SPTKitchen";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("0.5.15");
    public SemanticVersioning.Range SptVersion { get; init; } = new("5.0.0");
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
    public bool HasPrepatcher { get; init; }
}
