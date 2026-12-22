using System.Text.Json;

namespace LocalExile.Mods.ExpandedCurrencies.Client;

/// <summary>
/// Runtime display strings for <see cref="ExpandedCurrenciesClientMod"/> (English default + Simplified Chinese),
/// switched manually via Waypoint's <c>language</c> setting or <c>/ec lang [en|zh]</c>.
/// </summary>
internal static class ExpandedCurrenciesUiText
{
    public static readonly string[] CategoriesZh =
        ["全部", "模组通货", "杜卡特", "特殊", "侦察报告", "符文", "预兆", "纹身"];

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
    /// <c>CountsUpdate</c> arrives (used for LECE <c>Options &gt; Input</c> keybind label and initial button).
    /// Defaults to English when not explicitly set.</summary>
    public static string ReadInitialLang(string modDirectory)
    {
        try
        {
            // Expected layout: <LocalExileRoot>/Client/Mods/expandedcurrencies -> <LocalExileRoot>/data/mods/expandedcurrencies.json
            var dir = Directory.GetParent(modDirectory)?.Parent?.Parent;
            if (dir is not null)
            {
                string cfg = Path.Combine(dir.FullName, "data", "mods", "expandedcurrencies.json");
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
        ? "扩展通货仓库：打开 / 关闭面板"
        : "Expanded Currencies: toggle panel";

    public static string CurrencyTabButton(string lang, int storedKinds)
    {
        string baseLabel = IsZh(lang) ? "扩展通货" : "Expanded";
        return storedKinds > 0 ? $"{baseLabel} ({storedKinds})" : baseLabel;
    }

    public static string CategoryDisplay(string lang, int index, string[] categoriesEn) =>
        IsZh(lang) && index >= 0 && index < CategoriesZh.Length
            ? CategoriesZh[index]
            : categoriesEn[index];

    public static string CategoryDisplayByName(string lang, string category, string[] categoriesEn)
    {
        if (!IsZh(lang)) return category;
        if (category.Equals("Stored", StringComparison.OrdinalIgnoreCase)) return "已存";
        for (int i = 0; i < categoriesEn.Length && i < CategoriesZh.Length; i++)
        {
            if (string.Equals(categoriesEn[i], category, StringComparison.OrdinalIgnoreCase))
                return CategoriesZh[i];
        }
        return category;
    }
}
