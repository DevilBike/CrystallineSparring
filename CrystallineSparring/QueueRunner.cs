using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace CrystallineSparring;

/// <summary>
/// Queues for Crystalline Conflict through the game's own contents finder, accepts the pop,
/// starts the bot when the match loads, and queues again once the match is over.
/// </summary>
public sealed class QueueRunner
{
    private const long TickMs = 1000;
    private const long RetryMs = 8000;

    private readonly Configuration configuration;
    private readonly MatchGate gate;
    private readonly BotController bot;
    private readonly RotationControl rotation;
    private readonly IDataManager dataManager;
    private readonly IGameGui gameGui;
    private readonly ICondition condition;
    private readonly IPluginLog log;

    private long lastTick;
    private long lastAttempt;
    private uint cachedDutyId;
    private string cachedDutyName = string.Empty;
    private bool wasInMatch;
    private bool acceptedThisPop;
    private int noneStreak;

    public QueueRunner(
        Configuration configuration,
        MatchGate gate,
        BotController bot,
        RotationControl rotation,
        IDataManager dataManager,
        IGameGui gameGui,
        ICondition condition,
        IPluginLog log)
    {
        this.configuration = configuration;
        this.gate = gate;
        this.bot = bot;
        this.rotation = rotation;
        this.dataManager = dataManager;
        this.gameGui = gameGui;
        this.condition = condition;
        this.log = log;
    }

    public string Status { get; private set; } = "Queue off.";
    public bool Enabled => configuration.AutoQueue;
    public string DutyName => string.IsNullOrEmpty(cachedDutyName) ? CachedDutyNameOrDefault : cachedDutyName;

    private string CachedDutyNameOrDefault =>
        string.IsNullOrEmpty(configuration.QueueDutyName) ? "not resolved" : configuration.QueueDutyName;

    public void Start()
    {
        configuration.AutoQueue = true;
        configuration.Save();
        lastAttempt = 0;
        Status = "Queue starting.";
        log.Information("[Crystalline Sparring] queue started.");
    }

    public void Stop()
    {
        configuration.AutoQueue = false;
        configuration.Save();
        CancelQueue();
        Status = "Queue stopped.";
        log.Information("[Crystalline Sparring] queue stopped.");
    }

    public void Toggle()
    {
        if (Enabled)
            Stop();
        else
            Start();
    }

    public unsafe void CancelQueue()
    {
        try
        {
            var finder = ContentsFinder.Instance();
            if (finder != null)
                finder->GetQueueInfo()->CancelQueue();
        }
        catch (Exception ex)
        {
            log.Debug($"[Crystalline Sparring] CancelQueue failed: {ex.Message}");
        }
    }

    public unsafe void Tick()
    {
        var now = Environment.TickCount64;
        if (now - lastTick < TickMs)
            return;
        lastTick = now;

        HandleMatchTransition();

        if (!configuration.AutoQueue)
        {
            Status = "Queue off.";
            return;
        }

        if (gate.IsMatch)
        {
            Status = "In a match.";
            return;
        }

        if (condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.BoundByDuty])
        {
            Status = "In a duty - not queueing.";
            return;
        }

        if (configuration.QueueDutyId == 0 && !TryResolveDuty())
        {
            Status = "No Crystalline Conflict duty found for this client.";
            return;
        }

