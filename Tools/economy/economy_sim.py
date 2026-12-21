"""
wool-pull coin economy simulation (Monte Carlo, levels 1-150, three player types).

    python Tools/economy/economy_sim.py            # proposed numbers vs today's numbers
    python Tools/economy/economy_sim.py --players 4000 --seed 7

Writes next to this file:
    economy_results.txt   - all tables (the numbers quoted in ECONOMY_DESIGN.md)
    economy_chart.png     - coin balance curves (only if matplotlib is installed)
    economy_chart.svg     - the same chart drawn with the standard library (always)

Inputs are the bot fail rates of the Level Book (simulated, NOT live data) - re-run with live
per-level fail rates once analytics exist. stdlib + numpy only.
"""
import argparse
import os
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))

# ------------------------------------------------------------------ levels (LevelBook.cs)
HARD = {9: 0.06, 15: 0.26, 25: 0.35, 35: 0.51, 45: 0.43}       # bot fail rate per attempt
SUPER = {19: 0.43, 29: 0.61, 39: 0.75, 49: 0.65}
PATCH_MEDIUM = {8, 14, 22, 28, 34, 37, 38, 46, 47, 48, 50}       # Medium tier, layered solids
# every other level 1-50 is a picture figure (Easy, or a picture Medium sitting at ~0 %)
EASY_FAIL = 0.02
ENDLESS_HARD = [25, 35, 45]
ENDLESS_SUPER = [29, 39, 49]
ENDLESS_OTHER = [n for n in range(20, 51) if n not in HARD and n not in SUPER]


def book_level(level, rng, last):
    """Level 51+ -> a level 20-50 (5th of each ten = HARD, 9th = SUPER; LevelManager.PrefabFor)."""
    if level <= 50:
        return level
    slot = level % 10
    pool = ENDLESS_HARD if slot == 5 else ENDLESS_SUPER if slot == 9 else ENDLESS_OTHER
    pick = pool[rng.integers(len(pool))]
    while pick == last and len(pool) > 1:
        pick = pool[rng.integers(len(pool))]
    return pick


def tier(book):
    return 2 if book in SUPER else 1 if book in HARD else 0          # 0 normal / easy


def bot_fail(book):
    if book in HARD:
        return HARD[book]
    if book in SUPER:
        return SUPER[book]
    if book in PATCH_MEDIUM:
        return 0.05 + 0.10 * (book - 5) / 45.0                       # Medium 5 -> 15 % over 5-50
    return EASY_FAIL


def play_seconds(book, level):
    base = 40.0 + 20.0 * (min(level, 50) - 1) / 49.0
    return base * (1.15 if tier(book) else 1.0)


# ------------------------------------------------------------------ economy configs
BOOSTERS = ("slot", "pick", "shuffle")                               # preference order in trouble
BOOSTER_SAVE = {"slot": 0.55, "pick": 0.45, "shuffle": 0.30}         # chance one use saves a doomed run
UNLOCK = {"pick": 3, "shuffle": 8, "slot": 16}

TODAY = dict(
    name="TODAY",
    start=150, win=(20, 40, 60),
    price={"pick": 120, "shuffle": 80, "slot": 150}, free=3, buy_amount=1,
    revive_base=150, revive_step=100, revive_cap=1,                  # GameConfig Max Revives Per Level 1
    lives=5, regen_min=30, refill=800, milestone=0,
)
PROPOSED = dict(
    name="PROPOSED",
    start=150, win=(20, 60, 100),                                    # only Hard / Super pay more
    price={"pick": 120, "shuffle": 80, "slot": 150}, free=3, buy_amount=1,
    revive_base=150, revive_step=100, revive_cap=None,               # no cap, +100 per revive
    lives=5, regen_min=30, refill=800, milestone=0,
)

# revive success: chance the level is won after this revive (k = 1, 2, ...).
# k=1 Hard/Super 0.80 = LevelLab.ReviveRate; easier levels recover more often.
# k>=2 at 6 slots = "Send back 3": frees 3 slots, a bit weaker each time (the player is deep in a jam).
def revive_success(t, k):
    base = 0.80 if t else 0.92
    return max(0.50, base * (0.90 ** (k - 1)))


