using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;

namespace CrystallineSparring;

/// <summary>
/// The 250 ms loop: check the match, find the crystal, keep a vnavmesh path pointed at it.
/// Everything here is world state only; combat is left alone on purpose.
/// </summary>
public sealed class BotController : IDisposable
{
    private const long TickIntervalMs = 250;

    private readonly Configuration configuration;
    private readonly MatchGate gate;
    private readonly VNavmesh nav;
    private readonly IObjectTable objectTable;
    private readonly IPluginLog log;

    private long lastTick;
    private Vector3 lastPathTarget;
    private bool hasPathTarget;

    public BotController(
        Configuration configuration,
        MatchGate gate,
        VNavmesh nav,
        IObjectTable objectTable,
        IPluginLog log)
    {
        this.configuration = configuration;
        this.gate = gate;
        this.nav = nav;
        this.objectTable = objectTable;
        this.log = log;
    }

    public bool Enabled { get; private set; }
    public string Status { get; private set; } = "Off.";
    public float CrystalDistance { get; private set; }
    public Vector3? CrystalPosition { get; private set; }
    public bool HasCrystal => CrystalPosition.HasValue;

    public void Tick()
    {
        var now = Environment.TickCount64;
        if (now - lastTick < TickIntervalMs)
            return;
        lastTick = now;

        if (!gate.Evaluate() || (gate.Kind == MatchKind.Ranked && !configuration.ActInRanked))
        {
            if (Enabled)
            {
                Disable("Left the match - stopped.");
                return;
            }

            Status = gate.TerritoryId == 0
                ? "Not in a territory."
                : $"{gate.TerritoryName}: not a Crystalline Conflict match (intended use {gate.IntendedUse}).";
            return;
        }

        if (!Enabled)
        {
            Status = $"{gate.TerritoryName}: {(gate.Kind == MatchKind.Custom ? "custom match" : "ranked match")}, bot is off.";
            return;
        }

        var player = objectTable.LocalPlayer;
        if (player == null)
        {
            StopPath();
            Status = "Waiting for your character to load.";
            return;
        }

        if (player.CurrentHp == 0)
        {
            StopPath();
            Status = "You are dead - waiting.";
            return;
        }

        var crystal = FindCrystal(player.Position);
        if (crystal == null)
        {
            StopPath();
            CrystalPosition = null;
            Status = $"No object named \"{configuration.CrystalName}\" nearby.";
            return;
        }

        CrystalPosition = crystal.Position;
        CrystalDistance = Distance2D(player.Position, crystal.Position);

        if (!nav.Available)
        {
            StopPath();
            Status = "vnavmesh is not installed or not answering.";
            return;
        }

        if (!nav.IsReady)
        {
            Status = "Waiting for the navmesh to be ready.";
            return;
        }

        if (CrystalDistance <= configuration.StandWithin)
        {
            if (nav.IsRunning)
                nav.Stop();
            hasPathTarget = false;
            Status = $"On the crystal ({CrystalDistance:F1} y).";
            return;
        }

        var crystalMoved = !hasPathTarget || Vector3.Distance(crystal.Position, lastPathTarget) > configuration.RepathDistance;
        var needPath = crystalMoved || !nav.IsRunning;

        if (needPath)
        {
            if (nav.MoveCloseTo(crystal.Position))
            {
                lastPathTarget = crystal.Position;
                hasPathTarget = true;
                Status = $"Moving to the crystal ({CrystalDistance:F1} y).";
            }
            else
            {
                Status = "vnavmesh refused the path - retrying.";
            }

            return;
        }

        Status = $"Moving to the crystal ({CrystalDistance:F1} y).";
    }

    public void Enable()
    {
        if (!gate.Evaluate() || (gate.Kind == MatchKind.Ranked && !configuration.ActInRanked))
        {
            Status = gate.TerritoryId == 0
                ? "Refused: not in a territory."
                : $"Refused: {gate.TerritoryName} is not a Crystalline Conflict match.";
            log.Information($"[Crystalline Sparring] enable refused: {Status}");
            return;
        }

        Enabled = true;
        hasPathTarget = false;
        Status = "Starting.";
        log.Information("[Crystalline Sparring] enabled.");
    }

    public void Disable(string reason = "Off.")
    {
        if (Enabled)
            log.Information($"[Crystalline Sparring] disabled: {reason}");

        Enabled = false;
        StopPath();
        Status = reason;
    }

    public void Toggle()
    {
        if (Enabled)
            Disable();
        else
            Enable();
    }

    private void StopPath()
    {
        if (hasPathTarget && nav.Available)
            nav.Stop();

        hasPathTarget = false;
    }

    private IGameObject? FindCrystal(Vector3 from)
    {
        IGameObject? best = null;
        var bestDistance = float.MaxValue;

        foreach (var obj in objectTable)
        {
            if (obj == null)
                continue;

            string name;
            try
            {
                name = obj.Name.ToString();
            }
            catch
            {
                continue;
            }

            if (name.Length == 0 ||
                name.IndexOf(configuration.CrystalName, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            var distance = Distance2D(from, obj.Position);
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            best = obj;
        }

        return best;
    }

    private static float Distance2D(Vector3 a, Vector3 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return MathF.Sqrt((dx * dx) + (dz * dz));
    }

    public void Dispose() => Disable("Plugin unloaded.");
}
