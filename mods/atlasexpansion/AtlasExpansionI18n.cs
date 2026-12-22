using System.Collections.Concurrent;
using LocalExile.AtlasExpansion;

public sealed partial class AtlasExpansionMod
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

    string LocalizeBranchName(Player player, ExpansionBranch branch)
    {
        if (!IsZh(player)) return branch.Name;
        return branch.Id.ToLowerInvariant() switch
        {
            CrucibleBranch.BranchId => "熔炉",
            _ => branch.Name,
        };
    }

    string LocalizeBranchDescription(Player player, ExpansionBranch branch)
    {
        if (!IsZh(player)) return branch.Description;
        return branch.Id.ToLowerInvariant() switch
        {
            CrucibleBranch.BranchId => "在任意赛季的地图中解锁熔炉锻台，提升锻台出现几率、熔炉经验、天赋树深度/阶位、晶洞掉落及惊喜熔炉词缀。",
            _ => branch.Description,
        };
    }

    string LocalizeNodeName(Player player, ExpansionNode node)
    {
        if (!IsZh(player)) return node.Name;
        return node.Id.ToLowerInvariant() switch
        {
            AtlasExpansionApi.HubNodeId => "异界枢纽",
            CrucibleBranch.EnableNodeId => "觉醒熔炉",
            "crucible_spawn_1" => "熔岩脉络 I",
            "crucible_spawn_2" => "熔岩脉络 II",
            "crucible_spawn_3" => "熔岩脉络 III",
            "crucible_spawn_mastery" => "永恒锻台",
            "crucible_xp_1" => "精炼引导 I",
            "crucible_xp_2" => "精炼引导 II",
            "crucible_xp_mastery" => "泰坦熔炉",
            "crucible_quality_1" => "深层锻造 I",
            "crucible_quality_2" => "深层锻造 II",
            "crucible_quality_mastery" => "大师锻造",
            CrucibleBranch.ExcitingKeystoneId => "惊喜熔炉",
            _ => node.Name,
        };
    }

    string[] LocalizeNodeLines(Player player, ExpansionNode node)
    {
        if (!IsZh(player)) return node.Lines;
        int baseSpawn = Math.Clamp(_choices.CrucibleBaseSpawnChance, 1, 100);
        int keystoneCost = Math.Clamp(_choices.ExcitingKeystoneCost, 1, 30);
        return node.Id.ToLowerInvariant() switch
        {
            AtlasExpansionApi.HubNodeId =>
            [
                "扩张异界天赋树的核心。",
                "各大分支由此向外延伸——对应不同赛季或模组扩展。",
                "天赋分配共享当前异界天赋预设（I / II / III）的异界天赋点。",
                "重置任意节点消耗 1 点异界天赋重置点（撤回石）。"
            ],
            CrucibleBranch.EnableNodeId =>
            [
                "使你的地图在任意赛季中均可出现熔炉锻台",
                $"你的地图出现熔炉锻台的基础几率 +{baseSpawn}%",
                "即使日后取消分配，武器与盾牌的熔炉天赋树仍保持生效"
            ],
            "crucible_spawn_1" => ["你的地图出现熔炉锻台的几率 +15%"],
            "crucible_spawn_2" => ["你的地图出现熔炉锻台的几率 +15%"],
            "crucible_spawn_3" => ["你的地图出现熔炉锻台的几率 +20%"],
            "crucible_spawn_mastery" =>
            [
                "你的地图出现熔炉锻台的几率 +30%",
                "分配全部熔岩脉络节点后，每张地图必定出现熔炉锻台（100%）"
            ],
            "crucible_xp_1" => ["熔炉武器天赋树获得的经验提高 25%"],
            "crucible_xp_2" => ["熔炉武器天赋树获得的经验提高 25%"],
            "crucible_xp_mastery" =>
            [
                "熔炉武器天赋树获得的经验提高 50%",
                "搭配精炼引导节点时，总计获得 2 倍熔炉经验"
            ],
            "crucible_quality_1" =>
            [
                "新揭示的熔炉节点有 +25% 几率提升 1 个阶位",
                "熔炉锻台掉落火成晶洞与晶状晶洞的几率提高 30%"
            ],
            "crucible_quality_2" =>
            [
                "新揭示的熔炉节点有 +25% 几率提升 1 个阶位",
                "熔炉锻台掉落火成晶洞与晶状晶洞的几率提高 30%"
            ],
            "crucible_quality_mastery" =>
            [
                "新揭示的熔炉天赋树保底深度为 4（50% 几率达到深度 5）",
                "熔炉锻台掉落火成晶洞与晶状晶洞的几率提高 50%"
            ],
            CrucibleBranch.ExcitingKeystoneId =>
            [
                $"消耗 {keystoneCost} 点异界天赋点（需要安装 Exciting Items 模组）",
                "新揭示与合成的熔炉天赋树（包含传奇武器与盾牌）可锻造出专属惊喜熔炉词缀",
                "原版熔炉词缀仍为主词缀池；惊喜词缀强度随天赋树深度递增：",
                "  • 第 1–2 列：强力通用强化",
                "  • 第 3–4 列：独特流派核心机制",
                "  • 第 5 列：附带真实代价的顶级关键天赋级效果"
            ],
            _ => node.Lines,
        };
    }
}
