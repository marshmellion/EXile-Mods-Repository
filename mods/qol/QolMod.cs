using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

/// <summary>
/// Quality of life for the private play copy: deposit all, vendor a stash tab, sort the inventory, upgrade maps in the
/// map tab, bring the loot the filter shows to the player's feet, price lines on picking up currency, 65,000 stacks,
/// six sockets on small items, and the unique tab holding copies.
/// <para>The actions are asked for two ways: the LECE native client plugin over <c>HostRuleset</c> (<c>qol</c>
/// channel), or chat commands (<c>/qol ...</c>). They run on the player's next area tick, inside the game's frame, as
/// the game's own moves do.</para>
/// </summary>
public sealed partial class QolMod : IMod, IDisposable
{
    sealed record PriceChoices(bool Enabled = true, double MinimumChaos = 1, bool Standard = false,
        bool Remember = true, string PopupIcon = "orbs");
    sealed record LootChoices(int MaxItems = 250, bool Gold = true, bool AutoCollectGold = false,
        bool AutoRemoveHidden = false, bool AutoRemoveKeepUniques = true, bool AutoRemoveKeepGems = true,
        bool AutoStashCurrency = false, bool AutoStashFilterOnly = true, double AutoLootIntervalSeconds = 1.5,
        bool PlayerDropped = false, int LeaveWithin = 12, string FilterFolder = "", bool IgnoreFilter = false,
        bool MergeStacks = true);
    sealed record DepositChoices(string[] Keep, bool ShownTabLast = true, bool ChartLocker = true, bool SulphurToLocker = true);
    sealed record StashOpenChoices(bool DefaultLeftmost = true, bool ShiftOpensCurrency = true, bool CollapseTabList = true);
    sealed record RucksackChoices(bool Identify = true, bool Deposit = true, bool Sort = true);
    sealed record MapChoices(string[] Rarities, bool Corrupted = false, int Top = 16);
    sealed record KeybindChoices(
        string IdentifyGround = "F4",
        string Loot = "F5",
        string Sort = "F6",
        string Deposit = "F7",
        string Prices = "F11",
        string Hide = "F9",
        string Gems = "F10",
        string Identify = "",
        string IdentifyTab = "",
        string SortTab = "",
        string Vendor = "",
        string Maps = "");
    sealed record Choices(DepositChoices Deposit, LootChoices Loot, PriceChoices Prices, MapChoices Maps,
        int StackSize = 65000, bool UniqueCopies = true, bool VendorConfirm = true,
        RequirementChoices? Requirements = null, bool HarvestPanel = true, bool Toasts = true, bool ToastSounds = true,
        int ToastSeconds = 7, bool FreePortalKey = true,
        StashOpenChoices? StashOpen = null, RucksackChoices? Rucksack = null,
        KeybindChoices? Keybinds = null, string Language = "auto");

    Choices _choices = new(new(["Portal Scroll", "Scroll of Wisdom"]), new(), new(), new(["normal", "magic", "rare"]));
    Action<string> _log = _ => { };
    readonly QolNativeBridge _bridge = new();

    readonly ConditionalWeakTable<Player, PlayerState> _states = new();

