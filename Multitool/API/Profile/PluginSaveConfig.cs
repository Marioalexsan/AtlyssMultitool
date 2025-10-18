using System;
using System.Collections.Generic;
using System.Text;

namespace Marioalexsan.Multitool.API.Profile;

internal class PluginSaveConfig(SaveRawProfileData onSave, LoadRawProfileData onLoad)
{
    public SaveRawProfileData OnSave { get; set; } = onSave;
    public LoadRawProfileData OnLoad { get; set; } = onLoad;
}
