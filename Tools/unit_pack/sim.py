# Balance check: a Python copy of Battle.cs (random-skill AI on both sides), random 3v3 teams at
# equal level. Reports each monster's win rate; balance() nudges stats toward 50%.
import random, re
from collections import defaultdict

# key: (kind, target, power, magic, priority, stat, stages)
SKILLS = {
    'strike': ('dmg', 'one', 60, 0, 0), 'quick': ('dmg', 'one', 45, 0, 1), 'whirl': ('dmg', 'all', 32, 0, -1),
    'bolt': ('dmg', 'one', 62, 1, 0), 'thunderstorm': ('dmg', 'all', 40, 1, -1), 'firewhip': ('dmg', 'one', 56, 1, 0),
    'firestorm': ('dmg', 'all', 34, 1, -1), 'stomp': ('dmg', 'all', 26, 0, -1), 'iceshard': ('dmg', 'one', 52, 1, 0),
    'shadowbolt': ('dmg', 'one', 56, 1, 0), 'nightfall': ('dmg', 'all', 35, 1, -1), 'holylight': ('dmg', 'one', 56, 1, 0),
    'radiance': ('dmg', 'all', 35, 1, -1), 'thornlash': ('dmg', 'one', 56, 1, 0), 'blizzard': ('dmg', 'all', 35, 1, -1),
    'guard': ('guard', 'self', 0, 1, 2), 'taunt': ('taunt', 'self', 0, 1, 2), 'heal': ('heal', 'ally', 45, 1, 0),
    'healrain': ('heal', 'allies', 28, 1, -1),
    'ironwall': ('stat', 'self', 'def', 2), 'rage': ('stat', 'self', 'atk', 2), 'focus': ('stat', 'self', 'mag', 2),
    'paralyze': ('stat', 'one', 'spd', -2), 'meltarmor': ('stat', 'one', 'def', -2), 'roar': ('stat', 'all', 'atk', -1),
    'tailwind': ('stat', 'allies', 'spd', 1),
}
ST = ['atk', 'def', 'mag', 'res', 'spd']

ORIG = [
    ("f1_bromemk2", "Kim Giáp", 140, 32, 30, 10, 22, 38, ["strike", "taunt", "ironwall", "quick"]),
    ("f2_tier2general", "Tướng Lưỡi Hái", 105, 34, 20, 14, 16, 52, ["strike", "whirl", "rage", "quick"]),
    ("f3_grandmasternoshrak", "Lôi Sư", 100, 12, 18, 42, 30, 58, ["bolt", "thunderstorm", "paralyze", "focus"]),
    ("f4_maehvmk2", "Hỏa Ma", 110, 32, 22, 26, 20, 46, ["firewhip", "firestorm", "meltarmor", "strike"]),
    ("f5_megabrontodon", "Cự Long Thú", 140, 28, 34, 8, 24, 24, ["strike", "stomp", "taunt", "roar"]),
    ("f6_greatwhitenorth", "Băng Dực", 95, 18, 18, 30, 30, 54, ["iceshard", "heal", "healrain", "tailwind"]),
]


class M:
    __slots__ = ('id', 'hp', 'mx', 's', 'stg', 'sk', 'team', 'guard', 'taunt')

    def __init__(self, spec, level, team):
        f = 1 + 0.08 * (level - 1)
        self.id = spec[0]
        self.mx = self.hp = round(spec[2] * f)
        self.s = {k: round(v * f) for k, v in zip(ST, spec[3:8])}
        self.s['spd'] = min(100, self.s['spd'])
        self.stg = dict.fromkeys(ST, 0); self.sk = spec[8]; self.team = team; self.guard = False; self.taunt = 0

    def eff(self, k):
        s = self.stg[k]; f = (2 + s) / 2 if s >= 0 else 2 / (2 - s)
        return max(1, round(self.s[k] * f))


def fight(a, b, rng, level=6):
    teams = [[M(x, level, 0) for x in a], [M(x, level, 1) for x in b]]
    alive = lambda t: [m for m in teams[t] if m.hp > 0]
    for _ in range(60):
        acts = []
        for t in (0, 1):
            for m in alive(t):
                k = rng.choice(m.sk); sk = SKILLS[k]; tgt = None
                if sk[1] in ('one', 'ally'):
                    pool = valid(m, sk, alive)
                    tgt = min(pool, key=lambda x: x.hp) if pool else None
                acts.append((m, sk, tgt))
        acts.sort(key=lambda x: (-x[1][4] if x[1][0] != 'stat' else 0, -x[0].eff('spd'), rng.random()))
        for t in teams:
            for m in t: m.guard = False
        for m, sk, tgt in acts:
            if not alive(0) or not alive(1): break
            if m.hp <= 0: continue
            pool = valid(m, sk, alive)
            if sk[1] in ('one', 'ally'):
                tg = [tgt] if tgt in pool else pool[:1]
            else: tg = pool
            for t in tg:
                kind = sk[0]
                if kind == 'guard': t.guard = True
                elif kind == 'taunt': t.taunt = 2
                elif kind == 'stat': t.stg[sk[2]] = max(-3, min(3, t.stg[sk[2]] + sk[3]))
                elif kind == 'heal': t.hp = min(t.mx, t.hp + sk[2])
                else:
                    at = m.eff('mag' if sk[3] else 'atk'); df = t.eff('res' if sk[3] else 'def')
                    d = max(1, sk[2] * at // (at + df))
                    if t.guard: d = max(1, d // 2)
                    t.hp = max(0, t.hp - d)
        for t in teams:
            for m in t:
                if m.taunt > 0: m.taunt -= 1
        if not alive(1): return 0
        if not alive(0): return 1
    return rng.randint(0, 1)


def valid(m, sk, alive):
    tg = sk[1]
    if tg == 'one':
        foes = alive(1 - m.team); t = [f for f in foes if f.taunt > 0]
        return t or foes
    if tg == 'all': return alive(1 - m.team)
    if tg in ('ally', 'allies'): return alive(m.team)
    return [m]


def winrates(specs, n, rng):
    w, g = defaultdict(int), defaultdict(int)
    for _ in range(n):
        picks = rng.sample(specs, 6)
        r = fight(picks[:3], picks[3:], rng)
        for i, s in enumerate(picks):
            g[s[0]] += 1
            if (i < 3) == (r == 0): w[s[0]] += 1
    return {k: w[k] / g[k] for k in g}


def load_catalog(path='MonsterCatalog.cs'):
    rows = []
    for m in re.finditer(r'\("(\w+)", "([^"]+)", (\d+), (\d+), (\d+), (\d+), (\d+), (\d+), new\[\] \{ ([^}]*) \}\)', open(path, encoding='utf-8').read()):
        rows.append((m[1], m[2], *map(int, m.groups()[2:8]), [s.strip().strip('"') for s in m[9].split(',')]))
    return rows
