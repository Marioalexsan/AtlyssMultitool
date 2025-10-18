using BepInEx;
using BepInEx.Bootstrap;
using Marioalexsan.Multitool.API.Command;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Marioalexsan.Multitool.API.Profile;

public delegate void SaveProfileData<T>(CharacterFile file, out T? data) where T : class;
public delegate void LoadProfileData<T>(CharacterFile file, T? data) where T : class;

internal delegate void SaveRawProfileData(CharacterFile file, out JToken? data);
internal delegate void LoadRawProfileData(CharacterFile file, JToken? data);

public static class MultitoolProfiles
{
    internal static readonly Dictionary<string, PluginSaveConfig> PluginConfiguration = [];

    public static void RegisterProfileData<T>(this BaseUnityPlugin plugin, SaveProfileData<T> onSave, LoadProfileData<T> onLoad) where T : class
    {
        if (!PluginUtils.ValidatePlugin(plugin, out string guid))
            return;

        if (PluginConfiguration.ContainsKey(guid))
        {
            Logging.LogWarning($"This mod already registered profile save data!");
            return;
        }

        void WrappedOnSave(CharacterFile file, out JToken? data)
        {
            onSave(file, out var typedData);
            data = typedData != null ? JToken.FromObject(typedData) : null;
        }

        void WrappedOnLoad(CharacterFile file, JToken? data)
        {
            T? typedData = data?.ToObject<T>();
            onLoad(file, typedData);
        }

        PluginConfiguration[guid] = new PluginSaveConfig(WrappedOnSave, WrappedOnLoad);
    }
}
