using System;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace CrystallineSparring;

/// <summary>
/// Thin wrapper over the vnavmesh IPC calls this plugin needs. Every call is wrapped, because a
/// missing or unloaded vnavmesh shows up as an exception rather than a null.
/// </summary>
public sealed class VNavmesh : IDisposable
{
    private readonly IPluginLog log;

    private readonly ICallGateSubscriber<bool>? navIsReady;
    private readonly ICallGateSubscriber<bool>? pathIsRunning;
    private readonly ICallGateSubscriber<object>? pathStop;
    private readonly ICallGateSubscriber<Vector3, bool, bool>? moveCloseTo;

    public VNavmesh(IDalamudPluginInterface pluginInterface, IPluginLog log)
    {
        this.log = log;

        navIsReady = TrySubscribe<ICallGateSubscriber<bool>>(() => pluginInterface.GetIpcSubscriber<bool>("Nav.IsReady"), "Nav.IsReady");
        pathIsRunning = TrySubscribe<ICallGateSubscriber<bool>>(() => pluginInterface.GetIpcSubscriber<bool>("Path.IsRunning"), "Path.IsRunning");
        pathStop = TrySubscribe<ICallGateSubscriber<object>>(() => pluginInterface.GetIpcSubscriber<object>("Path.Stop"), "Path.Stop");
        moveCloseTo = TrySubscribe<ICallGateSubscriber<Vector3, bool, bool>>(
            () => pluginInterface.GetIpcSubscriber<Vector3, bool, bool>("SimpleMove.PathfindAndMoveCloseTo"),
            "SimpleMove.PathfindAndMoveCloseTo");

        Available = navIsReady != null && pathIsRunning != null && pathStop != null && moveCloseTo != null;

        if (Available)
            log.Information("[Crystalline Sparring] vnavmesh IPC found.");
        else
            log.Warning("[Crystalline Sparring] vnavmesh IPC is incomplete; the bot will not move.");
    }

    public bool Available { get; }

    public bool IsReady
    {
        get
        {
            try { return navIsReady?.InvokeFunc() ?? false; }
            catch (Exception ex) { log.Debug($"[Crystalline Sparring] Nav.IsReady failed: {ex.Message}"); return false; }
        }
    }

    public bool IsRunning
    {
        get
        {
            try { return pathIsRunning?.InvokeFunc() ?? false; }
            catch (Exception ex) { log.Debug($"[Crystalline Sparring] Path.IsRunning failed: {ex.Message}"); return false; }
        }
    }

    /// <summary>Starts a simple-move path that stops near the destination. Returns false if refused.</summary>
    public bool MoveCloseTo(Vector3 destination)
    {
        try { return moveCloseTo?.InvokeFunc(destination, false) ?? false; }
        catch (Exception ex) { log.Debug($"[Crystalline Sparring] PathfindAndMoveCloseTo failed: {ex.Message}"); return false; }
    }

    public void Stop()
    {
        try { pathStop?.InvokeAction(); }
        catch (Exception ex) { log.Debug($"[Crystalline Sparring] Path.Stop failed: {ex.Message}"); }
    }

    public void Dispose()
    {
        // Nothing to release: subscribers are dropped with the plugin interface.
    }

    private T? TrySubscribe<T>(Func<T> factory, string name) where T : class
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
