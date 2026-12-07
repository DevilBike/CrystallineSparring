using System;
using Dalamud.Plugin.Services;

namespace CrystallineSparring;

/// <summary>
/// Turns Rotation Solver Reborn's PvP mode on and off with the same chat command a player would type.
/// RSR deliberately ignores plugin IPC requests to change state in PvP, but its own /rotation command
/// still works, so this stays a normal user command rather than a patched plugin.
/// </summary>
public sealed class RotationControl
{
    private const string Command = "/rotation";
    private const string AltCommand = "/rsr";

    private readonly ICommandManager commandManager;
    private readonly IPluginLog log;

    public RotationControl(ICommandManager commandManager, IPluginLog log)
    {
        this.commandManager = commandManager;
        this.log = log;
    }

    public string Status { get; private set; } = "RSR untouched.";
    public bool Available => commandManager.Commands.ContainsKey(Command) || commandManager.Commands.ContainsKey(AltCommand);

    public void Enable()
    {
        if (!Available)
        {
            Status = "Rotation Solver Reborn is not loaded.";
            return;
        }

        // Off first: RSR toggles PvP off if it is already in the PvP state, so a blind "PvP" can invert it.
        Send("Off");
        Send("PvP");
        Status = "Asked RSR for PvP mode.";
        log.Information("[Crystalline Sparring] sent /rotation Off then /rotation PvP.");
    }

    public void Disable()
    {
        if (!Available)
            return;

        Send("Off");
        Status = "Asked RSR to stop.";
        log.Information("[Crystalline Sparring] sent /rotation Off.");
    }

    private void Send(string argument)
    {
        try
        {
            commandManager.ProcessCommand($"{Command} {argument}");
        }
        catch (Exception ex)
        {
            log.Debug($"[Crystalline Sparring] {Command} {argument} failed: {ex.Message}");
            Status = $"RSR command failed: {ex.Message}";
        }
    }
}
