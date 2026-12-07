using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CrystallineSparring;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace CrystallineSparring.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private string crystalNameBuffer;
    private List<(uint Id, string Name)> dutyCandidates = new();
    private bool candidatesLoaded;

    public MainWindow(Plugin plugin)
        : base("Crystalline Sparring##csMain", ImGuiWindowFlags.NoScrollbar)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(400, 300),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };

        this.plugin = plugin;
        crystalNameBuffer = plugin.Configuration.CrystalName;
    }

    public void Dispose()
    {
    }

    public override void Draw()
    {
        var bot = plugin.Bot;
        var gate = plugin.Gate;
        var queue = plugin.Queue;

        DrawBotSection(bot);
        ImGui.Separator();
        DrawQueueSection(gate, queue);
        ImGui.Separator();
        DrawMatchSection(gate, bot);
        ImGui.Separator();
        DrawSettings();
        ImGui.Separator();

        if (ImGui.CollapsingHeader("Nearby objects"))
            DrawObjectTable();
    }

    private void DrawBotSection(BotController bot)
    {
        if (bot.Enabled)
            ImGui.TextColored(new Vector4(0.45f, 0.9f, 0.45f, 1f), "Moving");
        else
            ImGui.TextColored(new Vector4(0.9f, 0.75f, 0.35f, 1f), "Stopped");

        ImGui.SameLine();
        ImGui.TextWrapped(bot.Status);

        if (ImGui.Button(bot.Enabled ? "Stop walking" : "Start walking"))
            bot.Toggle();
    }

    private void DrawQueueSection(MatchGate gate, QueueRunner queue)
    {
        if (queue.Enabled)
            ImGui.TextColored(new Vector4(0.45f, 0.9f, 0.45f, 1f), "Queue on");
        else
            ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1f), "Queue off");

        ImGui.SameLine();
        ImGui.TextWrapped(queue.Status);

        if (ImGui.Button(queue.Enabled ? "Stop queueing" : "Queue and play"))
            queue.Toggle();

        ImGui.SameLine();
        ImGui.TextDisabled("/ccspar queue | /ccspar unqueue");

        var autoQueue = plugin.Configuration.AutoQueue;
        if (ImGui.Checkbox("Keep queueing after each match", ref autoQueue))
        {
            plugin.Configuration.AutoQueue = autoQueue;
            plugin.Configuration.Save();
        }

        ImGui.SameLine();
        var autoStart = plugin.Configuration.AutoStartBot;
        if (ImGui.Checkbox("Start walking automatically", ref autoStart))
        {
            plugin.Configuration.AutoStartBot = autoStart;
            plugin.Configuration.Save();
        }

        ImGui.SameLine();
        var controlRsr = plugin.Configuration.ControlRsr;
        if (ImGui.Checkbox("Switch RSR on/off", ref controlRsr))
        {
            plugin.Configuration.ControlRsr = controlRsr;
            plugin.Configuration.Save();
        }

        if (!candidatesLoaded)
        {
            dutyCandidates = plugin.Queue.FindDutyCandidates("Crystalline");
            candidatesLoaded = true;
        }

        ImGui.SetNextItemWidth(320);
        if (ImGui.BeginCombo("Duty", queue.DutyName))
        {
            foreach (var (id, name) in dutyCandidates)
            {
                if (ImGui.Selectable($"{name}  #{id}##{id}", plugin.Configuration.QueueDutyId == id))
                    plugin.Queue.SetDuty(id, name);
            }

            ImGui.EndCombo();
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("Refresh"))
        {
            dutyCandidates = plugin.Queue.FindDutyCandidates("Crystalline");
            candidatesLoaded = true;
        }

        DrawLimits(queue);

        ImGui.TextDisabled("RSR: " + plugin.Rotation.Status);
    }

    private void DrawLimits(QueueRunner queue)
    {
        var limit = plugin.Configuration.MatchesToPlay;
        ImGui.SetNextItemWidth(90);
        if (ImGui.InputInt("Stop after N matches (0 = no limit)", ref limit))
        {
            plugin.Configuration.MatchesToPlay = Math.Max(0, limit);
            plugin.Configuration.Save();
        }

        ImGui.SameLine();
        ImGui.TextDisabled($"played {queue.MatchesPlayed}");

        ImGui.SameLine();
        if (ImGui.SmallButton("Reset count"))
            queue.ResetMatches();

        var retire = plugin.Configuration.RetireToInn;
        if (ImGui.Checkbox("Retire to the inn between matches (Lifestream)", ref retire))
        {
            plugin.Configuration.RetireToInn = retire;
            plugin.Configuration.Save();
        }

        ImGui.SameLine();
        ImGui.TextDisabled(plugin.Lifestream.Available ? "Lifestream found" : "Lifestream not loaded");

        var milestone = plugin.Configuration.StopAtSeriesRank > 0;
        if (ImGui.Checkbox("Stop at PvP series rank (Malmstone)", ref milestone))
        {
            plugin.Configuration.StopAtSeriesRank = milestone
                ? Math.Max(1, (int)queue.SeriesRank)
                : 0;
            plugin.Configuration.Save();
        }

        if (plugin.Configuration.StopAtSeriesRank > 0)
        {
            ImGui.SameLine();
            var target = plugin.Configuration.StopAtSeriesRank;
            ImGui.SetNextItemWidth(70);
            if (ImGui.InputInt("target", ref target))
            {
                plugin.Configuration.StopAtSeriesRank = Math.Clamp(target, 1, 40);
                plugin.Configuration.Save();
            }
        }

        ImGui.SameLine();
        ImGui.TextDisabled($"series rank {queue.SeriesRank}");
    }

    private void DrawMatchSection(MatchGate gate, BotController bot)
    {
        ImGui.Text("Match");
        ImGui.Text($"Territory: {gate.TerritoryName} ({gate.TerritoryId})");
        ImGui.Text($"Intended use: {gate.IntendedUse}  -  kind: {gate.Kind}");

        if (bot.HasCrystal)
            ImGui.Text($"Crystal: {bot.CrystalDistance:F1} y away");

        ImGui.Text($"vnavmesh: {(plugin.Nav.Available ? (plugin.Nav.IsReady ? "ready" : "building mesh") : "not available")}");

        var actInRanked = plugin.Configuration.ActInRanked;
        if (ImGui.Checkbox("Act in casual and ranked matches", ref actInRanked))
        {
            plugin.Configuration.ActInRanked = actInRanked;
            plugin.Configuration.Save();
        }
    }

    private void DrawSettings()
    {
        ImGui.Text("Settings");

        ImGui.SetNextItemWidth(220);
        if (ImGui.InputText("Object name", ref crystalNameBuffer, 64))
        {
            plugin.Configuration.CrystalName = crystalNameBuffer;
            plugin.Configuration.Save();
        }

        var standWithin = plugin.Configuration.StandWithin;
        ImGui.SetNextItemWidth(220);
        if (ImGui.SliderFloat("Stand within (y)", ref standWithin, 1f, 10f, "%.1f"))
        {
            plugin.Configuration.StandWithin = standWithin;
            plugin.Configuration.Save();
        }

        var repath = plugin.Configuration.RepathDistance;
        ImGui.SetNextItemWidth(220);
        if (ImGui.SliderFloat("Re-path after (y)", ref repath, 1f, 10f, "%.1f"))
        {
            plugin.Configuration.RepathDistance = repath;
            plugin.Configuration.Save();
        }
    }

    private void DrawObjectTable()
    {
        var player = Plugin.ObjectTable.LocalPlayer;
        if (player == null)
        {
            ImGui.TextDisabled("No character loaded.");
            return;
        }

        var rows = new List<(string Kind, uint BaseId, string Name, float Distance)>();
        foreach (var obj in Plugin.ObjectTable)
        {
            if (obj == null)
                continue;

            var distance = Vector3.Distance(player.Position, obj.Position);
            if (distance > 40f)
                continue;

            rows.Add((obj.ObjectKind.ToString(), obj.BaseId, obj.Name.ToString(), distance));
        }

        rows.Sort((a, b) => a.Distance.CompareTo(b.Distance));

        if (!ImGui.BeginTable("csObjects", 4, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY))
            return;

        ImGui.TableSetupColumn("Kind", ImGuiTableColumnFlags.WidthFixed, 90);
        ImGui.TableSetupColumn("BaseId", ImGuiTableColumnFlags.WidthFixed, 60);
        ImGui.TableSetupColumn("Name");
        ImGui.TableSetupColumn("y", ImGuiTableColumnFlags.WidthFixed, 40);
        ImGui.TableHeadersRow();

        foreach (var row in rows.Take(40))
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(row.Kind);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(row.BaseId.ToString());
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(row.Name);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(row.Distance.ToString("F1"));
        }

        ImGui.EndTable();
    }
}