# ------------------------------------------------------------------ player types
PLAYERS = {
    # skill   = multiplier on the bot's fail ODDS (1.0 = plays like LevelLab's sensible bot)
    # casual  = chance per level to fire a power-up without being in trouble (curiosity / speed)
    # uses    = power-ups this player throws at one doomed run (owned ones first, then buys at most ONE)
    # reserve = coins kept back when buying a power-up (money set aside for a revive)
    # refill_at = buys a lives refill at 0 lives only with at least this many coins (None = never)
    "careful": dict(skill=0.90, casual=0.02, uses=1, normal_trouble=False, reserve=400,
                    refill_at=1500),
    "average": dict(skill=1.10, casual=0.08, uses=2, normal_trouble=True, reserve=150,
                    refill_at=None),
    "rescuer": dict(skill=1.25, casual=0.12, uses=2, normal_trouble=True, reserve=150,
                    refill_at=750),
}
RETRY_LEARN = 0.85      # each retry of the same level multiplies the fail odds (the player learned the board)


def wants_revive(ptype, t, k, price, coins):
    """careful: only the first (cheap) revive, only on Hard / Super, keeps 50 back.
    average: revive 1 on a spike whenever affordable, on a normal level only when comfortable;
             revive 2 only on a spike with 50 to spare; never a 3rd.
    rescuer: any revive it can pay for."""
    if price > coins:
        return False
    if ptype == "careful":
        return t > 0 and k == 1 and coins - price >= 50
    if ptype == "average":
        if k == 1:
            return t > 0 or coins >= price + 100
        return k == 2 and t > 0 and coins >= price + 50
    return True


def odds_scale(pf, f):
    o = pf / (1.0 - pf) * f
    return o / (1.0 + o)


