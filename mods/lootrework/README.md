# Loot Rework (Fused 3.29 Parity Edition)

> **Compatibility:** LocalExile `0.7.1-beta` or newer (standalone — bundles `parity.json` and `cards.json`)  
> **Works with:** Exciting Items and other drop-modifying mods  
> **Replaces:** Standalone reweighting mods (`lootweights`, `currencyloot`, `itemquantity`, `itemrarity`) — use Loot Rework's settings instead

A complete PoE 3.29 parity loot overhaul fusing real drop-pool shares, 4-bucket IIQ/IIR isolation, T0–T5 unique tier parity, 104 restored endgame bases, Map Drop Equity, and full Rogue Exile gear drops.

---

## Highlights

- **4-Bucket IIQ/IIR Isolation:** Properly separates Player (diminishing returns, never applies to chests/strongboxes/maps), Area (linear), Monster (innate rarity + Rare `+15% IIQ / +30% IIR` per extra affix), and Party (`+23%` gear/cards, `+100%` currency, `+50%` unique chance per extra player).
- **Unique T0–T5 Parity:** 1,406 unique tier rows, 665 boss/league/corrupted locks, soft concave unique taper (prevents 100%-unique boss explosions), and natural 1–6 drop sockets.
- **104 Restored 3.29 Endgame Bases:** Unblocks *Royal Plate*, *Twilight Regalia*, *Necrotic Armour*, Maraketh weapons, Atlas bases (in maps), basic Jewels, and endgame flasks.
- **3.29 Currency & Global Rare Parity:** Calibrated Chaos/Divine/Exalted ratios, common scroll/orb pile batching, plus global rare drops (*Valdo's Puzzle Box*, *Voidborn Reliquary Key*, *Reflecting Mist*, *Forbidden Tome*, *Scrying Orb*).
- **Map & Card Parity:** Voidstone **Map Drop Equity** (`3^(tier-1)`), Originator-influenced T16 maps, area-weighted Divination Cards, all 12 Rare Monster hidden reward modifiers, and guaranteed full gear sets on Rogue Exiles.

---

## Commands (`/loot`)

| Command | Description |
| --- | --- |
| `/loot on` · `/loot off` | Toggle Loot Rework on or off until restart to compare against default server loot |
| `/loot sim <kills> [normal\|magic\|rare\|unique] [level]` | Simulate kills and print gear rarity, unique T0–T5 distribution, currency, global rares, cards, and rare rewards |
| `/loot stats` | Display your live session drop tallies |
| `/loot reset` | Reset your live session drop tallies |
| `/loot why` | Print the full 4-bucket IIQ/IIR breakdown of your last kill (player/area/monster/party multipliers, rare affixes, unique %, map equity %, card share) |

---

## Settings

Configured in Waypoint's Mods panel (`data/mods/lootrework.json`): ruleset (`3.29` / `3.30`), global quantity/rarity/currency/unique/card/map multipliers, Rogue Exile full-set options, and debug logging.
