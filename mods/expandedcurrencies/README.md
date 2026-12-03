# Expanded Currencies

> **Compatibility:** LocalExile `0.7.1-beta` or newer (standalone — zero dependencies)  
> **In-Game UI:** Optional LECE native stash panel (`expandedcurrencies.Client.dll`, SDK `>=1.3.0`) — full `/ec` chat fallback works without LECE  
> **Works with:** Quality of Life (Deposit All routes straight into Expanded Currencies) and Exciting Items (registers all 20+ custom orbs automatically)

A dynamic, mod-extensible virtual stash tab for unspecialized Path of Exile currencies (**Ducats, Scouting Reports, Runes, Omens, Tattoos, Recombinators, Reflecting Mists, Heist enchanting orbs**) and **all custom mod orbs**.

---

## In-Game UI Controls (LECE)

Open your **Currency Stash Tab** and click the **Expanded** button in the bottom-right corner (or bind `Expanded Currencies: toggle panel` in LECE):

| Action | Control |
| --- | --- |
| Withdraw 1 unit | `LMB` on currency slot |
| Withdraw 10 units | `Shift + LMB` |
| Withdraw 20 units | `Ctrl + LMB` |
| Withdraw up to 100 units (capped at stack size) | `Ctrl + Shift + LMB` |
| Deposit 1 stack from inventory / backpack | `RMB` on currency slot |
| Deposit all stacks of that currency | `Shift + RMB` on slot (or on the item in inventory while stash is open) |
| Quick-stash registered currency | `Ctrl + LMB` / `Ctrl + RMB` in personal stash (when `quickStash` is on) |
| Deposit all matching currencies | Click **Deposit All** button in the panel |

Includes live search, `Held: On/Off` filter, and category tabs (`All`, `Mod Orbs`, `Ducats`, `Special`, `Reports`, `Runes`, `Omens`, `Tattoos`).

---

## Commands (`/ec`)

Works with or without the LECE client plugin:

| Command | Description |
| --- | --- |
| `/ec` or `/ec status` | Show stored currency kinds, total units stored, and catalog size |
| `/ec deposit` | Deposit all matching currencies from your inventory and Wildwood backpack *(stash must be open)* |
| `/ec list [filter]` | List your stored currencies, optionally filtered by name or category |
| `/ec take <name> [count\|stack]` | Withdraw a currency into your inventory *(stash must be open)* |
| `/ec catalog [filter]` | Browse or search every currency registered with Expanded Currencies |

---

## Settings

| Setting | Default | Description |
| --- | --- | --- |
| `quickStash` | `true` | Automatically route `Ctrl+Click` on registered currencies in your personal stash into Expanded Currencies |
| `keep` | `[]` | Currency names to keep in your inventory during Deposit All |