        try
        {
            var finder = ContentsFinder.Instance();
            if (finder == null)
            {
                Status = "Contents finder not available.";
                return;
            }

            var state = finder->GetQueueInfo()->QueueState;
            if (state != ContentsFinderQueueState.Ready)
                acceptedThisPop = false;

            if (state != ContentsFinderQueueState.None)
                noneStreak = 0;

            switch (state)
            {
                case ContentsFinderQueueState.None:
                    noneStreak++;

                    if (now - lastAttempt >= RetryMs)
                    {
                        lastAttempt = now;
                        var duty = ResolveDuty();
                        if (duty == 0)
                        {
                            Status = "No duty to queue for.";
                            return;
                        }

                        var entries = stackalloc uint[1];
                        entries[0] = duty;
                        finder->GetQueueInfo()->QueueDuties(entries, 1, 0);
                        Status = $"Asked the game to queue for {DutyName}.";
                        log.Information($"[Crystalline Sparring] queueing for {DutyName} ({duty}).");
                        return;
                    }

                    Status = noneStreak >= 3
                        ? $"The queue did not start after {noneStreak} tries - try another duty in the dropdown."
                        : $"Waiting for the queue to start ({noneStreak}).";
                    return;

                case ContentsFinderQueueState.Pending:
                case ContentsFinderQueueState.Queued:
                    Status = $"In queue for {DutyName}.";
                    return;

                case ContentsFinderQueueState.Ready:
                    if (!acceptedThisPop)
                        acceptedThisPop = Accept();
                    return;

                case ContentsFinderQueueState.Accepted:
                    Status = "Commencing.";
                    return;

                case ContentsFinderQueueState.InContent:
                    Status = "Loading into the match.";
                    return;

                default:
                    Status = $"Queue state {state}.";
                    return;
            }
        }
        catch (Exception ex)
        {
            Status = $"Queue error: {ex.Message}";
            log.Debug($"[Crystalline Sparring] queue tick failed: {ex}");
        }
    }

    private void HandleMatchTransition()
    {
        var inMatch = gate.IsMatch;
        if (inMatch == wasInMatch)
            return;

        wasInMatch = inMatch;

        if (inMatch)
        {
            log.Information($"[Crystalline Sparring] match started ({gate.Kind}).");

            if (configuration.ControlRsr)
                rotation.Enable();

            if (configuration.AutoStartBot && !bot.Enabled)
                bot.Enable();
        }
        else
        {
            log.Information("[Crystalline Sparring] match over.");

            if (configuration.ControlRsr)
                rotation.Disable();

            if (bot.Enabled)
                bot.Disable("Match over.");
        }
    }

    private unsafe bool Accept()
    {
        var native = gameGui.GetAddonByName("ContentsFinderConfirm", 1);
        var addon = (AtkUnitBase*)native.Address;
        if (addon == null || !addon->IsVisible)
        {
            Status = "Match ready - waiting for the confirmation window.";
            return false;
        }

        addon->FireCallbackInt(8);
        Status = "Accepted the match.";
        log.Information("[Crystalline Sparring] accepted the duty pop.");
        return true;
    }

    private uint ResolveDuty()
    {
        if (cachedDutyId != 0)
            return cachedDutyId;

        var sheet = dataManager.GetExcelSheet<ContentFinderCondition>();
        foreach (var row in sheet)
        {
            var name = row.Name.ToString();
            if (name.Length == 0)
                continue;

            if (name.IndexOf("Crystalline Conflict", StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            if (name.IndexOf("Custom", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            cachedDutyId = row.RowId;
            cachedDutyName = name;
            break;
        }

        return cachedDutyId;
    }

    private bool TryResolveDuty()
    {
        if (cachedDutyId != 0)
            return true;

        var duty = ResolveDuty();
        if (duty == 0)
            return false;

        configuration.QueueDutyId = duty;
        configuration.QueueDutyName = cachedDutyName;
        configuration.Save();
        return true;
    }

    /// <summary>Duties whose name matches the search, for the window's picker.</summary>
    public List<(uint Id, string Name)> FindDutyCandidates(string search)
    {
        var result = new List<(uint, string)>();
        var sheet = dataManager.GetExcelSheet<ContentFinderCondition>();

        foreach (var row in sheet)
        {
            var name = row.Name.ToString();
            if (name.Length == 0)
                continue;

            if (search.Length > 0 && name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            result.Add((row.RowId, name));
        }

        return result.Take(40).ToList();
    }

    public void SetDuty(uint id, string name)
    {
        configuration.QueueDutyId = id;
        configuration.QueueDutyName = name;
        configuration.Save();
        cachedDutyId = id;
        cachedDutyName = name;
        lastAttempt = 0;
        Status = $"Duty set to {name}.";
    }
}
