using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

public sealed partial class QolMod
{
    sealed record SettingText(string EnLabel, string ZhLabel, string? EnDesc = null, string? ZhDesc = null);

    const string KeybindHintEn = "Examples: F4, F11, Ctrl+Shift+G, Alt+E. Leave blank to unbind.";
    const string KeybindHintZh = "示例：F4、F11、Ctrl+Shift+G、Alt+E。留空表示不绑定。";

    static readonly Dictionary<string, SettingText> SettingsTexts = new(StringComparer.Ordinal)
    {
        ["language"] = new(
            "Language / 语言",
            "Language / 语言",
            "Display language for QoL chat messages, Waypoint settings, LECE in-game buttons, and panels. Auto selects Simplified Chinese when Chinese client data or OS UI is detected, otherwise English. Can also be switched per character with /qol lang [auto|en|zh].",
            "设置 QoL 聊天提示、Waypoint 设置面板、LECE 游戏内按钮与面板的显示语言。自动模式在检测到中文客户端数据或中文系统界面时自动启用简体中文，否则使用英文。也可在游戏内使用 /qol lang [auto|en|zh] 按角色实时切换。"),

        ["deposit"] = new("Deposit all", "一键存仓"),
        ["deposit.keep"] = new(
            "Items that stay in the inventory",
            "保留在背包中的物品",
            "By base type name.",
            "按物品基底名称填写（英文或当前客户端基底名）。"),
        ["deposit.shownTabLast"] = new(
            "The tab shown takes what no other tab does",
            "无法归类的物品存入当前打开的仓库页"),
        ["deposit.chartLocker"] = new(
            "Charts go into the Chart Locker",
            "海图优先存入海图柜",
            "The Allflame league's charts go into their tab of the Chart Locker (the Sovereign's deck) before any stash tab; a full locker tab leaves them for the stash.",
            "余烬赛季的海图会优先存入海图柜对应分页；若海图柜已满则转存普通仓库页。"),
        ["deposit.sulphurToLocker"] = new(
            "Dead Man's Sulphur goes into the Chart Locker",
            "亡者硫磺优先存入海图柜",
            "Off: Sulphur goes to the Currency tab like other currency. Voyages take Sulphur from the locker, the inventory or the stash either way.",
            "关闭后亡者硫磺会像其他通货一样存入通货仓库页。航行无论存放在海图柜、背包还是仓库都可正常消耗。"),

        ["rucksack"] = new("Rucksack (extra backpack)", "副背包（额外背包）"),
        ["rucksack.identify"] = new(
            "Identify items in Rucksack",
            "一并鉴定副背包物品",
            "When on, the Identify button and /qol id also identify items in your Rucksack.",
            "开启后，“鉴定背包”按钮与 /qol id 会同时鉴定副背包中的未鉴定物品。"),
        ["rucksack.deposit"] = new(
            "Deposit items from Rucksack",
            "一并存入副背包物品",
            "When on, Deposit all and /qol deposit also deposit items from your Rucksack (keeping items listed in deposit.keep). Can also be toggled with /qol rucksack deposit [on|off].",
            "开启后，“一键存仓”与 /qol deposit 会同时存入副背包中的物品（仍保留排除列表中的物品）。也可用 /qol rucksack deposit [on|off] 切换。"),
        ["rucksack.sort"] = new(
            "Sort items inside Rucksack",
            "一并整理副背包物品",
            "When on, the Sort button and /qol sort also stack and sort items inside your Rucksack grid (keeping items inside the Rucksack). Can also be toggled with /qol rucksack sort [on|off].",
            "开启后，“整理背包”按钮与 /qol sort 会同时合并堆叠并整理副背包内的物品（不会移出副背包）。也可用 /qol rucksack sort [on|off] 切换。"),

        ["loot"] = new("Bring loot", "地面掉落与吸取"),
        ["loot.maxItems"] = new("Most items brought at once", "单次最多吸取物品数量"),
        ["loot.gold"] = new("Bring gold too", "吸取掉落时一并吸取金币"),
        ["loot.mergeStacks"] = new(
            "Merge stackable items when bringing loot",
            "吸取掉落时自动合并同类堆叠",
            "When on, the Loot button combines separate stacks of the same currency, scroll, fragment, card, or gold into merged stacks at your feet.",
            "开启后，“吸取”按钮会将地面分散的同类通货、卷轴、碎片、命运卡或金币合并成整组堆叠到脚下。"),
        ["loot.autoCollectGold"] = new(
            "Auto-collect gold (no ground drops)",
            "自动拾取金币（不掉在地面）",
            "When on, gold never drops on the ground; any gold spawned from kills, chests, strongboxes, or encounters is collected directly into your stash with the gold popup. Can also be toggled with /qol autogold [on|off].",
            "开启后金币不再掉在地面，击杀、宝箱、保险箱或事件产出的金币会直接进入仓库并显示获得弹窗。也可用 /qol autogold [on|off] 切换。"),
        ["loot.autoRemoveHidden"] = new(
            "Auto-remove ground loot hidden by filter (except gold)",
            "自动清理被过滤器隐藏的地面物品（金币除外）",
            "When on, items that drop on the ground and do not match your active loot filter are automatically removed (gold, quest items, and items you dropped yourself are never removed). Does nothing if no loot filter is active. Can also be toggled with /qol autohide [on|off].",
            "开启后自动删除地面上被当前过滤器隐藏的掉落物（绝不删除金币、任务物品与手动丢弃的物品）。未启用过滤器时不生效。也可用 /qol autohide [on|off] 切换。"),
        ["loot.autoRemoveKeepUniques"] = new(
            "Never auto-remove hidden Unique items",
            "永不自动清理被隐藏的传奇装备",
            "When on, Unique items hidden by your loot filter are spared from auto-removal and stay on the ground.",
            "开启后，即使传奇装备被过滤器隐藏也不会被自动清理，会保留在地面。"),
        ["loot.autoRemoveKeepGems"] = new(
            "Never auto-remove hidden Skill/Support Gems",
            "永不自动清理被隐藏的技能/辅助宝石",
            "When on, Active and Support Skill Gems hidden by your loot filter are spared from auto-removal and stay on the ground.",
            "开启后，即使技能宝石或辅助宝石被过滤器隐藏也不会被自动清理，会保留在地面。"),
        ["loot.autoStashCurrency"] = new(
            "Auto-stash dropped currency, fragments & scarabs",
            "自动入库掉落的通货、碎片与圣甲虫",
            "When on, currency-style drops (orbs, scrolls, fragments, scarabs, essences, fossils, resonators, oils, catalysts, splinters, breachstones, delirium orbs, divination cards, incubators, vault keys) are automatically picked up and deposited into matching stash tabs when they drop in your area. Items you dropped yourself are left alone, and anything that does not fit stays on the ground. Can also be toggled with /qol autostash [on|off].",
            "开启后，地面掉落的通货类物品（通货、卷轴、碎片、圣甲虫、精华、化石、共振器、圣油、催化剂、裂片、裂隙石、惊悸迷雾玉、命运卡、孕育石、宝库钥匙等）会自动拾取并存入对应仓库页。手动丢弃的物品不受影响，仓库满时留在地面。也可用 /qol autostash [on|off] 切换。"),
        ["loot.autoStashFilterOnly"] = new(
            "Auto-stash only items shown by loot filter",
            "仅自动入库过滤器显示的物品",
            "When on (or whenever auto-remove hidden loot is on), auto-stash only picks up currency, fragments, scarabs, and divination cards shown by your active loot filter, leaving hidden items for auto-remove to cull.",
            "开启后（或开启自动清理隐藏掉落时），自动入库只会拾取当前过滤器显示的通货、碎片、圣甲虫与命运卡，被隐藏的物品留待自动清理处理。"),
        ["loot.autoLootIntervalSeconds"] = new(
            "Auto-loot / culling sweep interval (seconds)",
            "自动入库 / 清理扫描间隔（秒）",
            "How often auto-stash and auto-remove sweep newly dropped ground items in a single batched pass (default 1.5s to avoid combat stutter).",
            "自动入库与自动清理批量扫描新掉落物品的时间间隔（默认 1.5 秒，避免战斗卡顿）。"),
        ["loot.playerDropped"] = new("Bring items you dropped yourself", "吸取时包含自己手动丢弃的物品"),
        ["loot.leaveWithin"] = new("Leave items this close alone (cells)", "忽略角色附近多少格内的物品"),
        ["loot.filterFolder"] = new(
            "Loot filter folder",
            "物品过滤器目录",
            "Empty: Documents\\My Games\\Path of Exile.",
            "留空默认使用 Documents\\My Games\\Path of Exile。"),
        ["loot.ignoreFilter"] = new("Ignore the loot filter (bring everything)", "忽略物品过滤器（吸取地面全部物品）"),

        ["prices"] = new("Price popups", "拾取物价弹窗"),
        ["prices.enabled"] = new(
            "On when you log in",
            "登录时默认开启",
            "The LECE Prices button or /qol prices switches them; the switch stays as you set it for each character.",
            "可通过 LECE 物价按钮或 /qol prices 随时开关；每个角色的开关状态会独立保留。"),
        ["prices.minimumChaos"] = new(
            "Smallest worth shown as a game popup (chaos)",
            "触发物价弹窗的最低价值（混沌石）",
            "The game's own number popup shows whole numbers only, so 1 is the least it can show.",
            "游戏原生数值弹窗仅支持整数，因此最低有效值为 1。"),
        ["prices.popupIcon"] = new(
            "The popup's picture",
            "物价弹窗图标样式",
            "orbs: the game's Chaos Orb or Divine Orb picture, shrunk. gold: the gold coin the game shows when you pick up gold.",
            "orbs：使用缩小版混沌石/神圣石图标；gold：使用拾取金币时的原生金币图标。"),
        ["prices.standard"] = new(
            "Standard's prices instead of the current league's",
            "使用永久区物价而非当前赛季物价"),
        ["prices.remember"] = new(
            "Remember the Prices switch between sessions",
            "跨会话记住物价弹窗开关状态",
            "Off: each login starts as \"On when you log in\" says (the switch still holds across areas).",
            "关闭后每次登录都会按“登录时默认开启”重置（同次登录切图仍保持当前状态）。"),

        ["maps"] = new("Upgrade maps", "异界地图三合一"),
        ["maps.rarities"] = new("Maps that count", "参与三合一的地图稀有度"),
        ["maps.corrupted"] = new("Corrupted maps count", "允许已腐化地图参与三合一"),
        ["maps.top"] = new("Highest tier made", "最高合成到的地图阶级"),

        ["stackSize"] = new(
            "Stack size",
            "通货最大堆叠上限",
            "Every stackable item except divination cards and shards; written to content/stacks.json, applied on the next start. 1: the game's own sizes.",
            "修改除命运卡与碎片/裂片外所有可堆叠物品的上限（写入 content/stacks.json，下次启动生效）；填 1 则保持游戏原版上限。"),
        ["uniqueCopies"] = new(
            "The unique tab keeps copies",
            "传奇仓库页重复副本自动归档与补位",
            "A second copy goes to a quad tab \"Unique Copies\" and fills the unique tab's cell when you take the first out.",
            "重复的传奇装备会自动存入名为 \"Unique Copies\" 的大型仓库页；当你从传奇页取走原件时自动补入下一件副本。"),
        ["vendorConfirm"] = new("Vendor tab asks for a second press", "出售当前仓库页需二次点击确认"),
        ["freePortalKey"] = new(
            "Portal keybind requires no Portal Scroll",
            "按传送门快捷键免费开传送门（不消耗卷轴）",
            "When on, pressing PoE's own Use Portal Scroll keybind (from Options -> Input) opens a portal without needing or consuming a Portal Scroll in your inventory.",
            "开启后，直接按游戏设置（选项 → 按键）里的“使用传送卷轴”快捷键即可开启传送门，无需携带或消耗传送卷轴。"),

        ["keybinds"] = new(
            "Keybinds (LECE)",
            "快捷键设置（LECE）",
            "Customize QoL's LECE hotkeys (synced live in-game). Leave blank to unbind.",
            "自定义 QoL 的 LECE 游戏内快捷键（实时同步生效），留空表示不绑定。"),
        ["keybinds.identifyGround"] = new("Identify ground loot", "鉴定地面掉落", KeybindHintEn, KeybindHintZh),
        ["keybinds.loot"] = new("Bring loot", "吸取地面掉落", KeybindHintEn, KeybindHintZh),
        ["keybinds.sort"] = new("Sort inventory", "整理背包", KeybindHintEn, KeybindHintZh),
        ["keybinds.deposit"] = new("Deposit all", "一键存仓", KeybindHintEn, KeybindHintZh),
        ["keybinds.prices"] = new("Toggle price popups", "开关拾取物价弹窗", KeybindHintEn, KeybindHintZh),
        ["keybinds.hide"] = new("Hide/show QoL buttons", "隐藏/显示 QoL 按钮", KeybindHintEn, KeybindHintZh),
        ["keybinds.gems"] = new("Alternate-quality gems panel", "替换品质宝石面板", KeybindHintEn, KeybindHintZh),
        ["keybinds.identify"] = new("Identify inventory", "鉴定背包物品", KeybindHintEn, KeybindHintZh),
        ["keybinds.identifyTab"] = new("Identify stash tab", "鉴定当前仓库页", KeybindHintEn, KeybindHintZh),
        ["keybinds.sortTab"] = new("Sort stash tab", "整理当前仓库页", KeybindHintEn, KeybindHintZh),
        ["keybinds.vendor"] = new("Vendor stash tab", "出售当前仓库页", KeybindHintEn, KeybindHintZh),
        ["keybinds.maps"] = new("Upgrade maps (3-to-1)", "异界地图三合一", KeybindHintEn, KeybindHintZh),

        ["stashOpen"] = new(
            "Opening the stash",
            "打开仓库时的默认行为",
            "Controls which tab opens first and whether the stash tab list drawer starts collapsed.",
            "控制打开仓库时默认选中的仓库页，以及右侧仓库页列表抽屉是否自动收起。"),
        ["stashOpen.defaultLeftmost"] = new(
            "Default to leftmost tab",
            "默认打开最左侧仓库页",
            "Always open your personal stash on the leftmost visible tab (accounting for folders) instead of the last visited tab.",
            "打开个人仓库时总是切到最左侧可见仓库页（支持文件夹排序），而不是上次停留的页面。"),
        ["stashOpen.shiftOpensCurrency"] = new(
            "Hold Shift to open Currency tab",
            "按住 Shift 打开仓库时直达通货页",
            "When holding Shift while clicking your stash, open directly on your Currency tab.",
            "按住 Shift 点击仓库时直接跳转到你的通货仓库页。"),
        ["stashOpen.collapseTabList"] = new(
            "Start with tab list closed",
            "打开仓库时自动收起右侧页签列表",
            "Collapse the top-right stash tab list drawer automatically when opening the stash (LECE client mod).",
            "打开仓库时自动折叠右上角的仓库页列表抽屉（需要 LECE 客户端插件）。"),

        ["requirements"] = new(
            "Item restrictions",
            "装备与宝石穿戴限制解除",
            "Switches for the game's item restrictions. Items already shown keep their old level requirement until they are sent again (change area).",
            "控制游戏内装备/宝石的穿戴限制开关。界面上已显示的物品需在切图重新下发后刷新等级需求显示。"),
        ["requirements.noLevel"] = new(
            "No level requirements",
            "无视等级需求",
            "You can equip items, abyss jewels, charms and tinctures above your level, and they work (their mods, socketed jewels and gems count). Gems keep their own level requirements.",
            "可穿戴高于角色等级的装备、深渊珠宝、护符与酊剂并正常生效（词缀与插槽内珠宝/宝石均有效）。技能宝石仍保留自身等级需求。"),
        ["requirements.noStrength"] = new(
            "No strength requirements",
            "无视力量需求",
            "Gear, and gems with the switch below, need no strength.",
            "装备（及开启下方“包含宝石”后的技能宝石）不再需要力量属性。"),
        ["requirements.noDexterity"] = new(
            "No dexterity requirements",
            "无视敏捷需求",
            "Gear, and gems with the switch below, need no dexterity.",
            "装备（及开启下方“包含宝石”后的技能宝石）不再需要敏捷属性。"),
        ["requirements.noIntelligence"] = new(
            "No intelligence requirements",
            "无视智慧需求",
            "Gear, and gems with the switch below, need no intelligence.",
            "装备（及开启下方“包含宝石”后的技能宝石）不再需要智慧属性。"),
        ["requirements.gems"] = new(
            "Gems too",
            "属性限制解除同时作用于宝石",
            "The attribute switches also count for gems. Private build only: elsewhere the server still turns a gem's skill off when the attribute is short.",
            "上述力/敏/智无视开关同时适用于技能宝石。"),
        ["requirements.anyHands"] = new(
            "Any weapon pair",
            "解除主副手武器搭配限制",
            "Private build: a bow with a shield, a quiver without a bow, a two-handed weapon with something in the off hand. The client may still refuse some on its side.",
            "允许跨规则主副手组合（如弓配盾、无弓带箭袋、双手武器配副手等；部分组合客户端侧可能仍会拦截）。"),
        ["requirements.twoHandedOffHand"] = new(
            "Two-handed weapons in the off hand",
            "允许副手装备双手武器（双持双手）",
            "Private build: wield two two-handed weapons (only the main hand's is drawn on the character). The client may still refuse.",
            "允许副手装备双手武器实现双持双手（角色模型仅绘制主手武器；客户端侧可能仍有部分限制）。"),

        ["harvestPanel"] = new(
            "Harvest panel",
            "庄园工艺快捷面板",
            "While the Horticrafting Station holds an item, the LECE Harvest panel shows the classic Harvest crafts (harvestcrafts mod) to pick from, with a Craft button.",
            "当庄园工艺台放入物品时，自动弹出 LECE 经典庄园工艺面板（配合 Classic Harvest Crafts 模组），可直接点选制作。"),
        ["toasts"] = new(
            "Pop-ups from other mods",
            "显示其他模组的浮动通知弹窗",
            "Such as Cosmetic Drops showing what you unlocked.",
            "例如显示 Cosmetic Drops 等模组发送的解锁通知弹窗。"),
        ["toastSounds"] = new("Play their sounds", "播放浮动通知提示音"),
        ["toastSeconds"] = new("How long a pop-up shows (seconds)", "浮动通知显示时长（秒）"),
    };