    sealed class PlayerState
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> Asked = new();
        public double LastTick;
        public DateTime LastSeen;
        public string Message = "";
        public DateTime MessageAt;
        public DateTime VendorArmedUntil;
        public int VendorArmedTab = -1;
        public bool Prices = true;
        public long PendingGold;
        public int SawGroundGold;
        public object? AutoLootGround;
        public uint AutoLootSeenId;
        public string AutoLootFilterKey = "";
        public string LastFilterWarning = "";
        public DateTime NextAutoLootSweep;
        public DateTime LastPortalAt;
        public bool Busy;
        public DateTime NextWatch;
        // Pop-ups other mods ask for (localexile.qol.toast): the newest one shows, with its sound.
        public readonly object ToastLock = new();
        public string Toast = "";
        public string ToastSound = "";
        public DateTime ToastAt;
        public int ToastId;
    }

    // The Player object is new in every area, so the price switch is kept by character name (and saved, unless the
    // settings say otherwise): it no longer goes back to its default on each area change.
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _pricesOn = new(StringComparer.OrdinalIgnoreCase);
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _autoGoldOn = new(StringComparer.OrdinalIgnoreCase);
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _autoRemoveHiddenOn = new(StringComparer.OrdinalIgnoreCase);
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _autoStashCurrencyOn = new(StringComparer.OrdinalIgnoreCase);
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _rucksackIdentifyOn = new(StringComparer.OrdinalIgnoreCase);
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _rucksackDepositOn = new(StringComparer.OrdinalIgnoreCase);
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _rucksackSortOn = new(StringComparer.OrdinalIgnoreCase);
    string _pricesFile = "";

    bool RucksackIdentifyOn(Player player) =>
        _rucksackIdentifyOn.TryGetValue(player.Character.Name ?? "", out bool on) ? on : (_choices.Rucksack?.Identify ?? true);

    bool RucksackDepositOn(Player player) =>
        _rucksackDepositOn.TryGetValue(player.Character.Name ?? "", out bool on) ? on : (_choices.Rucksack?.Deposit ?? true);

    bool RucksackSortOn(Player player) =>
        _rucksackSortOn.TryGetValue(player.Character.Name ?? "", out bool on) ? on : (_choices.Rucksack?.Sort ?? true);

    PlayerState StateOf(Player player) => _states.GetValue(player, p =>
        new() { Prices = _pricesOn.TryGetValue(p.Character.Name ?? "", out bool on) ? on : _choices.Prices.Enabled });

    void SetPrices(Player player, PlayerState state, bool on)
    {
        state.Prices = on;
        _pricesOn[player.Character.Name ?? ""] = on;
        if (!_choices.Prices.Remember || _pricesFile.Length == 0) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_pricesFile)!);
            File.WriteAllText(_pricesFile, JsonSerializer.Serialize(_pricesOn.ToDictionary(k => k.Key, k => k.Value)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _log($"price switches not saved: {e.Message}"); }
    }

    void LoadPrices()
    {
        // Outside the mod's folder: a file changing there reloads the mod.
        _pricesFile = Path.GetFullPath(Path.Combine("data", "moddata", "qol", "prices.json"));
        if (!_choices.Prices.Remember || !File.Exists(_pricesFile)) return;
        try
        {
            if (JsonSerializer.Deserialize<Dictionary<string, bool>>(File.ReadAllText(_pricesFile)) is { } saved)
                foreach (var (name, on) in saved) _pricesOn[name] = on;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { _log($"price switches not read: {e.Message}"); }
    }

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        _choices = mod.Settings<Choices>();
        _log = mod.Log;
        SyncSettingsLabels(mod.Folder);
        LoadPrices();
        GameEvents.AreaTick.Add(id, GameEvents.Always(Tick));
        HookStashOpen(id);
        HookAutoGold(id);
        HookPriceWatch(id);
        // Any mod can show a toast in the LECE HUD: (player, text, virtual .ogg path or null).
        Action<Player, string, string?> toastHandler = (player, text, sound) =>
        {
            if (!_choices.Toasts) return;
            var state = StateOf(player);
            lock (state.ToastLock)
            {
                state.Toast = text;
                state.ToastSound = _choices.ToastSounds ? sound ?? "" : "";
                state.ToastAt = DateTime.UtcNow;
                state.ToastId++;
            }
            _bridge.InvalidateLastPush(player);
        };
        AppDomain.CurrentDomain.SetData("localexile.qol.toast", toastHandler);
        mod.Lifetime.Own(new Cleanup(() =>
        {
            if (ReferenceEquals(AppDomain.CurrentDomain.GetData("localexile.qol.toast"), toastHandler))
                AppDomain.CurrentDomain.SetData("localexile.qol.toast", null);
        }));
        GameEvents.Command(id, "qol",
            "/qol deposit | vendor | sort | sorttab | id | idtab | idground | maps | loot | filter | portal | open | recipes | rucksack [deposit|sort|id] [on|off] | autogold [on|off] | autohide [on|off] | autostash [on|off] | prices [on|off] | lang [auto|en|zh] | status (quality of life; LECE panels do the same)",
            async (player, args) =>
            {
                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "status";
                if (what == "rucksack" && args.Length > 1)
                {
                    what = args.Length > 2
                        ? $"rucksack-{args[1].ToLowerInvariant()}-{args[2].ToLowerInvariant()}"
                        : $"rucksack-{args[1].ToLowerInvariant()}";
                }
                else if (what is "prices" or "autogold" or "autohide" or "autostash" && args.Length > 1)
                {
                    what = what + "-" + args[1].ToLowerInvariant();
                }
                else if (what is "lang" or "language")
                {
                    what = args.Length > 1 ? "lang-" + args[1].ToLowerInvariant() : "lang";
                }
                Ask(player, what);
                await Task.CompletedTask;
            });
        GameEvents.Command(id, "open",
            "/open [map | <exact item name>] (activates non-Atlas Map Device slots via QoL)",
            (player, args) => ActivateMapDeviceAsync(player, args), "map");
        GameEvents.Command(id, "openmap",
            "/openmap [<exact item name>] (activates non-Atlas Map Device slots via QoL)",
            (player, args) => ActivateMapDeviceAsync(player, args));
        try { WriteStackPack(id, mod.Folder); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { mod.Log($"stack pack / overlay error: {e.Message}"); }
        LoadRequirements(mod);
        mod.Lifetime.Own(new Cleanup(CleanupOnUnload));
        Client.OnRuleset(id, QolNativeBridge.HostRulesetId, (channel, payload) =>
            _bridge.TryHandleRulesetAsync(channel, payload, Ask, (player, st, ch) =>
                _bridge.SendStateIfChangedAsync(st, ch, BuildStateJson(player, st.Prefs?.WantGems ?? false, st.Prefs?.WantCrafts ?? false))));
        GameEvents.PlayerLeaving.Add(id, (player, _) =>
        {
            _bridge.RemovePlayer(player);
            return Task.CompletedTask;
        });
        mod.Log($"native LECE bridge + chat fallback ready, stacks {_choices.StackSize}");
    }

    sealed class Cleanup(Action clean) : IDisposable { public void Dispose() => clean(); }

    void CleanupOnUnload()
    {
        DisposeRequirements();
        _bridge.Clear();
        _states.Clear();
        _watches.Clear();
    }

    public void Dispose() => CleanupOnUnload();

    void Ask(Player player, string what) => StateOf(player).Asked.Enqueue(what);

    void Tell(Player player, string text)
    {
        var state = StateOf(player);
        state.Message = text;
        state.MessageAt = DateTime.UtcNow;
        _ = Program.PlayerOf(player).Tell("QoL: " + text);
    }

    async Task ActivateMapDeviceAsync(Player player, string[]? args)
    {
        if (typeof(GameEvents).GetMethod("RequestMapDeviceActivation", [typeof(Player), typeof(string[])]) is { } reqOpen)
        {
            if (reqOpen.Invoke(null, [player, args]) is Task<bool> activated && !await activated)
                Tell(player, T(player,
                    "no openable non-Atlas item found in the Map Device",
                    "地图装置中未找到可开启的非异界地图物品"));
            return;
        }
        if (AppDomain.CurrentDomain.GetData("localexile.portals.openMap") is Func<Player, Task> openMapAction)
        {
            await openMapAction(player);
            return;
        }
        Tell(player, T(player,
            "open map requires a server with /open support (update and restart the server)",
            "开启地图需要服务端支持 /open 指令（请更新并重启服务端）"));
    }

    async Task Tick(Player player, double now)
    {
        if (!player.HasClient) return;
        var state = StateOf(player);
        state.LastSeen = DateTime.UtcNow;
        state.LastTick = now;
        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent) return;
        if (Interlocked.Read(ref state.PendingGold) > 0 || Volatile.Read(ref state.SawGroundGold) != 0)
            await FlushAutoGold(player, state);
        // The watches run ten times a second at most; the asked actions on every tick.
        var nowUtc = DateTime.UtcNow;
        if (nowUtc >= state.NextWatch)
        {
            state.NextWatch = nowUtc.AddMilliseconds(100);
            if (nowUtc >= state.NextAutoLootSweep && (AutoRemoveHiddenOn(player) || AutoStashCurrencyOn(player)))
            {
                double secs = Math.Clamp(_choices.Loot.AutoLootIntervalSeconds, 0.5, 10.0);
                state.NextAutoLootSweep = nowUtc.AddSeconds(secs);
                await SweepAutoLoot(player, state);
            }
            await WatchPrices(player, state);
            await RefillUniques(player);
        }
        if (!state.Busy)
        {
            while (state.Asked.TryDequeue(out string? what))
            {
                state.Busy = true;
                try { await Run(player, state, what); }
                catch (Exception e)
                {
                    _log($"{what} failed: {e}");
                    Tell(player, T(player, $"{what} failed: {e.Message}", $"执行 {what} 失败：{e.Message}"));
                }
                finally { state.Busy = false; }
            }
        }
        if (_bridge.TryGetState(player, out var bridgeState) && bridgeState.Channel is { } channel)
            await _bridge.SendStateIfChangedAsync(bridgeState, channel,
                BuildStateJson(player, bridgeState.Prefs?.WantGems ?? false, bridgeState.Prefs?.WantCrafts ?? false));
    }

    async Task Run(Player player, PlayerState state, string what)
    {
        int? tabOverride = null;
        int q = what.IndexOf('?');
        if (q >= 0)
        {
            string query = what[(q + 1)..];
            what = what[..q].ToLowerInvariant();
            foreach (string part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.StartsWith("tab=", StringComparison.OrdinalIgnoreCase) && int.TryParse(part[4..], out int parsed))
                    tabOverride = parsed;
            }
        }
        else
        {
            what = what.ToLowerInvariant();
        }
        switch (what)
        {
            case "deposit": await DepositAll(player, tabOverride); break;
            case "vendor": await VendorTab(player, state, tabOverride); break;
            case "sort": await SortInventory(player); break;
            case "sorttab": await SortTab(player, tabOverride); break;
            case "id":
            case "identify":
            case "idinv":
                await IdentifyInventory(player);
                break;
            case "idtab":
            case "identifytab":
                await IdentifyTab(player, tabOverride);
                break;
            case "idground":
            case "idloot":
            case "identifyground":
                await IdentifyGround(player);
                break;
            case "maps": await UpgradeMaps(player); break;
            case "loot": await BringLoot(player); break;
            case "filter":
            {
                var f = Filter(out string why, allowCache: false);
                state.AutoLootSeenId = 0;
                state.NextAutoLootSweep = default;
                Tell(player, f is not null
                    ? T(player,
                        $"filter active: {Path.GetFileName(f.Path)} ({f.BlockCount} blocks, re-sweeping ground)",
                        $"当前过滤器：{Path.GetFileName(f.Path)}（共 {f.BlockCount} 个规则块，正在重新扫描地面）")
                    : T(player,
                        $"no active filter: {why}",
                        $"未启用过滤器：{LocalizeFilterWhy(player, why)}"));
                break;
            }
            case "portal": await OpenFreePortal(player, state); break;
            case "open":
            case "openmap":
                await ActivateMapDeviceAsync(player, null);
                break;
            case "recipes":
            case "unlockrecipes":
            case "crafts":
            case "unlock":
                await UnlockAllCraftingRecipes(player);
                break;
            case "autogold":
            {
                bool next = !AutoCollectGoldOn(player);
                _autoGoldOn[player.Character.Name ?? ""] = next;
                if (next) Volatile.Write(ref state.SawGroundGold, 1);
                Tell(player, T(player, $"auto-collect gold {OnOff(player, next)}", $"自动拾取金币：{OnOff(player, next)}"));
                break;
            }
            case "autogold-on":
                _autoGoldOn[player.Character.Name ?? ""] = true;
                Volatile.Write(ref state.SawGroundGold, 1);
                Tell(player, T(player, "auto-collect gold on", "自动拾取金币：已开启"));
                break;
            case "autogold-off":
                _autoGoldOn[player.Character.Name ?? ""] = false;
                Tell(player, T(player, "auto-collect gold off", "自动拾取金币：已关闭"));
                break;
            case "autohide":
            {
                bool next = !AutoRemoveHiddenOn(player);
                _autoRemoveHiddenOn[player.Character.Name ?? ""] = next;
                if (next) { state.AutoLootSeenId = 0; state.NextAutoLootSweep = default; }
                Tell(player, T(player, $"auto-remove hidden loot {OnOff(player, next)}", $"自动清理隐藏掉落物：{OnOff(player, next)}"));
                break;
            }
            case "autohide-on":
                _autoRemoveHiddenOn[player.Character.Name ?? ""] = true;
                state.AutoLootSeenId = 0;
                state.NextAutoLootSweep = default;
                Tell(player, T(player, "auto-remove hidden loot on", "自动清理隐藏掉落物：已开启"));
                break;
            case "autohide-off":
                _autoRemoveHiddenOn[player.Character.Name ?? ""] = false;
                Tell(player, T(player, "auto-remove hidden loot off", "自动清理隐藏掉落物：已关闭"));
                break;
            case "autostash":
            {
                bool next = !AutoStashCurrencyOn(player);
                _autoStashCurrencyOn[player.Character.Name ?? ""] = next;
                if (next) { state.AutoLootSeenId = 0; state.NextAutoLootSweep = default; }
                Tell(player, T(player, $"auto-stash currency {OnOff(player, next)}", $"自动入库通货：{OnOff(player, next)}"));
                break;
            }
            case "autostash-on":
                _autoStashCurrencyOn[player.Character.Name ?? ""] = true;
                state.AutoLootSeenId = 0;
                state.NextAutoLootSweep = default;
                Tell(player, T(player, "auto-stash currency on", "自动入库通货：已开启"));
                break;
            case "autostash-off":
                _autoStashCurrencyOn[player.Character.Name ?? ""] = false;
                Tell(player, T(player, "auto-stash currency off", "自动入库通货：已关闭"));
                break;
            case "rucksack":
            {
                bool next = !(RucksackDepositOn(player) || RucksackSortOn(player));
                string ch = player.Character.Name ?? "";
                _rucksackDepositOn[ch] = next;
                _rucksackSortOn[ch] = next;
                Tell(player, T(player, $"rucksack deposit & sort {OnOff(player, next)}", $"副背包存仓与整理：{OnOff(player, next)}"));
                break;
            }
            case "rucksack-on":
            {
                string ch = player.Character.Name ?? "";
                _rucksackDepositOn[ch] = true;
                _rucksackSortOn[ch] = true;
                Tell(player, T(player, "rucksack deposit & sort on", "副背包存仓与整理：已开启"));
                break;
            }
            case "rucksack-off":
            {
                string ch = player.Character.Name ?? "";
                _rucksackDepositOn[ch] = false;
                _rucksackSortOn[ch] = false;
                Tell(player, T(player, "rucksack deposit & sort off", "副背包存仓与整理：已关闭"));
                break;
            }
            case "rucksack-deposit":
            {
                bool next = !RucksackDepositOn(player);
                _rucksackDepositOn[player.Character.Name ?? ""] = next;
                Tell(player, T(player, $"rucksack deposit {OnOff(player, next)}", $"副背包存仓：{OnOff(player, next)}"));
                break;
            }
            case "rucksack-deposit-on":
                _rucksackDepositOn[player.Character.Name ?? ""] = true;
                Tell(player, T(player, "rucksack deposit on", "副背包存仓：已开启"));
                break;
            case "rucksack-deposit-off":
                _rucksackDepositOn[player.Character.Name ?? ""] = false;
                Tell(player, T(player, "rucksack deposit off", "副背包存仓：已关闭"));
                break;
            case "rucksack-sort":
            {
                bool next = !RucksackSortOn(player);
                _rucksackSortOn[player.Character.Name ?? ""] = next;
                Tell(player, T(player, $"rucksack sort {OnOff(player, next)}", $"副背包整理：{OnOff(player, next)}"));
                break;
            }
            case "rucksack-sort-on":
                _rucksackSortOn[player.Character.Name ?? ""] = true;
                Tell(player, T(player, "rucksack sort on", "副背包整理：已开启"));
                break;
            case "rucksack-sort-off":
                _rucksackSortOn[player.Character.Name ?? ""] = false;
                Tell(player, T(player, "rucksack sort off", "副背包整理：已关闭"));
                break;
            case "rucksack-id":
            {
                bool next = !RucksackIdentifyOn(player);
                _rucksackIdentifyOn[player.Character.Name ?? ""] = next;
                Tell(player, T(player, $"rucksack identify {OnOff(player, next)}", $"副背包鉴定：{OnOff(player, next)}"));
                break;
            }
            case "rucksack-id-on":
                _rucksackIdentifyOn[player.Character.Name ?? ""] = true;
                Tell(player, T(player, "rucksack identify on", "副背包鉴定：已开启"));
                break;
            case "rucksack-id-off":
                _rucksackIdentifyOn[player.Character.Name ?? ""] = false;
                Tell(player, T(player, "rucksack identify off", "副背包鉴定：已关闭"));
                break;
            case "prices": SetPrices(player, state, !state.Prices); Tell(player, T(player, $"price popups {OnOff(player, state.Prices)}", $"物价弹窗：{OnOff(player, state.Prices)}")); break;
            case "prices-on": SetPrices(player, state, true); Tell(player, T(player, "price popups on", "物价弹窗：已开启")); break;
            case "prices-off": SetPrices(player, state, false); Tell(player, T(player, "price popups off", "物价弹窗：已关闭")); break;
            case "lang":
            {
                string active = ActiveLang(player);
                string cfg = ConfiguredLang(player);
                Tell(player, T(player,
                    $"language: {active} (mode: {cfg}). Use /qol lang auto|en|zh",
                    $"当前语言：{(active == "zh" ? "简体中文 (zh)" : "English (en)")}（模式：{cfg}）。可用 /qol lang auto|en|zh 切换"));
                break;
            }
            case "lang-auto":
                _langOverride.TryRemove(player.Character.Name ?? "", out _);
                _bridge.InvalidateLastPush(player);
                Tell(player, T(player,
                    $"language set to auto (active: {ActiveLang(player)})",
                    $"语言已设为自动检测（当前：{(IsZh(player) ? "简体中文" : "English")}）"));
                break;
            case "lang-en":
            case "lang-english":
                _langOverride[player.Character.Name ?? ""] = "en";
                _bridge.InvalidateLastPush(player);
                Tell(player, "language set to English (en)");
                break;
            case "lang-zh":
            case "lang-zh-cn":
            case "lang-cn":
            case "lang-chinese":
                _langOverride[player.Character.Name ?? ""] = "zh";
                _bridge.InvalidateLastPush(player);
                Tell(player, "语言已切换为简体中文 (zh)");
                break;
            case "status":
            {
                var activeFilter = Filter(out string filterWhy, allowCache: false);
                string filterInfo = activeFilter is not null
                    ? Path.GetFileName(activeFilter.Path)
                    : T(player, $"none ({filterWhy})", $"无（{LocalizeFilterWhy(player, filterWhy)}）");
                string activeLang = ActiveLang(player);
                Tell(player, T(player,
                    $"stash {(player.StashOpen ? "open" : "closed")}, price popups {(state.Prices ? "on" : "off")}, " +
                    $"auto-collect gold {(AutoCollectGoldOn(player) ? "on" : "off")}, " +
                    $"auto-remove hidden {(AutoRemoveHiddenOn(player) ? "on" : "off")}, " +
                    $"auto-stash currency {(AutoStashCurrencyOn(player) ? "on" : "off")} (filterOnly={_choices.Loot.AutoStashFilterOnly}), " +
                    $"rucksack (id={(RucksackIdentifyOn(player) ? "on" : "off")}, deposit={(RucksackDepositOn(player) ? "on" : "off")}, sort={(RucksackSortOn(player) ? "on" : "off")}), " +
                    $"filter={filterInfo}, lang={activeLang}, lece {(_bridge.TryGetState(player, out _) ? "connected" : "off")}",
                    $"仓库：{(player.StashOpen ? "已打开" : "未打开")}，物价弹窗：{OnOff(player, state.Prices)}，" +
                    $"自动拾取金币：{OnOff(player, AutoCollectGoldOn(player))}，" +
                    $"自动清理隐藏掉落：{OnOff(player, AutoRemoveHiddenOn(player))}，" +
                    $"自动入库通货：{OnOff(player, AutoStashCurrencyOn(player))}（仅过滤器显示={(_choices.Loot.AutoStashFilterOnly ? "是" : "否")}），" +
                    $"副背包（鉴定={OnOff(player, RucksackIdentifyOn(player))}，存仓={OnOff(player, RucksackDepositOn(player))}，整理={OnOff(player, RucksackSortOn(player))}），" +
                    $"过滤器={filterInfo}，语言={activeLang}，LECE={(_bridge.TryGetState(player, out _) ? "已连接" : "未连接")}"));
                break;
            }
            case var hc when hc.StartsWith("hc:", StringComparison.Ordinal):
                // A Harvest craft from the LECE Harvest panel, run by the harvestcrafts mod as /hc would.
                if (AppDomain.CurrentDomain.GetData("localexile.harvest.run") is Func<Player, string[], Task> craft)
                    await craft(player, hc[3..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
                else Tell(player, T(player, "the harvestcrafts mod is not loaded", "未加载 Classic Harvest Crafts (harvestcrafts) 模组"));
                break;
            default: Tell(player, T(player, $"unknown action \"{what}\"", $"未知指令“{what}”")); break;
        }
    }

    string BuildStateJson(Player player, bool wantGems, bool wantCrafts)
    {
        var state = StateOf(player);
        string tabType = "";
        if (player.StashOpen && !player.TradeStashOpen && !player.GuildStashOpen && player.Shop is null && player.Sale is null)
        {
            try
            {
                var stash = Game.PersonalStashOf(player);
                tabType = stash.TypeOf(stash.LastTab);
            }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException) { }
        }
        bool fresh = DateTime.UtcNow - state.MessageAt < TimeSpan.FromSeconds(6);
        bool toastFresh = DateTime.UtcNow - state.ToastAt < TimeSpan.FromSeconds(Math.Max(1, _choices.ToastSeconds));
        // The Harvest panel: the station holds an item (harvestcrafts), and the crafts once the panel asks (wantCrafts).
        bool station = _choices.HarvestPanel && AppDomain.CurrentDomain.GetData("localexile.harvest.station") is Func<Player, bool> atStation && atStation(player);
        string crafts = station && wantCrafts && AppDomain.CurrentDomain.GetData("localexile.harvest.crafts") is string[] menu
            ? LocalizeHarvestMenu(player, menu) : "";
        // The gem panel's text, only while it is open (wantGems): Exciting Items' alternate quality gems.
        string gems = "";
        if (wantGems)
            gems = AppDomain.CurrentDomain.GetData("localexile.altgems") is Func<Player, string[]> altGems
                ? (altGems(player) is { Length: > 0 } lines
                    ? string.Join("\n", lines)
                    : T(player, "No alternate quality gems in your backpack or sockets.", "你的背包或装备插槽中没有替换品质技能宝石。"))
                : T(player, "Exciting Items (with its legacy part) is not loaded: no alternate quality gems.", "未加载 Exciting Items 模组，无法查看替换品质技能宝石。");
        // Non-Atlas Map Device item ready to open via /open (e.g. invitation, Black Barya, Reliquary Key in scarab slots).
        string openMap = typeof(GameEvents).GetMethod("ResolveMapDeviceOpenableLabel", [typeof(Player)]) is { } resolveLabel
            ? resolveLabel.Invoke(null, [player]) as string ?? ""
            : AppDomain.CurrentDomain.GetData("localexile.portals.openMapReady") is Func<Player, string?> openReady
                ? openReady(player) ?? "" : "";
        openMap = LocalizeOpenMapLabel(player, openMap);

        var kb = _choices.Keybinds ?? new KeybindChoices();
        var buffer = new System.Buffers.ArrayBufferWriter<byte>(1024);
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteBoolean("connected", true);
            w.WriteString("lang", ActiveLang(player));
            w.WriteBoolean("prices", state.Prices);
            w.WriteBoolean("freePortalKey", _choices.FreePortalKey);
            w.WriteBoolean("collapseTabList", (_choices.StashOpen ?? new()).CollapseTabList);
            w.WriteString("tabType", tabType);
            w.WriteBoolean("vendorArmed", DateTime.UtcNow < state.VendorArmedUntil);
            w.WriteString("message", fresh ? state.Message : "");
            w.WriteString("toast", toastFresh ? state.Toast : "");
            w.WriteString("toastSound", toastFresh ? state.ToastSound : "");
            w.WriteNumber("toastId", state.ToastId);
            w.WriteString("gems", gems);
            w.WriteBoolean("harvest", station);
            w.WriteString("crafts", crafts);
            w.WriteString("openMap", openMap);
            w.WriteStartObject("keybinds");
            w.WriteString("identifyground", (kb.IdentifyGround ?? "F4").Trim());
            w.WriteString("loot", (kb.Loot ?? "F5").Trim());
            w.WriteString("sort", (kb.Sort ?? "F6").Trim());
            w.WriteString("deposit", (kb.Deposit ?? "F7").Trim());
            w.WriteString("prices", (kb.Prices ?? "F11").Trim());
            w.WriteString("hide", (kb.Hide ?? "F9").Trim());
            w.WriteString("gems", (kb.Gems ?? "F10").Trim());
            w.WriteString("identify", (kb.Identify ?? "").Trim());
            w.WriteString("identifytab", (kb.IdentifyTab ?? "").Trim());
            w.WriteString("sorttab", (kb.SortTab ?? "").Trim());
            w.WriteString("vendor", (kb.Vendor ?? "").Trim());
            w.WriteString("maps", (kb.Maps ?? "").Trim());
            w.WriteEndObject();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
