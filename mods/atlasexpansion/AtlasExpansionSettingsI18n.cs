using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

public sealed partial class AtlasExpansionMod
{
    sealed record SettingText(string EnLabel, string ZhLabel, string? EnDesc = null, string? ZhDesc = null);
    sealed record CommandText(string EnDesc, string ZhDesc, string EnCategory, string ZhCategory);

    const string ManifestNameEn = "Atlas Tree Expansion";
    const string ManifestNameZh = "异界天赋树扩展(Atlas Tree Expansion)";
    const string ManifestDescEn = "Adds an expandable radial Atlas Passive Tree window with a full Crucible Forge branch, Exciting Crucible Keystone, and public branch API. Expansion nodes share your real Atlas Passive Points per preset and refund with Orbs of Unmaking.";
    const string ManifestDescZh = "新增可扩展的径向异界天赋树窗口，内置完整熔炉锻台分支、惊喜熔炉关键天赋与公共分支 API。扩展节点与当前异界预设共享异界天赋点，并可使用撤回石重置。";

    static readonly Dictionary<string, SettingText> SettingsTexts = new(StringComparer.Ordinal)
    {
        ["language"] = new(
            "Language / 语言",
            "Language / 语言",
            "Display language for Atlas Tree Expansion chat messages, Waypoint settings, and LECE in-game UI. Can also be switched per character with /atlasexp lang [en|zh].",
            "设置异界天赋树扩展的聊天提示、Waypoint 设置面板与 LECE 游戏内界面显示语言。也可在游戏内使用 /atlasexp lang [en|zh] 按角色实时切换。"),
        ["crucibleBaseSpawnChance"] = new(
            "Crucible unlock node: base Forge spawn chance in maps (%)",
            "熔炉解锁节点：地图内锻台基础出现几率（%）",
            "Base chance for Maps to contain a Crucible Forge in non-Crucible leagues once Awakened Crucible is allocated.",
            "在非熔炉赛季中分配“觉醒熔炉”后，地图出现熔炉锻台的基础几率。"),
        ["excitingKeystoneCost"] = new(
            "Crucible of Excitement keystone cost (Atlas Passive Points)",
            "惊喜熔炉关键天赋消耗（异界天赋点）",
            "Number of Atlas Passive Points required to allocate the Exciting Items Crucible keystone.",
            "分配 Exciting Items 联动关键天赋“惊喜熔炉”所需的异界天赋点数。"),
        ["excitingModChancePerNode"] = new(
            "Chance per Crucible node to forge an Exciting modifier (%)",
            "每个熔炉节点锻造惊喜词缀的几率（%）",
            "Vanilla Crucible modifiers always stay the primary pool; this controls how often a node mutates into a tiered Exciting Crucible modifier when Crucible of Excitement is allocated.",
            "原版熔炉词缀始终为主池；此项控制分配“惊喜熔炉”后单个节点变异为对应阶位惊喜熔炉词缀的几率。"),
        ["excitingMaxNodesPerTree"] = new(
            "Maximum Exciting Crucible modifiers per weapon/shield tree",
            "单棵武器/盾牌熔炉树最多出现的惊喜词缀数",
            "Caps how many nodes on a single tree can become Exciting Crucible modifiers so vanilla Crucible nodes remain the majority.",
            "限制单棵熔炉天赋树中可变为惊喜熔炉词缀的节点上限，保证原版熔炉节点仍占多数。"),
        ["keybinds"] = new(
            "Keybinds (LECE)",
            "快捷键（LECE）",
            "Customize Atlas Tree Expansion's LECE hotkey (synced live in-game). Leave blank to unbind.",
            "自定义异界天赋树扩展的 LECE 快捷键（游戏内实时同步）。留空表示不绑定。"),
        ["keybinds.toggle"] = new(
            "Toggle Atlas Tree Expansion",
            "打开 / 关闭异界天赋树扩展",
            "Examples: Ctrl+Shift+G, F11, Alt+G. Leave blank to unbind.",
            "示例：Ctrl+Shift+G、F11、Alt+G。留空表示不绑定。"),
    };

    static readonly Dictionary<string, Dictionary<string, (string En, string Zh)>> OptionTexts = new(StringComparer.Ordinal)
    {
        ["language"] = new(StringComparer.Ordinal)
        {
            ["en"] = ("English", "English（英文）"),
            ["zh"] = ("简体中文（opcck汉化）", "简体中文（opcck汉化）"),
        },
    };

