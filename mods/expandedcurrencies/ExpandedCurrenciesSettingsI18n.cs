using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace LocalExile.Mods.ExpandedCurrencies;

public sealed partial class ExpandedCurrenciesMod
{
    sealed record SettingText(string EnLabel, string ZhLabel, string? EnDesc = null, string? ZhDesc = null);
    sealed record CommandText(string EnDesc, string ZhDesc, string EnCategory, string ZhCategory);

    const string ManifestNameEn = "Expanded Currencies";
    const string ManifestNameZh = "扩展通货仓库(Expanded Currencies)";
    const string ManifestDescEn = "A searchable virtual stash tab for Path of Exile currencies that lack dedicated stash slots, including Ducats, Scouting Reports, Runes, Omens, Tattoos, Recombinators, Reflecting Mists, Scrying Orbs, Reliquary Keys, and custom mod orbs.";
    const string ManifestDescZh = "为缺少专属仓库页槽位的通货提供可搜索的虚拟扩展通货仓库，涵盖杜卡特、侦察报告、符文、预兆、纹身、重组器、映像迷雾、占卜宝珠、圣物钥匙及各类自定义模组通货。";

    static readonly Dictionary<string, SettingText> SettingsTexts = new(StringComparer.Ordinal)
    {
        ["language"] = new(
            "Language / 语言",
            "Language / 语言",
            "Display language for Expanded Currencies chat messages, Waypoint settings, and LECE in-game UI. Can also be switched per character with /ec lang [en|zh].",
            "设置扩展通货仓库的聊天提示、Waypoint 设置面板与 LECE 游戏内界面显示语言。也可在游戏内使用 /ec lang [en|zh] 按角色实时切换。"),
        ["quickStash"] = new(
            "Quick-stash routing",
            "快捷存仓自动路由",
            "Route Ctrl+Click and Ctrl+Shift+Click of registered currencies in your personal stash straight into Expanded Currencies.",
            "在个人仓库中按 Ctrl+点击 或 Ctrl+Shift+点击 已收录通货时，直接自动存入扩展通货仓库。"),
        ["keep"] = new(
            "Keep in inventory",
            "保留在背包中的通货",
            "Currency display names left in your inventory during Expanded Currencies Deposit All.",
            "执行扩展通货仓库“一键存仓”时保留在背包中不存入的通货名称列表。"),
        ["keybinds"] = new(
            "Keybinds (LECE)",
            "快捷键（LECE）",
            "Customize LECE hotkeys (synced live in-game). Leave blank to unbind.",
            "自定义 LECE 快捷键（游戏内实时同步）。留空表示不绑定。"),
        ["keybinds.toggle"] = new(
            "Toggle Expanded Currencies panel",
            "打开 / 关闭扩展通货仓库面板",
            "Examples: Ctrl+Shift+E, Alt+E, F11. Leave blank to unbind.",
            "示例：Ctrl+Shift+E、Alt+E、F11。留空表示不绑定。"),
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
        ["/ec"] = new(
            "Show stored currency kinds, total stored units, and catalog size (alias for /ec status).",
            "查看已存通货种类、总库存数量与目录总数（/ec status 的别名）。",
            "Info", "信息"),
        ["/ec status"] = new(
            "Show stored currency kinds, total stored units, and catalog size.",
            "查看已存通货种类、总库存数量与目录总数。",
            "Info", "信息"),
        ["/ec lang [en|zh]"] = new(
            "Show or switch Expanded Currencies display language (English or Simplified Chinese) for chat messages and LECE in-game UI.",
            "查看或按角色实时切换聊天提示与 LECE 游戏内界面的显示语言（en/zh）。",
            "Info", "信息"),
        ["/ec deposit"] = new(
            "Deposit all matching expanded currencies from your inventory and Wildwood backpack (stash must be open).",
            "将背包和荒林副背包中所有匹配的扩展通货一键存入仓库（需先打开仓库）。",
            "Stash", "存仓"),
        ["/ec list [filter]"] = new(
            "List stored currencies matching an optional name or category filter.",
            "列出库存中符合可选名称或分类筛选条件的通货。",
            "Stash", "存仓"),
        ["/ec take <name> [count|stack]"] = new(
            "Withdraw stored currencies into your inventory (stash must be open; use stack or all for a full stack).",
            "从扩展通货仓库取出指定通货到背包（需先打开仓库；填 stack 或 all 取出一整组）。",
            "Stash", "存仓"),
        ["/ec catalog [filter]"] = new(
            "Search all currencies supported by Expanded Currencies.",
            "搜索扩展通货仓库支持的全部通货目录。",
            "Info", "信息"),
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
