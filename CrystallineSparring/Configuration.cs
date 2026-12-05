using System;
using Dalamud.Configuration;
using Dalamud.Plugin;

namespace CrystallineSparring;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Name of the object to walk onto. English clients call it "Tactical Crystal".</summary>
    public string CrystalName { get; set; } = "Tactical Crystal";

    /// <summary>Distance in yalms at which the character counts as standing on the crystal.</summary>
    public float StandWithin { get; set; } = 3f;

    /// <summary>How far the crystal has to move before a new path is requested.</summary>
    public float RepathDistance { get; set; } = 2.5f;

    [NonSerialized]
    private IDalamudPluginInterface pluginInterface = null!;

    public void Initialize(IDalamudPluginInterface pi) => pluginInterface = pi;

    public void Save() => pluginInterface.SavePluginConfig(this);
}
