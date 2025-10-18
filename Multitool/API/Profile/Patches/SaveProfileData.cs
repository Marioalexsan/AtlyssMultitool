using HarmonyLib;
using Newtonsoft.Json.Linq;
using System.Reflection.Emit;
using UnityEngine;

namespace Marioalexsan.Multitool.API.Profile.Patches;

[HarmonyPatch(typeof(ProfileDataManager), nameof(ProfileDataManager.Save_ProfileData))]
[HarmonyPriority(Priority.First)]
static class SaveProfileData
{
    static void Throw(string reason)
    {
        throw new Exception($"Failed to transpile {nameof(ProfileDataManager.Save_ProfileData)}, please notify the mod developer about it! Reason: {reason}");
    }

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
    {
        var matcher = new CodeMatcher(code);

        // Matches the call to JsonUtility.ToJson in this line:
        // string contents = JsonUtility.ToJson(characterFile, prettyPrint: true);
        matcher.MatchForward(false,
            new CodeMatch((ins) => ins.Calls(AccessTools.Method(typeof(JsonUtility), nameof(JsonUtility.ToJson), parameters: [typeof(object)])))
            );

        if (matcher.IsInvalid)
            Throw($"Failed to find {nameof(File.ReadAllText)} in {nameof(ProfileDataManager.Save_ProfileData)}.");

        var start = matcher.Pos;

        // Replace JsonUtility.FromJson<CharacterFile> with custom call
        matcher.RemoveInstruction();
        matcher.Insert(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LoadProfileData), nameof(SerializePluginData))));

        return matcher.InstructionEnumeration();
    }

    static string SerializePluginData(CharacterFile characterFile, bool prettyPrint)
    {
        var tokens = JToken.FromObject(characterFile);

        if (!DataStores.ProfileDataStores.TryGetValue(characterFile, out var profileStore))
        {
            Logging.LogWarning("Couldn't retrieve profile store for file.");
            return JsonUtility.ToJson(tokens, prettyPrint); // FIXME: This would drop all modded data
        }

        if (tokens is not JObject profile)
        {
            Logging.LogWarning("Couldn't serialize character file plugin profile data.");
            return JsonUtility.ToJson(tokens, prettyPrint); // FIXME: This would drop all modded data
        }

        foreach (var store in MultitoolProfiles.PluginConfiguration)
        {
            store.Value.OnSave(characterFile, out var data);

            if (data == null)
            {
                // A null value means "remove the save entry if it exists"
                profileStore.StoredData.Remove(store.Key);
            }
            else
            {
                profileStore.StoredData[store.Key] = data;
            }
        }

        var pluginDataStore = new JObject();
        profile[ModInfo.GUID] = pluginDataStore;

        // This will write all entries, even if the mods for them aren't installed right now
        // We want this, since modded data should be preserved if possible
        foreach (var item in profileStore.StoredData)
            pluginDataStore[item.Key] = item.Value;

        return JsonUtility.ToJson(tokens, prettyPrint);
    }
}
