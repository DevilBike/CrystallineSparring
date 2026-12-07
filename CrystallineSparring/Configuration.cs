using System;
using Dalamud.Configuration;
using Dalamud.Plugin;

namespace CrystallineSparring;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 2;

    /// <summary>Name of the object to walk onto. English clients call it "Tactical Crystal".</summary>
    public string CrystalName { get; set; } = "Tactical Crystal";

    /// <summary>Distance in yalms at which the character counts as standing on the crystal.</summary>
    public float StandWithin { get; set; } = 3f;

    /// <summary>How far the crystal has to move before a new path is requested.</summary>
    public float RepathDistance { get; set; } = 2.5f;

    /// <summary>Also act in the casual and ranked Crystalline Conflict queue (TerritoryIntendedUse 28).</summary>
    public bool ActInRanked { get; set; } = true;

    /// <summary>Queue for a match, accept the pop, start the bot, then queue again after the match.</summary>
    public bool AutoQueue { get; set; }

    /// <summary>ContentFinderCondition row for the duty to queue. 0 means "find it by name".</summary>
    public uint QueueDutyId { get; set; }

    /// <summary>Name shown in the UI, cached so the window does not need the sheet every frame.</summary>
    public string QueueDutyName { get; set; } = string.Empty;

    /// <summary>Start the bot automatically when a match begins.</summary>
    public bool AutoStartBot { get; set; } = true;

    /// <summary>Drive Rotation Solver Reborn with /rotation commands when a match starts and ends.</summary>
    public bool ControlRsr { get; set; } = true;

    /// <summary>After each match, teleport to the inn room with Lifestream before queueing again.</summary>
    public bool RetireToInn { get; set; }

    /// <summary>Stop after this many matches. 0 means no limit.</summary>
    public int MatchesToPlay { get; set; }

    /// <summary>Matches already played in this run, so the limit survives a plugin reload.</summary>
    public int MatchesPlayed { get; set; }

    /// <summary>Stop once the PvP series rank reaches this value. 0 means no milestone check.</summary>
    public int StopAtSeriesRank { get; set; }

    [NonSerialized]
    private IDalamudPluginInterface pluginInterface = null!;

    public void Initialize(IDalamudPluginInterface pi) => pluginInterface = pi;

    public void Save() => pluginInterface.SavePluginConfig(this);
}