# ------------------------------------------------------------------ one player, levels 1..n
def simulate(cfg, ptype, n_levels, rng):
    p = PLAYERS[ptype]
    coins = cfg["start"]
    inv = {b: 0 for b in BOOSTERS}
    lives = cfg["lives"]
    regen_s = cfg["regen_min"] * 60.0
    session_clock, regen_clock, session_hit_zero = 0.0, 0.0, False
    last_book = 0

    bal = np.zeros(n_levels + 1)
    bal[0] = coins
    earned = np.zeros(n_levels + 1)
    sp_revive = np.zeros(n_levels + 1)
    sp_boost = np.zeros(n_levels + 1)
    sp_refill = np.zeros(n_levels + 1)
    st = dict(normal_wins=0, spike_any_fail=0, spike_any_afford=0, revives=0, revive_k=np.zeros(8), boosts_bought=0, boosts_used=0, life_lost=0,
              lives_out=0, refills=0, sessions=0, sessions_zero=0,
              spike_fail=0, spike_rescued=0, spike_rev_try=0, spike_afford=0, spike_levels=0,
              normal_fail=0, normal_afford=0, attempts=0, fails=0)

    def tick(seconds):
        nonlocal session_clock, regen_clock, lives
        session_clock += seconds
        if lives < cfg["lives"]:
            regen_clock += seconds
            while regen_clock >= regen_s and lives < cfg["lives"]:
                regen_clock -= regen_s
                lives += 1
        else:
            regen_clock = 0.0

    def buy(b, lvl):
        nonlocal coins
        price = cfg["price"][b]
        coins -= price
        sp_boost[lvl] += price
        inv[b] += cfg["buy_amount"]
        st["boosts_bought"] += 1

    def unlocked(b, lvl):
        return lvl >= UNLOCK[b]

    for lvl in range(1, n_levels + 1):
        if (lvl - 1) % 20 == 0:                                       # a new 20-level session, rested
            if lvl > 1:
                st["sessions"] += 1
                st["sessions_zero"] += session_hit_zero
            session_clock, regen_clock, session_hit_zero = 0.0, 0.0, False
            lives = cfg["lives"]
        for b in BOOSTERS:
            if lvl == UNLOCK[b]:
                inv[b] += cfg["free"]
        book = book_level(lvl, rng, last_book)
        last_book = book
        t = tier(book)
        pf = odds_scale(bot_fail(book), p["skill"])
        secs = play_seconds(book, lvl)
        spike = t > 0 and lvl >= 15
        first_fail_seen = False
        rev_tried = rescued = False
        st["spike_levels"] += spike

        # casual power-up use (not to save a run): spends stock, may trigger a purchase
        if rng.random() < p["casual"]:
            avail = [b for b in BOOSTERS if unlocked(b, lvl)]
            if avail:
                b = avail[rng.integers(len(avail))]
                if inv[b] == 0 and coins >= cfg["price"][b] + p["reserve"]:
                    buy(b, lvl)
                if inv[b] > 0:
                    inv[b] -= 1
                    st["boosts_used"] += 1
                    pf = odds_scale(pf, 0.85)                         # it helps a little

        won = False
        while not won:
            st["attempts"] += 1
            rack = 5
            doomed = rng.random() < pf
            pf = odds_scale(pf, RETRY_LEARN)                          # next try of this level is easier
            if doomed and (t > 0 or p["normal_trouble"]):
                uses, bought = 0, False
                for b in BOOSTERS:
                    if not doomed or uses >= p["uses"] or not unlocked(b, lvl):
                        continue
                    if b == "slot" and rack >= 6:
                        continue
                    if inv[b] == 0 and not bought and coins >= cfg["price"][b] + p["reserve"]:
                        buy(b, lvl)
                        bought = True
                    if inv[b] > 0:
                        inv[b] -= 1
                        uses += 1
                        st["boosts_used"] += 1
                        if b == "slot":
                            rack = 6
                        if rng.random() < BOOSTER_SAVE[b]:
                            doomed = False
            if not doomed:
                tick(secs)
                won = True
                break

            # ---- the run failed: Fail screen
            st["fails"] += 1
            tick(secs * 0.8 + 8.0)
            if spike:
                st["spike_any_fail"] += 1
                st["spike_any_afford"] += coins >= cfg["revive_base"]
            if not first_fail_seen:
                first_fail_seen = True
                if spike:
                    st["spike_fail"] += 1
                    st["spike_afford"] += coins >= cfg["revive_base"]
                elif lvl >= 15:
                    st["normal_fail"] += 1
                    st["normal_afford"] += coins >= cfg["revive_base"]
            k = 1
            while True:
                if cfg["revive_cap"] is not None and k > cfg["revive_cap"]:
                    break
                price = cfg["revive_base"] + cfg["revive_step"] * (k - 1)
                if not wants_revive(ptype, t, k, price, coins):
                    break
                coins -= price
                sp_revive[lvl] += price
                st["revives"] += 1
                st["revive_k"][min(k, 7)] += 1
                rev_tried = True
                if rng.random() < revive_success(t, k):
                    won = True
                    rescued = True
                    break
                k += 1
            if won:
                tick(secs * 0.3)
                break

            # ---- declined: RETRY costs a life
            lives -= 1
            st["life_lost"] += 1
            if lives <= 0:
                if p["refill_at"] is not None and coins >= max(p["refill_at"], cfg["refill"] + 150):
                    coins -= cfg["refill"]
                    sp_refill[lvl] += cfg["refill"]
                    st["refills"] += 1
                    lives = cfg["lives"]
                else:
                    st["lives_out"] += 1
                    session_hit_zero = True
                    lives = 1                                         # waits for the next life (30 min)
                    regen_clock = 0.0

        if spike and first_fail_seen:
            st["spike_rev_try"] += rev_tried
            st["spike_rescued"] += rescued
        st["normal_wins"] += t == 0
        reward = cfg["win"][t]
        if cfg["milestone"] and lvl % 10 == 0:
            reward += cfg["milestone"]
        coins += reward
        earned[lvl] += reward
        bal[lvl] = coins

    st["sessions"] += 1
    st["sessions_zero"] += session_hit_zero
    return bal, earned, sp_revive, sp_boost, sp_refill, st


