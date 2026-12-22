using System.Globalization;

public sealed partial class QolMod
{
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _langOverride = new(StringComparer.OrdinalIgnoreCase);

    static string NormalizeLanguageChoice(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "auto";
        string v = raw.Trim().ToLowerInvariant();
        if (v is "zh" or "zh-cn" or "zh-hans" or "cn" or "chinese") return "zh";
        if (v is "en" or "en-us" or "en-gb" or "english") return "en";
        return "auto";
    }

    static bool DetectChineseEnvironment()
    {
        try
        {
            if (Program.Items?.ById("Metadata/Items/Currency/CurrencyRerollRare")?.Name is { } chaosName
                && chaosName.Contains("混沌石", StringComparison.Ordinal))
                return true;
        }
        catch (Exception) { }
        return CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
    }

    string ConfiguredLang(Player? player = null)
    {
        if (player is not null && _langOverride.TryGetValue(player.Character.Name ?? "", out string? ov))
            return ov;
        return NormalizeLanguageChoice(_choices.Language);
    }

    string ActiveLang(Player? player = null)
    {
        string choice = ConfiguredLang(player);
        return choice switch
        {
            "zh" => "zh",
            "en" => "en",
            _ => DetectChineseEnvironment() ? "zh" : "en",
        };
    }

    bool IsZh(Player? player = null) => ActiveLang(player) == "zh";

    string T(Player player, string en, string zh) => IsZh(player) ? zh : en;

    string OnOff(Player player, bool on) => IsZh(player) ? (on ? "已开启" : "已关闭") : (on ? "on" : "off");

    string LocalizeFilterWhy(Player player, string why)
    {
        if (!IsZh(player) || string.IsNullOrEmpty(why)) return why;
        if (why == "no loot filter is chosen in the game's options")
            return "游戏设置中未选择物品过滤器";
        const string notInPrefix = "the chosen filter \"";
        const string notInMid = "\" is not in ";
        if (why.StartsWith(notInPrefix, StringComparison.Ordinal))
        {
            int mid = why.IndexOf(notInMid, notInPrefix.Length, StringComparison.Ordinal);
            if (mid > 0)
            {
                string name = why[notInPrefix.Length..mid];
                string dir = why[(mid + notInMid.Length)..];
                return $"在目录 {dir} 中未找到选定的过滤器“{name}”";
            }
        }
        const string readPrefix = "the filter cannot be read: ";
        if (why.StartsWith(readPrefix, StringComparison.Ordinal))
            return "无法读取过滤器：" + why[readPrefix.Length..];
        return why;
    }

    string LocalizeOpenMapLabel(Player player, string label)
    {
        if (!IsZh(player) || string.IsNullOrEmpty(label)) return label;
        if (label.StartsWith("Open: ", StringComparison.OrdinalIgnoreCase))
            return "开启：" + label["Open: ".Length..];
        if (label.StartsWith("Open ", StringComparison.OrdinalIgnoreCase))
            return "开启：" + label["Open ".Length..];
        return label;
    }

    static readonly Dictionary<string, string> HarvestTagsZh = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fire"] = "火焰",
        ["cold"] = "冰霜",
        ["lightning"] = "闪电",
        ["physical"] = "物理",
        ["phys"] = "物理",
        ["chaos"] = "混沌",
        ["life"] = "生命",
        ["defences"] = "防御",
        ["defence"] = "防御",
        ["defense"] = "防御",
        ["attack"] = "攻击",
        ["caster"] = "施法",
        ["spell"] = "施法",
        ["speed"] = "速度",
        ["critical"] = "暴击",
        ["crit"] = "暴击",
        ["influence"] = "势力",
        ["minion"] = "召唤生物",
        ["mana"] = "魔力",
        ["attribute"] = "属性",
        ["elemental"] = "元素",
    };

    static string? TranslateHarvestCraftZh(string args)
    {
        string[] parts = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return null;
        string verb = parts[0].ToLowerInvariant();
        string a = parts.Length > 1 ? parts[1].ToLowerInvariant() : "";
        string b = parts.Length > 2 ? parts[2].ToLowerInvariant() : "";
        string c = parts.Length > 3 ? parts[3].ToLowerInvariant() : "";
        string? tag = HarvestTagsZh.TryGetValue(a, out string? zhTag) ? zhTag : null;

        return verb switch
        {
            "augment" when a == "lucky" => "添加一条随机新词缀（幸运数值）",
            "augment" when tag is not null && b == "lucky" => $"添加一条新的{tag}词缀（幸运数值）",
            "augment" when tag is not null => $"添加一条新的{tag}词缀",
            "remove" when tag is not null => $"移除一条随机{tag}词缀",
            "removeadd" when tag is not null => $"移除一条随机{tag}词缀，并添加一条新的{tag}词缀",
            "removenon" when tag is not null => $"移除一条随机非{tag}词缀，并添加一条新的{tag}词缀",
            "randomise" or "randomize" when tag is not null => $"随机重置所有{tag}词缀的数值",
            "lucky" when a is "prefixes" or "prefix" => "随机重置所有前缀的数值（幸运）",
            "lucky" when a is "suffixes" or "suffix" => "随机重置所有后缀的数值（幸运）",
            "lucky" when a == "all" => "随机重置所有词缀的数值（幸运）",
            "reforge" when a == "keepprefixes" => "重铸稀有物品，保留所有前缀",
            "reforge" when a == "keepsuffixes" => "重铸稀有物品，保留所有后缀",
            "reforge" when a == "best" => "重铸稀有物品（十次取最高词缀等级）",
            "reforge" when tag is not null && b == "more" => $"重铸稀有物品，必定包含{tag}词缀（同类更常见）",
            "reforge" when tag is not null => $"重铸稀有物品，必定包含{tag}词缀",
            "upgrade" when a == "magic" && b is "2" or "3" or "4" && c == "high" => $"升级魔法物品为稀有，含 {b} 条高阶词缀",
            "upgrade" when a == "magic" && b is "2" or "3" or "4" => $"升级魔法物品为稀有，含 {b} 条词缀",
            "upgrade" when a == "normal" && b is "1" or "2" => $"升级普通物品为魔法，含 {b} 条高阶词缀",
            "upgrade" when a == "best" => "升级普通物品为魔法或稀有（十次取最佳）",
            "fracture" when a is "prefix" or "prefixes" => "分裂一条随机前缀（需至少 3 条前缀）",
            "fracture" when a is "suffix" or "suffixes" => "分裂一条随机后缀（需至少 3 条后缀）",
            "fracture" when a.Length == 0 => "分裂一条随机词缀（需至少 5 条词缀）",
            _ => null,
        };
    }

    string LocalizeHarvestMenu(Player player, string[] menu)
    {
        if (!IsZh(player)) return string.Join("\n", menu);
        var sb = new System.Text.StringBuilder(menu.Length * 40);
        for (int i = 0; i < menu.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            string line = menu[i];
            int bar = line.IndexOf('|');
            if (bar <= 0)
            {
                sb.Append(line);
                continue;
            }
            string args = line[..bar];
            string label = TranslateHarvestCraftZh(args) ?? line[(bar + 1)..];
            sb.Append(args).Append('|').Append(label);
        }
        return sb.ToString();
    }
}
