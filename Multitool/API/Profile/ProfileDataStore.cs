using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Text;

namespace Marioalexsan.Multitool.API.Profile;
internal class ProfileDataStore(CharacterFile associatedFile, Dictionary<string, JToken> storedData)
{
    public CharacterFile AssociatedFile { get; set; } = associatedFile;
    public Dictionary<string, JToken> StoredData { get; set; } = storedData;
}
