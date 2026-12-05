using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace CrystallineSparring.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private string crystalNameBuffer;

    public MainWindow(Plugin plugin)
        : base("Crystalline Sparring##csMain", ImGuiWindowFlags.NoScrollbar)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(380, 260),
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

        if (bot.Enabled)
            ImGui.TextColored(new Vector4(0.45f, 0.9f, 0.45f, 1f), "Running");
        else
            ImGui.TextColored(new Vector4(0.9f, 0.75f, 0.35f, 1f), "Stopped");

        ImGui.SameLine();
        ImGui.TextWrapped(bot.Status);

        if (ImGui.Button(bot.Enabled ? "Stop" : "Start"))
            bot.Toggle();

        ImGui.SameLine();
        ImGui.TextDisabled("/ccspar on | /ccspar off");

        ImGui.Separator();

        ImGui.Text("Match");
        ImGui.Text($"Territory: {gate.TerritoryName} ({gate.TerritoryId})");
        ImGui.Text($"Intended use: {gate.IntendedUse}");
        ImGui.Text($"Custom match: {(gate.IsCustomMatch ? "yes" : "no")}");

        if (bot.HasCrystal)
            ImGui.Text($"Crystal: {bot.CrystalDistance:F1} y away");

        ImGui.Text($"vnavmesh: {(plugin.Nav.Available ? (plugin.Nav.IsReady ? "ready" : "building mesh") : "not available")}");

        ImGui.Separator();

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

        ImGui.Separator();

        if (ImGui.CollapsingHeader("Nearby objects"))
            DrawObjectTable();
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