def run(cfg, n_players, n_levels, seed):
    out = {}
    for i, ptype in enumerate(PLAYERS):
        rng = np.random.default_rng(seed + 1000 * i)
        B, E, R, Bo, Rf, S = [], [], [], [], [], []
        for _ in range(n_players):
            b, e, r, bo, rf, s = simulate(cfg, ptype, n_levels, rng)
            B.append(b); E.append(e); R.append(r); Bo.append(bo); Rf.append(rf); S.append(s)
        out[ptype] = dict(bal=np.array(B), earn=np.array(E), rev=np.array(R), boost=np.array(Bo),
                          refill=np.array(Rf), stats=S)
    return out


# ------------------------------------------------------------------ reporting
def per_block(arr, n_levels, block=10):
    m = arr.mean(axis=0)[1:]
    return [m[i:i + block].sum() for i in range(0, n_levels, block)]


def report(cfg, res, n_levels, n_players):
    L = []
    w = L.append
    w("=" * 92)
    w(f"CONFIG {cfg['name']}: start {cfg['start']}, win {cfg['win']}, prices {cfg['price']}, free {cfg['free']}, "
      f"revive {cfg['revive_base']} +{cfg['revive_step']} cap {cfg['revive_cap']}, lives {cfg['lives']} / "
      f"{cfg['regen_min']} min, refill {cfg['refill']}")
    w(f"{n_players} players per type, levels 1-{n_levels}")
    w("=" * 92)
    for ptype, r in res.items():
        S = r["stats"]
        tot = lambda k: sum(s[k] for s in S)
        bal = r["bal"]
        w(f"\n--- {ptype.upper()} ---")
        marks = [10, 15, 20, 30, 50, 75, 100, 150]
        w("balance after level   " + "".join(f"{m:>8}" for m in marks if m <= n_levels))
        for q, lab in ((10, "p10"), (50, "median"), (90, "p90")):
            w(f"  {lab:<20}" + "".join(f"{np.percentile(bal[:, m], q):>8.0f}" for m in marks if m <= n_levels))
        w(f"  share at < 150 coins " + "".join(f"{(bal[:, m] < 150).mean() * 100:>7.0f}%" for m in marks if m <= n_levels))
        e, rv, bo, rf = (per_block(r[k], n_levels) for k in ("earn", "rev", "boost", "refill"))
        w("per 10 levels (mean): earned / revives / power-ups / refills / net")
        for i in range(len(e)):
            w(f"  L{i * 10 + 1:>3}-{i * 10 + 10:<3}  {e[i]:6.0f} {rv[i]:8.0f} {bo[i]:9.0f} {rf[i]:8.0f} {e[i] - rv[i] - bo[i] - rf[i]:+7.0f}")
        npl = len(S)
        rk = sum(s["revive_k"] for s in S)
        w(f"revives bought per 10 levels      {tot('revives') / npl / n_levels * 10:.2f}   "
          f"(by index 1/2/3/4+: {rk[1] / npl:.1f} / {rk[2] / npl:.1f} / {rk[3] / npl:.1f} / {rk[4:].sum() / npl:.2f} per player)")
        bb = tot("boosts_bought") / npl
        w(f"power-ups bought per player       {bb:.1f}  (one per {tot('normal_wins') / npl / max(bb, 1e-9):.1f} normal wins); used {tot('boosts_used') / npl:.1f} (incl. {3 * len(BOOSTERS)} free)")
        sf = tot("spike_fail")
        w(f"hard spikes (Hard/Super, L15+): {tot('spike_levels') / npl:.1f} per player; failed at least once {sf / max(tot('spike_levels'), 1) * 100:.0f} %")
        w(f"  of those: could afford revive 1 at the first fail {tot('spike_afford') / max(sf, 1) * 100:.0f} %, bought a revive {tot('spike_rev_try') / max(sf, 1) * 100:.0f} %, "
          f"RESCUED by a revive {tot('spike_rescued') / max(sf, 1) * 100:.0f} %")
        w(f"  every fail on a spike (retries too): revive 1 affordable {tot('spike_any_afford') / max(tot('spike_any_fail'), 1) * 100:.0f} %; "
          f"spike fails per player {tot('spike_any_fail') / npl:.1f}")
        nf = tot("normal_fail")
        w(f"normal-level fails L15+: could afford revive 1 {tot('normal_afford') / max(nf, 1) * 100:.0f} %")
        w(f"fails per attempt {tot('fails') / tot('attempts') * 100:.1f} %, lives lost per 20 levels {tot('life_lost') / npl / n_levels * 20:.2f}, "
          f"sessions (20 levels) that hit 0 lives {tot('sessions_zero') / max(tot('sessions'), 1) * 100:.1f} %, refills bought {tot('refills') / npl:.2f}")
    return "\n".join(L)


