namespace Marioalexsan.Multitool.API.Command;

public class CommandData
{
    public string CommandName { get; set; } = "";
    public string? GlobalAlias { get; set; }
    public Delegate Callback { get; set; } = () => Logging.LogError("Unimplemented command!");
}
