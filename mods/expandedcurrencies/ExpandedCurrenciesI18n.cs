using System.Collections.Concurrent;

namespace LocalExile.Mods.ExpandedCurrencies;

public sealed partial class ExpandedCurrenciesMod
{
    readonly ConcurrentDictionary<string, string> _langOverride = new(StringComparer.OrdinalIgnoreCase);

    static string NormalizeLanguageChoice(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "en";
        string v = raw.Trim().ToLowerInvariant();
        if (v is "zh" or "zh-cn" or "zh-hans" or "cn" or "chinese") return "zh";
        return "en";
    }

    string ActiveLang(Player? player = null)
    {
        if (player is not null && _langOverride.TryGetValue(player.Character.Name ?? "", out string? ov))
            return ov;
        return NormalizeLanguageChoice(_choices.Language);
    }

    bool IsZh(Player? player = null) => ActiveLang(player) == "zh";

    string T(Player player, string en, string zh) => IsZh(player) ? zh : en;

    string ModTitle(Player player) => T(player, "Expanded Currencies", "扩展通货仓库");

    string LocalizeCategory(Player player, string category)
    {
        if (!IsZh(player)) return category;
        return category.ToLowerInvariant() switch
        {
            "all" => "全部",
            "mod orbs" => "模组通货",
            "ducats" => "杜卡特",
            "special" => "特殊",
            "reports" => "侦察报告",
            "runes" => "符文",
            "omens" => "预兆",
            "tattoos" => "纹身",
            "stored" => "已存",
            _ => category,
        };
    }
}