    static readonly Dictionary<string, Dictionary<string, (string En, string Zh)>> OptionTexts = new(StringComparer.Ordinal)
    {
        ["language"] = new(StringComparer.Ordinal)
        {
            ["auto"] = ("Auto (detect client / system) / 自动检测", "自动检测（按客户端或系统语言） / Auto"),
            ["en"] = ("English", "English（英文）"),
            ["zh"] = ("简体中文（opcck汉化）", "简体中文（opcck汉化）"),
        },
        ["maps.rarities"] = new(StringComparer.Ordinal)
        {
            ["normal"] = ("Normal", "普通"),
            ["magic"] = ("Magic", "魔法"),
            ["rare"] = ("Rare", "稀有"),
        },
    };

    sealed record CommandText(string EnDesc, string ZhDesc, string EnCategory, string ZhCategory);

    const string ManifestNameEn = "Quality of Life";
    const string ManifestNameZh = "游戏体验优化(Quality of Life)";
    const string ManifestDescEn = "All-in-one Quality of Life suite for mapping, looting, stash organisation, mass identifying, currency price popups, and 65,000 stack sizes, with optional native LECE in-game panels.";
    const string ManifestDescZh = "一站式游戏体验优化套件：涵盖刷图吸取、智能存仓整理、批量鉴定、通货拾取物价弹窗、65,000 堆叠上限，并支持原生 LECE 游戏内快捷按钮与面板。";

