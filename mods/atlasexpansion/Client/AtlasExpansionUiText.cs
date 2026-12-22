using System.Text.Json;

namespace LocalExile.AtlasExpansion.Client;

/// <summary>
/// Runtime display strings for <see cref="AtlasExpansionClientMod"/> (English default + Simplified Chinese),
/// switched manually via Waypoint's <c>language</c> setting or <c>/atlasexp lang [en|zh]</c>.
/// </summary>
internal static class AtlasExpansionUiText
{
    public static string Normalize(string? raw, string fallback = "en")
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        string v = raw.Trim().ToLowerInvariant();
        if (v is "zh" or "zh-cn" or "zh-hans" or "cn" or "chinese") return "zh";
        if (v is "en" or "en-us" or "en-gb" or "english") return "en";
        return fallback;
    }

    public static bool IsZh(string lang) => string.Equals(lang, "zh", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads the player's manually configured language at <c>Load()</c> before the first server
    /// <c>TreeSummary</c> arrives (used for LECE <c>Options &gt; Input</c> keybind label and initial HUD button).
    /// Defaults to English when not explicitly set.</summary>
    public static string ReadInitialLang(string modDirectory)
    {
        try
        {
            // Expected layout: <LocalExileRoot>/Client/Mods/atlasexpansion -> <LocalExileRoot>/data/mods/atlasexpansion.json
            var dir = Directory.GetParent(modDirectory)?.Parent?.Parent;
            if (dir is not null)
            {
                string cfg = Path.Combine(dir.FullName, "data", "mods", "atlasexpansion.json");
                if (File.Exists(cfg))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(cfg));
                    if (doc.RootElement.ValueKind == JsonValueKind.Object
                        && doc.RootElement.TryGetProperty("language", out var el)
                        && el.ValueKind == JsonValueKind.String)
                    {
                        return Normalize(el.GetString(), "en");
                    }
                }
            }
        }
        catch (Exception) { }
        return "en";
    }

    public static string KeybindToggle(string lang) => IsZh(lang)
        ? "异界天赋树扩展：打开 / 关闭"
        : "Atlas Tree Expansion: Open / Close";

    public static string ToastTitle(string lang) => IsZh(lang) ? "异界天赋树扩展" : "Atlas Expansion";

    public static string HudButton(string lang, int availablePoints) => IsZh(lang)
        ? (availablePoints > 0 ? $"异界扩展 ({availablePoints}点)" : "异界天赋扩展")
        : (availablePoints > 0 ? $"Atlas+ ({availablePoints} pts)" : "Atlas Expansion");

    public static string WindowTitle(string lang) => IsZh(lang) ? "异界天赋树扩展" : "ATLAS TREE EXPANSION";

    public static string DefaultPresetName(string lang, int preset) => IsZh(lang)
        ? $"异界天赋树 {preset + 1}"
        : $"Atlas Tree {preset + 1}";

    public static string DefaultHubName(string lang) => IsZh(lang) ? "异界枢纽" : "Atlas Nexus";

    public static string[] DefaultHubLines(string lang) => IsZh(lang)
        ? ["扩张异界天赋树的核心。", "各大分支由此向外延伸。"]
        : ["The center of the Expanded Atlas.", "Branches radiate outward from here."];

    public static string CoreBranchName(string lang) => IsZh(lang) ? "核心" : "Core";

    public static string StatsLine(string lang, string presetName, int avail, int spent, int respec) => IsZh(lang)
        ? $"{presetName}   |   可用异界天赋点：{avail}   |   扩展已用：{spent}   |   撤回石：{respec}"
        : $"{presetName}   |   Available Atlas Points: {avail}   |   Expansion Spent: {spent}   |   Orbs of Unmaking: {respec}";

    public static string ModeButton(string lang, bool refundMode) => IsZh(lang)
        ? (refundMode ? "模式：洗点 (-1 撤回石)" : "模式：分配")
        : (refundMode ? "Mode: REFUND (-1 Unmaking)" : "Mode: ALLOCATE");

    public static string RefundAllButton(string lang, bool armed) => IsZh(lang)
        ? (armed ? "确认全部重置？" : "全部重置")
        : (armed ? "Confirm Refund All?" : "Refund All");

    public static string CloseButton(string lang) => IsZh(lang) ? "关闭" : "Close";

    public static string CenterButton(string lang) => IsZh(lang) ? "居中" : "Center";

    public static string HintText(string lang, string? activeChord) => IsZh(lang)
        ? (activeChord is { Length: > 0 }
            ? $"点击节点分配 / 查看  |  悬停查看完整说明  |  按 {activeChord} 打开/关闭"
            : "点击节点分配 / 查看  |  悬停查看完整说明")
        : (activeChord is { Length: > 0 }
            ? $"Click any node to Allocate / Inspect  |  Hover for full tooltip  |  {activeChord} to toggle"
            : "Click any node to Allocate / Inspect  |  Hover for full tooltip");

    public static string NodePlateText(string lang, string name, int cost) => cost > 1
        ? (IsZh(lang) ? $"{name} ({cost}点)" : $"{name} ({cost} pts)")
        : name;

    public static float EstimatePlateWidth(string plateText, string lang)
    {
        if (!IsZh(lang))
            return MathF.Round(Math.Clamp(plateText.Length * 10.6f + 20f, 108f, 286f));
        float width = 24f;
        foreach (char c in plateText)
            width += c > 127 ? 19.5f : 10.6f;
        return MathF.Round(Math.Clamp(width, 108f, 340f));
    }

    public static string InspectorKind(string lang, int kind) => IsZh(lang)
        ? kind switch { 0 => "枢纽", 2 => "核心天赋", 3 => "关键天赋", _ => "小型天赋" }
        : kind switch { 0 => "Hub", 2 => "Notable", 3 => "Keystone", _ => "Passive" };

    public static string InspectorStatus(string lang, int kind, int cost, bool isAlloc, bool isReach, bool refundMode, int avail)
    {
        if (IsZh(lang))
        {
            return kind == 0 ? "原点"
                : isAlloc ? (refundMode ? "已分配 - 点击重置（-1 撤回石）" : "已分配")
                : isReach ? (avail >= cost ? $"可分配 - 点击分配（-{cost} 点）" : $"需要 {cost} 点异界天赋点（当前 {avail}）")
                : "未解锁 - 请先分配相邻节点";
        }
        return kind == 0 ? "Origin"
            : isAlloc ? (refundMode ? "Allocated - Click to REFUND (-1 Orb of Unmaking)" : "Allocated")
            : isReach ? (avail >= cost ? $"Available - Click to ALLOCATE (-{cost} pt{(cost == 1 ? "" : "s")})" : $"Need {cost} Atlas Passive Points (have {avail})")
            : "Locked - Allocate a connected node first";
    }

    public static string TooltipKind(string lang, int kind) => IsZh(lang)
        ? kind switch { 0 => "异界枢纽", 2 => "核心天赋", 3 => "关键天赋", _ => "小型天赋" }
        : kind switch { 0 => "Atlas Hub", 2 => "Notable", 3 => "Keystone", _ => "Small Passive" };

    public static string TooltipHeader(string lang, string branchName, string kindName, int cost) => IsZh(lang)
        ? $"{branchName} — {kindName}  |  消耗：{cost} 点异界天赋点"
        : $"{branchName} — {kindName}  |  Cost: {cost} Atlas Passive Point{(cost == 1 ? "" : "s")}";

    public static (string Text, string Hex) TooltipFooter(string lang, int kind, int cost, bool isAlloc, bool isReach, bool refundMode, int avail)
    {
        if (kind == 0)
            return (IsZh(lang) ? "始终已分配（中心枢纽）。" : "Always allocated (center hub).", "#D4AF37");
        if (isAlloc)
            return (IsZh(lang)
                ? (refundMode ? "点击重置（-1 撤回石）" : "已分配（切换至洗点模式可重置）")
                : (refundMode ? "Click to Refund (-1 Orb of Unmaking)" : "Allocated (switch to Refund mode to unallocate)"), "#80E080");
        if (isReach && avail >= cost)
            return (IsZh(lang)
                ? $"点击分配（-{cost} 点异界天赋点）"
                : $"Click to Allocate (-{cost} Atlas Passive Point{(cost == 1 ? "" : "s")})", "#FFD86B");
        if (isReach)
            return (IsZh(lang)
                ? $"需要 {cost} 点异界天赋点（当前 {avail}）"
                : $"Need {cost} Atlas Passive Points (have {avail})", "#FF7070");
        return (IsZh(lang)
            ? "未解锁 — 请先分配相连的天赋节点。"
            : "Locked — allocate a connected passive first.", "#A0A0A8");
    }

    public static string NodeBadge(string lang, int kind, int cost, string? name, bool isAlloc)
    {
        bool zh = IsZh(lang);
        if (kind == 0) return zh ? "核心" : "HUB";
        if (kind == 3) return isAlloc ? (zh ? "关键*" : "KEY*") : (zh ? $"{cost}点" : $"{cost} PT");
        if (kind == 2) return isAlloc ? "[*]" : (cost > 1 ? (zh ? $"{cost}点" : $"{cost} PT") : "+");
        if (isAlloc) return "*";
        string n = name ?? "";
        if (n.EndsWith(" III", StringComparison.Ordinal)) return "III";
        if (n.EndsWith(" II", StringComparison.Ordinal)) return "II";
        if (n.EndsWith(" I", StringComparison.Ordinal)) return "I";
        return cost > 1 ? $"{cost}" : "+";
    }
}
