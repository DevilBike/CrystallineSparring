using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace CrystallineSparring;

/// <summary>
/// Decides whether the character is in a territory where the bot is allowed to act.
/// Crystalline Conflict custom matches use TerritoryIntendedUse 37; the casual and ranked
/// queue uses 28, and every other duty or zone uses something else again.
/// </summary>
public sealed class MatchGate
{
    public const uint CustomMatch = 37;
    public const uint CasualAndRanked = 28;

    private readonly IClientState clientState;
    private readonly IDataManager dataManager;
    private readonly IPluginLog log;

    private uint lastLoggedUse = uint.MaxValue;

    public MatchGate(IClientState clientState, IDataManager dataManager, IPluginLog log)
    {
        this.clientState = clientState;
        this.dataManager = dataManager;
        this.log = log;
    }

    public uint TerritoryId { get; private set; }
    public uint IntendedUse { get; private set; }
    public string TerritoryName { get; private set; } = "nowhere";
    public bool IsCustomMatch { get; private set; }

    /// <summary>Re-reads the current territory. Called every tick, so it follows zone changes.</summary>
    public bool Evaluate()
    {
        IsCustomMatch = false;
        TerritoryId = clientState.TerritoryType;

        if (TerritoryId == 0)
        {
            IntendedUse = 0;
            TerritoryName = "nowhere";
            return false;
        }

        var sheet = dataManager.GetExcelSheet<TerritoryType>();
        if (!sheet.TryGetRow(TerritoryId, out var row))
        {
            IntendedUse = 0;
            TerritoryName = "unknown";
            return false;
        }

        TerritoryName = row.PlaceName.Value.Name.ToString();
        IntendedUse = row.TerritoryIntendedUse.RowId;
        IsCustomMatch = IntendedUse == CustomMatch;

        if (IntendedUse != lastLoggedUse)
        {
            lastLoggedUse = IntendedUse;
            log.Debug($"[Crystalline Sparring] territory {TerritoryId} ({TerritoryName}) intended use {IntendedUse}");
        }

        return IsCustomMatch;
    }
}
