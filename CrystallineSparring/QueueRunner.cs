using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace CrystallineSparring;

/// <summary>
/// Queues for Crystalline Conflict through the game's own contents finder, accepts the pop,
/// starts the bot when the match loads, optionally retires to the inn, and queues again.
/// It stops on a match count or a PvP series rank when one is set.
/// </summary>
public sealed class QueueRunner
{
    private const long TickMs = 1000;
    private const long RetryMs = 8000;
    private const long RetireGraceMs = 2000;
    private const long RetireTimeoutMs = 180000;

    private readonly Configuration configuration;
    private readonly MatchGate gate;
    private readonly BotController bot;
    private readonly RotationControl rotation;
    private readonly LifestreamBridge lifestream;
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

    private bool retirePending;
    private bool retiring;
    private long retireStarted;

    public QueueRunner(
        Configuration configuration,
        MatchGate gate,
        BotController bot,
        RotationControl rotation,
        LifestreamBridge lifestream,
        IDataManager dataManager,
        IGameGui gameGui,
        ICondition condition,
        IPluginLog log)
    {
        this.configuration = configuration;
        this.gate = gate;
        this.bot = bot;
        this.rotation = rotation;
        this.lifestream = lifestream;
        this.dataManager = dataManager;
        this.gameGui = gameGui;
        this.condition = condition;
        this.log = log;
    }

    public string Status { get; private set; } = "Queue off.";
    public bool Enabled => configuration.AutoQueue;
    public int MatchesPlayed => configuration.MatchesPlayed;
    public byte SeriesRank { get; private set; }
    public bool Travelling => retirePending || retiring;

    public string DutyName => string.IsNullOrEmpty(cachedDutyName)
        ? (string.IsNullOrEmpty(configuration.QueueDutyName) ? "not resolved" : configuration.QueueDutyName)
        : cachedDutyName;

    public void Start()
    {
        configuration.AutoQueue = true;
        configuration.MatchesPlayed = 0;
        configuration.Save();
        lastAttempt = 0;
        noneStreak = 0;
        retirePending = false;
        retiring = false;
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

    public void ResetMatches()
    {
        configuration.MatchesPlayed = 0;
        configuration.Save();
        Status = "Match count reset.";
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

        SeriesRank = ReadSeriesRank();

        HandleMatchTransition();

        if (CheckStopConditions())
            return;

        if (retirePending || retiring)
        {
            TickRetire();
            return;
        }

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

        if (condition[ConditionFlag.BoundByDuty])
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

    private bool CheckStopConditions()
    {
        if (!configuration.AutoQueue || gate.IsMatch)
            return false;

        if (configuration.MatchesToPlay > 0 && configuration.MatchesPlayed >= configuration.MatchesToPlay)
        {
            StopWith($"Played {configuration.MatchesPlayed} match(es) - stopping.");
            return true;
        }

        if (configuration.StopAtSeriesRank > 0 && SeriesRank >= configuration.StopAtSeriesRank)
        {
            StopWith($"PvP series rank {SeriesRank} reached - stopping.");
            return true;
        }

        return false;
    }

    private void StopWith(string reason)
    {
        configuration.AutoQueue = false;
        configuration.Save();
        CancelQueue();
        retirePending = false;
        retiring = false;
        Status = reason;
        log.Information($"[Crystalline Sparring] {reason}");
    }

    private void HandleMatchTransition()
    {
        var inMatch = gate.IsMatch;
        if (inMatch == wasInMatch)
            return;

        wasInMatch = inMatch;

        if (inMatch)
        {
            configuration.MatchesPlayed++;
            configuration.Save();
            log.Information($"[Crystalline Sparring] match started ({gate.Kind}), match {configuration.MatchesPlayed}.");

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

            if (configuration.RetireToInn)
                retirePending = true;
        }
    }

    private void TickRetire()
    {
        if (gate.IsMatch || condition[ConditionFlag.BoundByDuty])
            return;

        if (retirePending)
        {
            retirePending = false;

            if (!lifestream.Available)
            {
                Status = "Retire to inn is on, but Lifestream is not loaded.";
                return;
            }

            if (!lifestream.Execute("inn"))
            {
                Status = "Lifestream refused the inn command.";
                return;
            }

            retiring = true;
            retireStarted = Environment.TickCount64;
            Status = "Retiring to the inn.";
            log.Information("[Crystalline Sparring] sent /li inn.");
            return;
        }

        if (Environment.TickCount64 - retireStarted > RetireTimeoutMs)
        {
            retiring = false;
            Status = "Lifestream timed out - queueing from here.";
            log.Warning("[Crystalline Sparring] Lifestream did not finish in time.");
            return;
        }

        if (!lifestream.Busy && Environment.TickCount64 - retireStarted > RetireGraceMs)
        {
            retiring = false;
            Status = "At the inn.";
            return;
        }

        Status = "Retiring to the inn.";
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

    private static unsafe byte ReadSeriesRank()
    {
        try
        {
            var profile = PvPProfile.Instance();
            return profile == null ? (byte)0 : profile->GetSeriesCurrentRank();
        }
        catch
        {
            return 0;
        }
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
