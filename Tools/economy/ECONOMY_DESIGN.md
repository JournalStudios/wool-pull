# wool-pull — Coin Economy (core, no ads / no IAP)

Author: senior economy design pass, 2026-12-21. Backed by `Tools/economy/economy_sim.py`
(results: `economy_results.txt`, chart: `economy_chart.svg` — matplotlib is not installed, so no PNG).
Sim inputs are the Level Book's **bot** fail rates, not live data: re-run with real per-level fail rates once analytics exist.

## 1. Goals
1. **Generous early** — nothing to pay for until the first real wall (L15); 3 free of each power-up.
2. **Tension at the spikes** — a Hard / Super fail costs something real (a revive ≈ 7 normal wins), but the wall pays most of it back when beaten.
3. **Coins always meaningful** — every coin buys progress (revive, power-up, lives); no price inflation is needed because endless mode repeats L20-50.
4. **No softlock** — 0 coins + 0 lives = wait ≤ 30 min for a life; revive and RETRY are always on the screen. No coin-gated progress.
5. **Minimal code** — almost everything is ScriptableObject data; the one real feature is the after-6-slots revive.

## 2. The decisions, one by one

**Start coins 150 (unchanged).** Exactly one revive, so the very first fail of a player's life can be rescued. The sim shows start coins barely matter after L10 (players hold ~390 by then with nothing to buy).

**Win rewards 20 / 60 / 100 (was 20 / 40 / 60).** Normal stays 20 (pacing of boosters per normal win is already on target). Hard and Super are where fails happen, so they carry the extra income: a Hard win refunds 40 % of revive 1, a Super win two thirds. This is "the wall pays its own toll": the player who paid to get through is paid back on the win screen, the one who won first try feels rich. Of the 7 variants swept (§5), this one hits the target band with the fewest changes:
average player — 94 % can afford revive 1 at the first spike fail, but only 76 % at *any* spike fail (not every fail), 10 % below 150 coins at L100 (today 23 %).
**Reward does not grow with level** (would need code): demand stops growing at L50 because levels 51+ re-use 20-50, and prices never inflate.

**Power-ups: Pick 120 / Shuffle 80 / +1 Slot 150, buy 1, 3 free at unlock (all unchanged).** = 6 / 4 / 7.5 normal wins; price follows strength (Shuffle is the weakest). "+1 Slot booster = revive 1 = 150" keeps one rule: *a slot costs 150 everywhere*. Sim: average player buys one every **5.4 normal wins**, rescuer every 5.7 (target 4-7). Purchases start around L31-40 when the 9 free ones run out — the early game stays free.

**Revive ladder — always offered, no cap, +100 per revive in the same run.**

| Revive # in this run | Price | Gives (rack < 6 slots) | Gives (rack already 6) |
|---|---|---|---|
| 1 | 150 | +1 rack slot (today) | **Make Room**: send back 3 |
| 2 | 250 | +1 slot | Make Room (3) |
| 3 | 350 | — (rack is 6 by now) | Make Room (3) |
| n | 150 + 100·(n-1), no cap | | Make Room (3) |

The counter resets when the level restarts (RETRY costs a life, so this cannot be farmed). Linear +100 is Sand Truck's ladder and the existing `EconomyConfig.RevivePrice` formula; step 150 tested identical (deep revives are rare: index 3+ is < 0.1 per player over 150 levels), so there is no reason to change it. Climbing price is self-limiting: the 4th revive costs 450 = 22 normal wins.

**After 6 slots: option (a) "Make Room — send back 3" (recommended).** The 3 most recently racked spools that still have cubes to pull fly back to the back of the tray (own column if it has room, else the shortest), keeping their remaining count → 3 free slots.
- vs (b) Magnet: one tap could solve a Super level for 400 coins (it ignores burial, the very thing Hard levels are built on), and it needs new pull-from-anywhere FX — more cost, breaks the Level Book's fail bands.
- vs (c) Free Shuffle + Pick: fails exactly when needed most (rack full, nothing can pull).
- Why 3, not 2: at 6 slots the player is already one slot past the base rack, so the jam is deeper; 3 free slots ≈ the room of a fresh 5-slot rack with 2 spools on it, and it reaches revive 2+ which costs ≥ 250. Count is a data field so it can be tuned.