    static readonly Dictionary<string, CommandText> CommandTexts = new(StringComparer.Ordinal)
    {
        ["/atlasexp"] = new(
            "Show your active Atlas preset, allocated expansion node count, free Atlas Passive Points, and available Orbs of Unmaking.",
            "查看当前异界天赋预设、已分配扩展节点数、可用异界天赋点及可用撤回石数量。",
            "General", "常规"),
        ["/atlasexp list"] = new(
            "List every registered branch and node with [ON], [OPEN], or [LOCK] status, point costs, and effects.",
            "列出所有已注册分支与节点的 [已分配]/[可分配]/[未解锁] 状态、天赋点消耗及效果。",
            "General", "常规"),
        ["/atlasexp lang [en|zh]"] = new(
            "Show or switch Atlas Tree Expansion display language (English or Simplified Chinese) for chat messages and LECE in-game UI.",
            "查看或按角色实时切换聊天提示与 LECE 游戏内界面的显示语言（en/zh）。",
            "General", "常规"),
        ["/atlasexp alloc <node_id>"] = new(
            "Allocate a reachable expansion node on the active Atlas preset (alias: /atlasexp allocate <node_id>).",
            "在当前异界预设上分配一个可达的扩展节点（别名：/atlasexp allocate <node_id>）。",
            "Tree", "天赋树"),
        ["/atlasexp refund <node_id>"] = new(
            "Refund an allocated expansion node using an Orb of Unmaking (alias: /atlasexp unalloc <node_id>).",
            "消耗 1 颗撤回石重置指定已分配的扩展节点（别名：/atlasexp unalloc <node_id>）。",
            "Tree", "天赋树"),
        ["/atlasexp reset"] = new(
            "Refund all expansion nodes on the active Atlas preset (alias: /atlasexp refundall).",
            "重置当前异界预设上的全部已分配扩展节点（别名：/atlasexp refundall）。",
            "Tree", "天赋树"),
    };

    static readonly JsonSerializerOptions SettingsWriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Updates local <c>settings.json</c> and <c>mod.json</c> display texts in-place to match the manually
    /// selected language. Writes to disk only when text actually changes so Gateway hot-reload never loops.</summary>
    void SyncSettingsLabels(string modFolder)
    {
        bool zh = IsZh();
        SyncSettingsJson(Path.Combine(modFolder, "settings.json"), zh);
        SyncManifestJson(Path.Combine(modFolder, "mod.json"), zh);
    }

    void SyncSettingsJson(string path, bool zh)
    {
        if (!File.Exists(path)) return;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path));
            if (root?["settings"] is not JsonObject settingsObj) return;
            bool changed = ApplySettingNodes(settingsObj, "", zh);
            if (!changed) return;
            string updated = root.ToJsonString(SettingsWriteOptions) + "\n";
            File.WriteAllText(path, updated);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"settings.json language sync skipped: {e.Message}");
        }
    }

    void SyncManifestJson(string path, bool zh)
    {
        if (!File.Exists(path)) return;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
            if (root is null) return;
            bool changed = false;
            string wantName = zh ? ManifestNameZh : ManifestNameEn;
            if ((string?)root["name"] != wantName)
            {
                root["name"] = wantName;
                changed = true;
            }
            string wantDesc = zh ? ManifestDescZh : ManifestDescEn;
            if ((string?)root["description"] != wantDesc)
            {
                root["description"] = wantDesc;
                changed = true;
            }
            if (root["commands"] is JsonArray cmds)
            {
                foreach (var entry in cmds)
                {
                    if (entry is not JsonObject cmdObj || (string?)cmdObj["command"] is not { } cmd) continue;
                    if (!CommandTexts.TryGetValue(cmd, out var text)) continue;
                    string wantCmdDesc = zh ? text.ZhDesc : text.EnDesc;
                    if ((string?)cmdObj["description"] != wantCmdDesc)
                    {
                        cmdObj["description"] = wantCmdDesc;
                        changed = true;
                    }
                    string wantCat = zh ? text.ZhCategory : text.EnCategory;
                    if ((string?)cmdObj["category"] != wantCat)
                    {
                        cmdObj["category"] = wantCat;
                        changed = true;
                    }
                }
            }
            if (!changed) return;
            string updated = root.ToJsonString(SettingsWriteOptions) + "\n";
            File.WriteAllText(path, updated);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"mod.json language sync skipped: {e.Message}");
        }
    }

    static bool ApplySettingNodes(JsonObject container, string prefix, bool zh)
    {
        bool changed = false;
        foreach (var kv in container)
        {
            if (kv.Value is not JsonObject node) continue;
            string key = prefix.Length == 0 ? kv.Key : $"{prefix}.{kv.Key}";
            if (SettingsTexts.TryGetValue(key, out var text))
            {
                string wantLabel = zh ? text.ZhLabel : text.EnLabel;
                if ((string?)node["label"] != wantLabel)
                {
                    node["label"] = wantLabel;
                    changed = true;
                }
                string? wantDesc = zh ? text.ZhDesc : text.EnDesc;
                if (wantDesc is not null && (string?)node["description"] != wantDesc)
                {
                    node["description"] = wantDesc;
                    changed = true;
                }
            }
            if (OptionTexts.TryGetValue(key, out var optMap) && node["options"] is JsonArray opts)
            {
                foreach (var item in opts)
                {
                    if (item is JsonObject optObj && (string?)optObj["value"] is { } val && optMap.TryGetValue(val, out var pair))
                    {
                        string wantOpt = zh ? pair.Zh : pair.En;
                        if ((string?)optObj["label"] != wantOpt)
                        {
                            optObj["label"] = wantOpt;
                            changed = true;
                        }
                    }
                }
            }
            if (node["settings"] is JsonObject children)
                changed |= ApplySettingNodes(children, key, zh);
        }
        return changed;
    }
}