def svg_chart(results, n_levels, path):
    W, H, pad = 980, 520, 60
    cols = {"careful": "#2a78b4", "average": "#2e9e5b", "rescuer": "#d0702a"}
    ymax = 0
    for res in results.values():
        for r in res.values():
            ymax = max(ymax, np.percentile(r["bal"], 50, axis=0).max())
    ymax = int(np.ceil(ymax / 250.0) * 250)
    sx = lambda x: pad + (W - 2 * pad) * x / n_levels
    sy = lambda y: H - pad - (H - 2 * pad) * y / ymax
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" font-family="sans-serif" font-size="12">',
         f'<rect width="{W}" height="{H}" fill="white"/>',
         f'<text x="{W / 2}" y="24" text-anchor="middle" font-size="15">Median coin balance by level (solid = PROPOSED, dashed = TODAY)</text>']
    for y in range(0, ymax + 1, 250):
        s.append(f'<line x1="{pad}" y1="{sy(y):.1f}" x2="{W - pad}" y2="{sy(y):.1f}" stroke="#e4e4e4"/>')
        s.append(f'<text x="{pad - 6}" y="{sy(y) + 4:.1f}" text-anchor="end" fill="#555">{y}</text>')
    for x in range(0, n_levels + 1, 10):
        s.append(f'<text x="{sx(x):.1f}" y="{H - pad + 18}" text-anchor="middle" fill="#555">{x}</text>')
    for hx in list(HARD) + list(SUPER) + [l for l in range(51, n_levels + 1) if l % 10 in (5, 9)]:
        s.append(f'<line x1="{sx(hx):.1f}" y1="{pad}" x2="{sx(hx):.1f}" y2="{H - pad}" stroke="#f3d6d6"/>')
    s.append(f'<line x1="{pad}" y1="{sy(150):.1f}" x2="{W - pad}" y2="{sy(150):.1f}" stroke="#b33" stroke-dasharray="2,3"/>')
    s.append(f'<text x="{W - pad}" y="{sy(150) - 4:.1f}" text-anchor="end" fill="#b33">revive 1 = 150</text>')
    for cname, res in results.items():
        dash = "" if cname == "PROPOSED" else ' stroke-dasharray="6,4"'
        for ptype, r in res.items():
            med = np.percentile(r["bal"], 50, axis=0)
            pts = " ".join(f"{sx(i):.1f},{sy(v):.1f}" for i, v in enumerate(med))
            s.append(f'<polyline points="{pts}" fill="none" stroke="{cols[ptype]}" stroke-width="2"{dash}/>')
    for i, (ptype, c) in enumerate(cols.items()):
        s.append(f'<rect x="{pad + 10 + i * 120}" y="{pad - 22}" width="14" height="4" fill="{c}"/>'
                 f'<text x="{pad + 30 + i * 120}" y="{pad - 16}">{ptype}</text>')
    s.append(f'<text x="{W / 2}" y="{H - 14}" text-anchor="middle" fill="#555">level (pink lines = Hard / Super)</text></svg>')
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(s))


