using System;
using System.Collections.Generic;
using System.Text;

namespace Marioalexsan.Multitool.API.Profile;

internal static class DataStores
{
    public static Dictionary<CharacterFile, ProfileDataStore> ProfileDataStores { get; } = [];
}
