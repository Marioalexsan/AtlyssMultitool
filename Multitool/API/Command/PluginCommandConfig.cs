namespace Marioalexsan.Multitool.API.Command;

public class PluginCommandConfig
{
    public string Guid { get; set; } = "";
    public string? ModAlias { get; set; }

    public Dictionary<string, CommandData> Commands { get; } = [];
}
