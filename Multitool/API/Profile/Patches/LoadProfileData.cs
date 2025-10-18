using BepInEx;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Reflection.Emit;
using System.Text;
using UnityEngine;

namespace Marioalexsan.Multitool.API.Profile.Patches;

[HarmonyPatch(typeof(ProfileDataManager), nameof(ProfileDataManager.Load_ProfileData))]
[HarmonyPriority(Priority.First)]
static class LoadProfileData
{
    static void Postfix(ProfileDataManager __instance, string _filePath, int _index)
    {
        var multitoolPath = Path.Join(Path.GetDirectoryName(_filePath), "Multitool");

        if (!Directory.Exists(multitoolPath))
            Directory.CreateDirectory(multitoolPath);

        var savePath = Path.Join(multitoolPath, $"mod_characterProfile_{_index}");
        var characterFile = __instance._characterFiles[_index];

        var profileStore = DataStores.ProfileDataStores[characterFile] = new ProfileDataStore(characterFile, DeserializePluginData(savePath));

        foreach (var store in MultitoolProfiles.PluginConfiguration)
        {
            var data = profileStore.StoredData.GetValueOrDefault(store.Key);

            store.Value.OnLoad(characterFile, data);
        }

        // TODO: Some save files can have stores for mods that aren't installed right now
        // It would be a good idea to notify the user that this save file is missing some mods
        // However, we need to avoid log spam, since this would be repeated for up to 105 save slots
        // in the worst case scenario
    }

    static Dictionary<string, JToken> DeserializePluginData(string savePath)
    {
        if (!File.Exists(savePath))
        {
            Logging.LogWarning("Multitool save file not found, skipping load...");
            return [];
        }

        var profileStore = new Dictionary<string, JToken>();

        var tokens = JToken.Parse(File.ReadAllText(savePath));

        if (tokens is not JObject profile)
        {
            Logging.LogWarning("Couldn't parse character file plugin profile data.");
            return [];
        }

        if (profile[ModInfo.GUID] is not JObject pluginDataStore)
        {
            Logging.LogWarning("Couldn't parse character file plugin profile data.");
            return [];
        }

        // This will read and add all entries, even if the mods for them aren't installed right now
        // We want this, since modded data should be preserved if possible
        foreach (var item in pluginDataStore)
        {
            if (item.Value is JObject obj)
            {
                profileStore[item.Key] = obj;
            }
            else
            {
                Logging.LogWarning($"Profile data key {item.Key} is not an object.");
            }
        }

        return profileStore;
    }
}
