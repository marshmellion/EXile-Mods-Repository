# State Control

> **Compatibility:** LocalExile `0.6.1-beta` through `0.7.1-beta`+ (standalone — works on its own)

The complete testing, build-prototyping, and stash-management toolkit (formerly *Save States* — older saves remain fully compatible). Every command starts with `/state` so it never clashes with other mods.

---

## Complete Command Reference (`/state`)

### Character & Stash Snapshots

| Command | Description |
| --- | --- |
| `/state save_character [name]` | Save your current character (level, XP, passives, gear, inventory, quests, waypoints) as `[name]` (default: `default`) |
| `/state load_character [name]` | Restore a saved character snapshot (returns to character select if currently playing it) |
| `/state saveall_characters [name]` | Save every character on your account as one snapshot set |
| `/state loadall_characters [name]` | Restore an entire saved set of characters |
| `/state save_stash [name]` | Save every tab and item of this league's stash |
| `/state load_stash [name]` | Restore a saved stash snapshot |
| `/state list` | List all saved characters, character sets, and stash snapshots |
| `/state delete character\|set\|stash <name>` | Delete a saved snapshot |

### Character Progression & Utility

| Command | Description |
| --- | --- |
| `/state level <1-100>` | Set your character's level immediately (grants or refunds passive points automatically) |
| `/state pantheon` | Unlock every Major and Minor Pantheon god with all vessel upgrades |
| `/state rename_character <new name>` | Rename your active character (3–23 letters, digits, `_` or `-`) |
| `/state make_characters [campaign]` | Create 21 level-100 characters (one per Ascendancy) with quest passives & 8 ascendancy points (`campaign` puts them in Karui Shores with epilogue flags & all waypoints) |

### Stash Building, Filling & Cleanup

| Command | Description |
| --- | --- |
| `/state fill_stash [amount]` | Fill Currency, Fragment, Essence, Divination, Delve, Blight, and Delirium tabs with `[amount]` per slot, add all Flasks, all Uniques (normal + `Unique worst rolls` + `Unique best rolls`), and all Gems (base + `20/20` by colour) |
| `/state add_tab <type> [count] [name]` | Add 1–50 stash tabs of any type (`normal`, `premium`, `quad`, `currency`, `map`, `fragment`, `essence`, `divination`, `unique`, `delve`, `blight`, `ultimatum`, `delirium`, `flask`, `gem`, `breach`) |
| `/state add_tab list` | List all supported stash tab types |
| `/state organise_stash confirm` | Build a clean 9-folder stash layout with colours, affinities, QoL Deposit-All category quads, and `Unique Copies` (alias: `organize_stash`; add `fresh` before `confirm` to wipe first) |
| `/state remove_tab <name>` | Remove stash tab(s) matching `<name>` |
| `/state remove_tab all confirm` | Remove all stash tabs and leave one empty premium tab named `Stash` |
| `/state clear_stash confirm` | Empty every item out of this league's stash (keeps tabs and gold) |
| `/state undo_stash` | Undo the last `load_stash`, `clear_stash`, `remove_tab`, or `organise_stash` |

---

## Settings

| Setting | Default | Description |
| --- | --- | --- |
| `fillAmount` | `1000` | Default quantity placed in each slot by `/state fill_stash` |
| `questPassivePoints` | `24` | Quest passive points granted by `/state make_characters` (22 quests + 2 bandits) |
