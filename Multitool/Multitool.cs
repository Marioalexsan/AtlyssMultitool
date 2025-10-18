using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace Marioalexsan.Multitool;

public delegate void RawCommandCallback(string[] args);

[BepInPlugin(ModInfo.GUID, ModInfo.NAME, ModInfo.VERSION)]
public class Multitool : BaseUnityPlugin
{
    public static Multitool Plugin => _plugin ?? throw new InvalidOperationException($"{nameof(Multitool)} hasn't been initialized yet. Either wait until initialization, or check via ChainLoader instead.");
    private static Multitool? _plugin;

    internal new ManualLogSource Logger { get; private set; }

    private readonly Harmony _harmony;

    public Multitool()
    {
        _plugin = this;
        Logger = base.Logger;
        _harmony = new Harmony(ModInfo.GUID);
    }

    public void Awake()
    {
        _harmony.PatchAll();
    }
}