**Lives 5 / 30 min / refill 800 (unchanged).** With always-on revives, lives are lost only on RETRY. Sim: lives lost per 20 levels 0.8 (average), sessions of 20 levels that ever hit 0 lives **4.2 % average, 9.3 % rescuer, 0.5 % careful** (today 8.1 / 14.3 / 0.7 %). Refill price had no measurable effect at 600 or 800 (nobody who can't afford revives buys it), so keep Sand Truck's 800: it is the hoarder's sink and the future ad/IAP gate.

**Rejected:** a +100 milestone chest every 10 levels (needs code) — sim shows it removes all tension (average median 835 coins at L150, 92 % of spike fails affordable). Daily gift / streak bonus / ads / coin packs = phase 2.

## 3. Sim model (summary)
3 types × 3000 players × levels 1-150; 20-level sessions with 30-min life regen on play time.
- Fail per attempt = bot rate on the odds scale × skill (careful 0.9, average 1.1, rescuer 1.25); each retry of a level ×0.85 odds (learning). Normal patch levels ramp 5→15 %, pictures 2 %.
- In trouble, owned power-ups are used (+1 Slot saves 55 %, Pick 45 %, Shuffle 30 %); at most one bought per run, keeping a reserve.
- Revive success 80 % (Hard/Super, = LevelLab.ReviveRate) / 92 % (normal), ×0.9 per further revive.
- careful: revive 1 on spikes only, hoards; average: revive 1 on spikes, 2nd only with spare coins; rescuer: every revive it can pay for.

## 4. Key results (PROPOSED, levels 15-150)

| | careful | average | rescuer |
|---|---|---|---|
| Median coins L30 / L50 / L100 / L150 | 880 / 1220 / 1620 / 2020 | 880 / 770 / 350 / 290 | 790 / 440 / 240 / 240 |
| Below 150 coins at L100 | 0 % | 11 % | 19 % |
| Spike fail: revive 1 affordable at first fail / any fail | 100 / 100 % | 94 / 77 % | 79 / 54 % |
| Failed spikes rescued by a revive | 84 % | 80 % | 66 % |
| Revives per 10 levels | 0.46 | 0.63 | 0.82 |
| Normal wins per power-up bought | 9.7 | 5.4 | 5.7 |
| 20-level sessions hitting 0 lives | 0.5 % | 4.2 % | 9.3 % |
| Net coins per 10 levels, L141-150 | +72 | −13 | +1 |

Sinks match sources from ~L100 on for spenders (equilibrium ~250-300 coins = one revive in the pocket). Today's numbers leave 23-37 % of spenders unable to revive at L100. Known gap: careful players hoard (2 000 at L150) — fine for a no-IAP build; phase-2 sinks (cosmetics, ad-free refills) should target them.

## 5. Variants swept (average player)
| Rewards | below 150 @L100 | afford at any spike fail | wins / power-up |
|---|---|---|---|
| 20/40/60 (today) | 23 % | 61 % | 6.6 |
| 20/50/80 | 19 % | 70 % | 6.0 |
| **20/60/100** | **10 %** | **76 %** | **5.4** |
| 25/50/75 | 15 % | 78 % | 5.3 |
| 25/60/90 | 10 % | 84 % (too loose) | 5.0 |
| +100 milestone | 0 % | 92 % (too loose) | 4.4 |

## 6. What changes — data vs code
**DATA-ONLY**
- `Data/Economy.asset` `_winReward` = 20, 60, 100.
- `Data/GameConfig.asset` `_maxRevivesPerLevel` = 99 (effectively unlimited; tooltip "0 = never" stays true).
- Everything else keeps its value (start, prices, step, lives).

**NEEDS CODE (small)**
1. `GameplayController.Revive()`: if `_rack.SlotCount < MaxBoosterRackSlots` → today's `AddRackSlotAndRelayout`; else `SendBackRacked(GameConfig Revive Send Back Count = 3)`. `AddRackSlotAndRelayout` has no cap, so today a revive after the +1 Slot power-up already makes a 7th, off-screen slot (existing bug), and uncapped revives would make it common: this must ship together with the data change above.
2. `SendBackRacked`: needs a "racked at" order on the rack; skip spools that are full/popping; cancel their pulls/threads; keep counts (both halves of a Double Colour); land at the back of the own column or the shortest; reuse `Spool.FlyTo`. Ice counters do not un-count. `LevelValidator` not affected.
3. Fail screen: second label/icon "MAKE ROOM" when the rack is at 6 (`FailScreen.Show` gets a bool from `GameplayController.ReviveAddsSlot`). The existing price, shake, coin-bar punch and "NOT ENOUGH COINS!" toast already work per revive index.
4. Cheat menu: "Fail at 6 slots" to QA Make Room.

## 7. Final numbers (copy these)

| Setting | Asset / field | Value | Change |
|---|---|---|---|
| Start coins | Economy `_startCoins` | 150 | — |
| Win reward normal / hard / super | Economy `_winReward` | 20 / 60 / 100 | was 20/40/60 |
| Revive price 1st / step | Economy `_revivePrice` / `_revivePriceStep` | 150 / +100 (150, 250, 350, …) | — |
| Revives per level | GameConfig `_maxRevivesPerLevel` | 99 (no cap) | was 1 |
| Revive at 6 slots | GameConfig `Revive Send Back Count` (new) | Make Room: 3 spools back | code |
| Pick / Shuffle / +1 Slot price | BoosterCatalog `_price` | 120 / 80 / 150 | — |
| Buy amount / free at unlock | BoosterCatalog | 1 / 3 | — |
| Unlock levels | BoosterCatalog | 3 / 8 / 16 | — |
| Lives max / regen / refill | LivesConfig | 5 / 30 min / 800 | — |

## Implementation notes (engineer, 2026-12-18)
- Manager verdict: APPROVED WITH CHANGES; numbers above as signed off (win 20 / 60 / 100, revive 150 + 100·(n-1), no cap).
- MAKE ROOM gate (`make_room_check.txt`): at 6 slots a sensible player loses 0-19 % of Hard / Super games; after ONE Make Room the same player really wins 100 % (3 back) / 99 % (2 back) -> above the 90 % line, so **Revive Send Back Count = 2**. Make Room normally first appears as the 2nd revive in a level (250 coins).
- 7th-slot bug fixed: every rack-slot add is clamped at 6.