    static readonly Dictionary<string, CommandText> CommandTexts = new(StringComparer.Ordinal)
    {
        ["/qol status"] = new(
            "Show active QoL toggles, current loot filter, stash state, and LECE connection status.",
            "显示当前 QoL 开关状态、物品过滤器、仓库状态与 LECE 连接状态。",
            "General", "常规"),
        ["/qol deposit"] = new(
            "Smart-deposit inventory items (and Rucksack items when enabled) into Special Tabs, affinity tabs, category tabs, or the open tab (Default hotkey: F7).",
            "将背包（及开启后的副背包）物品智能存入专属仓库页、亲和页、分类页或当前打开的仓库页（默认快捷键：F7）。",
            "Stash", "仓库"),
        ["/qol vendor"] = new(
            "Vendor every item in the currently open stash tab (press twice to confirm when vendorConfirm is enabled).",
            "一键出售当前打开仓库页中的全部物品（开启二次确认时需连续执行两次）。",
            "Stash", "仓库"),
        ["/qol sort"] = new(
            "Stack and sort items in your inventory (and Rucksack grid when enabled) (Default hotkey: F6).",
            "合并堆叠并整理背包（及开启后的副背包）物品（默认快捷键：F6）。",
            "Inventory", "背包"),
        ["/qol sorttab"] = new(
            "Sort and compact items inside the currently open stash tab.",
            "整理并紧凑排列当前打开仓库页中的物品。",
            "Stash", "仓库"),
        ["/qol id"] = new(
            "Identify all unidentified items in your inventory and Rucksack (aliases: /qol identify, /qol idinv).",
            "鉴定背包与副背包中所有未鉴定物品（别名：/qol identify、/qol idinv）。",
            "Identify", "鉴定"),
        ["/qol idtab"] = new(
            "Identify all unidentified items in the currently open stash tab (alias: /qol identifytab).",
            "鉴定当前打开仓库页中所有未鉴定物品（别名：/qol identifytab）。",
            "Identify", "鉴定"),
        ["/qol idground"] = new(
            "Identify all filter-shown unidentified items on the ground in your current area (aliases: /qol idloot, /qol identifyground; Default hotkey: F4).",
            "鉴定当前区域地面上所有过滤器显示的未鉴定物品（别名：/qol idloot、/qol identifyground；默认快捷键：F4）。",
            "Identify", "鉴定"),
        ["/qol maps"] = new(
            "Perform 3-to-1 map upgrades inside the open Map Tab.",
            "在地图仓库页中批量执行异界地图三合一升阶。",
            "Stash", "仓库"),
        ["/qol loot"] = new(
            "Vacuum filter-shown ground loot and gold to your feet (Default hotkey: F5).",
            "将地面上过滤器显示的掉落物与金币吸取到脚下（默认快捷键：F5）。",
            "Loot", "掉落"),
        ["/qol filter"] = new(
            "Show the active PoE loot filter and re-sweep ground items immediately.",
            "查看当前生效的物品过滤器并立即重新扫描地面物品。",
            "Loot", "掉落"),
        ["/qol portal"] = new(
            "Open a town portal without needing or consuming a Portal Scroll (also works via PoE's Use Portal Scroll keybind).",
            "无需携带或消耗传送卷轴即可开启回城传送门（也可直接按游戏原生传送门快捷键）。",
            "Utilities", "实用工具"),
        ["/qol open"] = new(
            "Activate an openable non-Atlas Map Device item such as an invitation, Black Barya, or Reliquary Key (alias: /qol openmap).",
            "开启地图装置中可激活的非异界地图物品，如邀请、黑巴雅或圣物库钥匙（别名：/qol openmap）。",
            "Utilities", "实用工具"),
        ["/open [map|<exact item name>]"] = new(
            "Activate a non-Atlas Map Device item, optionally matching an exact item name.",
            "开启地图装置中的非异界物品，可指定精确物品名。",
            "Utilities", "实用工具"),
        ["/openmap [<exact item name>]"] = new(
            "Shortcut alias for /open to activate non-Atlas Map Device items.",
            "/open 的快捷别名，用于开启非异界地图装置物品。",
            "Utilities", "实用工具"),
        ["/qol recipes"] = new(
            "Unlock all Crafting Bench recipes for the current league and sync live (aliases: /qol crafts, /qol unlockrecipes, /qol unlock).",
            "解锁当前赛季全部工艺台配方并实时同步（别名：/qol crafts、/qol unlockrecipes、/qol unlock）。",
            "Utilities", "实用工具"),
        ["/qol prices [on|off]"] = new(
            "Toggle Chaos/Divine currency pickup price popups for this character (Default hotkey: F11).",
            "开关当前角色的通货拾取混沌石/神圣石物价弹窗（默认快捷键：F11）。",
            "Toggles", "功能开关"),
        ["/qol autogold [on|off]"] = new(
            "Toggle automatic direct-to-stash gold collection when gold drops.",
            "开关掉落金币自动直接入库。",
            "Toggles", "功能开关"),
        ["/qol autohide [on|off]"] = new(
            "Toggle automatic removal of ground items hidden by your loot filter (excluding gold, quest items, and items you dropped).",
            "开关自动清理被过滤器隐藏的地面掉落物（绝不清理金币、任务物品及手动丢弃物品）。",
            "Toggles", "功能开关"),
        ["/qol autostash [on|off]"] = new(
            "Toggle automatic pickup and stashing of dropped currency, fragments, scarabs, and other stackables.",
            "开关自动拾取并入库掉落的通货、碎片、圣甲虫等可堆叠物品。",
            "Toggles", "功能开关"),
        ["/qol rucksack [deposit|sort|id] [on|off]"] = new(
            "Toggle Rucksack support for deposit, sort, or identify individually (or deposit + sort together when sub-option is omitted).",
            "分别开关副背包的存仓、整理或鉴定支持（省略子项时同时开关存仓与整理）。",
            "Toggles", "功能开关"),
        ["/qol lang [auto|en|zh]"] = new(
            "Show or switch QoL display language (auto, English, or Simplified Chinese) for chat messages and LECE in-game UI.",
            "查看或实时切换 QoL 聊天提示与 LECE 游戏内界面的显示语言（auto/en/zh）。",
            "Toggles", "功能开关"),
    };

    static readonly JsonSerializerOptions SettingsWriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Updates <c>settings.json</c> and <c>mod.json</c> display texts in-place to match the active configured
    /// language (same pattern as <c>liveeconomy</c>'s <c>ShowLeague</c>). Writes to disk only when text actually changes
    /// so Gateway hot-reload never loops.</summary>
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
