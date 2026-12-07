using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace CrystallineSparring;

/// <summary>
/// Lifestream bridge. `/li inn` is a Lifestream command, so this sends exactly that through its IPC.
/// </summary>
public sealed class LifestreamBridge
{
    private readonly ICallGateSubscriber<string, object>? executeCommand;
    private readonly ICallGateSubscriber<bool>? isBusy;

    public LifestreamBridge(IDalamudPluginInterface pluginInterface, IPluginLog log)
    {
        executeCommand = TrySubscribe<ICallGateSubscriber<string, object>>(
            () => pluginInterface.GetIpcSubscriber<string, object>("Lifestream.ExecuteCommand"),
            "Lifestream.ExecuteCommand",
            log);

        isBusy = TrySubscribe<ICallGateSubscriber<bool>>(
            () => pluginInterface.GetIpcSubscriber<bool>("Lifestream.IsBusy"),
            "Lifestream.IsBusy",
            log);

        Available = executeCommand != null;
    }

    public bool Available { get; }

    public bool Busy
    {
        get
        {
            try { return isBusy?.InvokeFunc() ?? false; }
            catch { return false; }
        }
    }

    /// <summary>Sends a Lifestream command, e.g. "inn". Returns false if Lifestream is not there.</summary>
    public bool Execute(string command)
    {
        if (executeCommand == null)
            return false;

        try
        {
            executeCommand.InvokeAction(command);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static T? TrySubscribe<T>(Func<T> factory, string name, IPluginLog log) where T : class
    {
        try
        {
            return factory();
        }
        catch (Exception ex)
        {
            log.Debug($"[Crystalline Sparring] IPC {name} unavailable: {ex.Message}");
            return null;
        }
    }
}
