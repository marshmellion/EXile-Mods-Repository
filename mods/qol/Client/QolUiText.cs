using System.Globalization;
using System.Text.Json;

namespace LocalExile.Qol.Client;

/// <summary>
/// Runtime display strings for <see cref="QolClientMod"/> (English default + Simplified Chinese),
/// driven by the server's <c>StatePush.lang</c> so switching language updates all buttons and panels live.
/// </summary>
internal static class QolUiText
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

    /// <summary>Detects initial language at <c>Load()</c> before the first server <c>StatePush</c> arrives
    /// (used for LECE <c>Options &gt; Input</c> keybind labels).</summary>
    public static string DetectInitialLang(string modDirectory)
    {
        try
        {
            // Expected layout: <LocalExileRoot>/Client/Mods/qol -> <LocalExileRoot>/data/mods/qol.json
            var dir = Directory.GetParent(modDirectory)?.Parent?.Parent;
            if (dir is not null)
            {
                string cfg = Path.Combine(dir.FullName, "data", "mods", "qol.json");
                if (File.Exists(cfg))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(cfg));
                    if (doc.RootElement.ValueKind == JsonValueKind.Object
                        && doc.RootElement.TryGetProperty("language", out var el)
                        && el.ValueKind == JsonValueKind.String)
                    {
                        string val = (el.GetString() ?? "").Trim().ToLowerInvariant();
                        if (val is "zh" or "zh-cn" or "zh-hans" or "cn" or "chinese") return "zh";
                        if (val is "en" or "en-us" or "en-gb" or "english") return "en";
                    }
                }
            }
        }
        catch (Exception) { }
        return CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh" : "en";
    }

    public static string Loot(string lang) => IsZh(lang) ? "吸取" : "Loot";
    public static string IdentifyGround(string lang) => IsZh(lang) ? "鉴定地面" : "ID loot";
    public static string InventorySort(string lang) => IsZh(lang) ? "整理背包" : "Sort";
    public static string InventoryIdentify(string lang) => IsZh(lang) ? "鉴定背包" : "Identify";
    public static string Prices(string lang, bool on) => IsZh(lang) ? (on ? "物价: 开" : "物价: 关") : (on ? "Prices: on" : "Prices: off");
    public static string Deposit(string lang) => IsZh(lang) ? "一键存仓" : "Deposit all";
    public static string SortTab(string lang) => IsZh(lang) ? "整理当前页" : "Sort tab";
    public static string IdentifyTab(string lang) => IsZh(lang) ? "鉴定当前页" : "ID stash";
    public static string Vendor(string lang, bool armed) => IsZh(lang) ? (armed ? "确认全部出售?" : "出售当前页") : (armed ? "Sell all?" : "Vendor tab");
    public static string Maps(string lang) => IsZh(lang) ? "地图三合一" : "Upgrade maps";
    public static string OpenMapDefault(string lang) => IsZh(lang) ? "开启地图 (/open)" : "Open Map (/open)";

    public static string GemsTitle(string lang) => IsZh(lang) ? "替换品质技能宝石" : "Alternate quality gems";
    public static string HarvestTitle(string lang) => IsZh(lang) ? "经典庄园工艺" : "Classic Harvest crafts";
    public static string Prev(string lang) => IsZh(lang) ? "上一页" : "Prev";
    public static string Next(string lang) => IsZh(lang) ? "下一页" : "Next";
    public static string Craft(string lang) => IsZh(lang) ? "制作" : "Craft";
    public static string Page(string lang, int current, int total) => IsZh(lang) ? $"第 {current} / {total} 页" : $"Page {current} of {total}";
    public static string HarvestPickHint(string lang) => IsZh(lang) ? "请先选择一项工艺，再点击“制作”。" : "Pick a craft, then press Craft.";
    public static string HarvestPicked(string lang, string label) => IsZh(lang) ? $"已选：{label}（点击“制作”执行）" : $"Picked: {label} (press Craft)";

    public static string PortalKeybindLabel(string lang) => IsZh(lang)
        ? "QoL: 免费开启传送门（不消耗卷轴）"
        : "QoL: PoE portal keybind (no scroll)";

    public static string KeybindLabel(string lang, string action, string fallback) => IsZh(lang) ? action switch
    {
        "identifyground" => "QoL: 鉴定地面掉落（过滤器显示）",
        "loot" => "QoL: 吸取地面掉落",
        "sort" => "QoL: 整理背包",
        "deposit" => "QoL: 一键存仓",
        "prices" => "QoL: 开关通货拾取物价弹窗",
        "hide" => "QoL: 隐藏/显示 QoL 按钮",
        "gems" => "QoL: 替换品质宝石面板",
        "identify" => "QoL: 鉴定背包物品",
        "identifytab" => "QoL: 鉴定当前仓库页",
        "sorttab" => "QoL: 整理当前仓库页",
        "vendor" => "QoL: 出售当前仓库页",
        "maps" => "QoL: 异界地图三合一",
        _ => fallback,
    } : fallback;
}
