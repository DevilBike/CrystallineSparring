using System;
using CrystallineSparring.Windows;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace CrystallineSparring;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private const string CommandName = "/ccspar";

    public Configuration Configuration { get; init; }
    public MatchGate Gate { get; }
    public VNavmesh Nav { get; }
    public BotController Bot { get; }
    public QueueRunner Queue { get; }
    public RotationControl Rotation { get; }
    public LifestreamBridge Lifestream { get; }
    public MainWindow MainWindow { get; }

    public readonly WindowSystem WindowSystem = new("CrystallineSparring");

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Configuration.Initialize(PluginInterface);

        Gate = new MatchGate(ClientState, DataManager, Log);
        Nav = new VNavmesh(PluginInterface, Log);
        Bot = new BotController(Configuration, Gate, Nav, ObjectTable, Log);
        Rotation = new RotationControl(CommandManager, Log);
        Lifestream = new LifestreamBridge(PluginInterface, Log);
        Queue = new QueueRunner(Configuration, Gate, Bot, Rotation, Lifestream, DataManager, GameGui, Condition, Log);

        MainWindow = new MainWindow(this);
        WindowSystem.AddWindow(MainWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the window. Also: /ccspar on, /ccspar off, /ccspar queue, /ccspar unqueue.",
        });

        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleMainUi;
        Framework.Update += OnFrameworkUpdate;

        Log.Information("[Crystalline Sparring] loaded.");
    }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleMainUi;

        Bot.Dispose();
        Nav.Dispose();

        WindowSystem.RemoveAllWindows();
        CommandManager.RemoveHandler(CommandName);
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        Bot.Tick();
        Queue.Tick();
    }

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "on":
                Bot.Enable();
                break;
            case "off":
            case "stop":
                Bot.Disable();
                break;
            case "queue":
                Queue.Start();
                break;
            case "unqueue":
                Queue.Stop();
                break;
            default:
                MainWindow.Toggle();
                break;
        }
    }

    public void ToggleMainUi() => MainWindow.Toggle();
}