def png_chart(results, n_levels, path):
    try:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
    except ImportError:
        return False
    cols = {"careful": "#2a78b4", "average": "#2e9e5b", "rescuer": "#d0702a"}
    fig, ax = plt.subplots(figsize=(11, 5.5))
    for cname, res in results.items():
        for ptype, r in res.items():
            ax.plot(np.percentile(r["bal"], 50, axis=0), color=cols[ptype],
                    ls="-" if cname == "PROPOSED" else "--", label=f"{cname} {ptype}")
    ax.axhline(150, color="#b33", ls=":")
    ax.set_xlabel("level"); ax.set_ylabel("median coins"); ax.legend(); ax.grid(alpha=.3)
    fig.tight_layout(); fig.savefig(path, dpi=110)
    return True


# alternatives the doc compares against (overrides on PROPOSED)
SWEEP = {
    "today's rewards 20/40/60, revive uncapped": dict(win=(20, 40, 60)),
    "rewards 20/50/80": dict(win=(20, 50, 80)),
    "PROPOSED 20/60/100": {},
    "rewards 25/50/75": dict(win=(25, 50, 75)),
    "rewards 25/60/90": dict(win=(25, 60, 90)),
    "PROPOSED + revive step 150": dict(revive_step=150),
    "PROPOSED + refill 600": dict(refill=600),
    "PROPOSED + milestone +100 every 10th level (needs code)": dict(milestone=100),
}


def sweep(n_players, n_levels, seed):
    L = ["=" * 92, f"SWEEP ({n_players} players per type): key numbers per variant", "=" * 92,
         "variant / type: median coins L150 | below 150 coins at L100 | revive 1 affordable at FIRST spike fail | "
         "at ANY spike fail | spike fails rescued | normal wins per power-up bought | 20-level sessions hitting 0 lives"]
    for name, ov in SWEEP.items():
        cfg = dict(PROPOSED); cfg.update(ov); cfg["name"] = name
        res = run(cfg, n_players, n_levels, seed)
        L.append(name)
        for pt, r in res.items():
            S = r["stats"]; n = len(S)
            t = lambda k: sum(x[k] for x in S)
            L.append(f"   {pt:<8} {np.median(r['bal'][:, n_levels]):6.0f} | {(r['bal'][:, min(100, n_levels)] < 150).mean() * 100:3.0f}% | "
                     f"{t('spike_afford') / max(t('spike_fail'), 1) * 100:3.0f}% | {t('spike_any_afford') / max(t('spike_any_fail'), 1) * 100:3.0f}% | "
                     f"{t('spike_rescued') / max(t('spike_fail'), 1) * 100:3.0f}% | {t('normal_wins') / max(t('boosts_bought'), 1):4.1f} | "
                     f"{t('sessions_zero') / max(t('sessions'), 1) * 100:4.1f}%")
    return "\n".join(L)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--players", type=int, default=3000)
    ap.add_argument("--levels", type=int, default=150)
    ap.add_argument("--seed", type=int, default=20261221)
    a = ap.parse_args()
    results, text = {}, []
    for cfg in (PROPOSED, TODAY):
        res = run(cfg, a.players, a.levels, a.seed)
        results[cfg["name"]] = res
        text.append(report(cfg, res, a.levels, a.players))
    text.append(sweep(max(300, a.players // 4), a.levels, a.seed + 99))
    out = "\n\n".join(text)
    print(out)
    with open(os.path.join(HERE, "economy_results.txt"), "w", encoding="utf-8") as f:
        f.write(out + "\n")
    svg_chart(results, a.levels, os.path.join(HERE, "economy_chart.svg"))
    if not png_chart(results, a.levels, os.path.join(HERE, "economy_chart.png")):
        print("\n(matplotlib not installed: PNG skipped, wrote economy_chart.svg instead)")


if __name__ == "__main__":
    main()
