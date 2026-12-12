# Python port of Battle.cs (M4 rules) for balance simulations. Mirrors the C# exactly where it
# matters: priority -> effective speed -> random order, taunt redirect, stages, guard, heal.
import random

STATS = ('atk', 'def', 'mag', 'res', 'spd')

def factor(s):
    return (2.0 + s) / 2.0 if s >= 0 else 2.0 / (2.0 - s)

def cs_round(x):
    # C# Math.Round = banker's rounding; Python round() is the same
    return int(round(x))

def scale(base, level):
    return cs_round(base * (1.0 + 0.08 * (max(1, level) - 1)))

class Mon:
    def __init__(self, spec, level, team, skills_db):
        self.name = spec['name']; self.team = team; self.level = level
        self.mx = scale(spec['hp'], level); self.hp = self.mx
        self.base = {k: scale(spec[k], level) for k in ('atk', 'def', 'mag', 'res')}
        self.base['spd'] = min(100, scale(spec['spd'], level))
        self.skills = [skills_db[k] for k in spec['skills']]
        self.stage = {k: 0 for k in STATS}
        self.guard = False; self.taunt = 0
    def eff(self, k):
        return max(1, cs_round(self.base[k] * factor(self.stage[k])))
    @property
    def alive(self): return self.hp > 0

class Battle:
    def __init__(self, p, e, rng):
        self.teams = [p, e]; self.rng = rng
    def alive(self, t): return [m for m in self.teams[t] if m.alive]
    def winner(self):
        if not self.alive(1): return 0
        if not self.alive(0): return 1
        return -1
    def valid(self, actor, sk):
        tg = sk['target']
        if tg == 'one_enemy':
            foes = self.alive(1 - actor.team); tt = [m for m in foes if m.taunt > 0]
            return tt if tt else foes
        if tg == 'all_enemies': return self.alive(1 - actor.team)
        if tg in ('one_ally', 'all_allies'): return self.alive(actor.team)
        return [actor]
    def choose_ai(self, actor):
        sk = self.rng.choice(actor.skills); tgt = None
        if sk['target'] in ('one_enemy', 'one_ally'):
            tgt = min(self.valid(actor, sk), key=lambda m: m.hp)
        return (actor, sk, tgt)
    def order(self, acts):
        keyed = [(-a[1]['prio'], -a[0].eff('spd'), self.rng.random(), i, a) for i, a in enumerate(acts)]
        keyed.sort()
        return [k[-1] for k in keyed]
    def resolve(self, order):
        for t in self.teams:
            for m in t: m.guard = False
        for actor, sk, tgt in order:
            if self.winner() >= 0: break
            if not actor.alive: continue
            v = self.valid(actor, sk)
            if sk['target'] in ('one_enemy', 'one_ally'):
                t = tgt if (tgt is not None and tgt in v) else (v[0] if v else None)
                if t is None: continue
                targets = [t]
            else: targets = v
            for t in targets:
                k = sk['kind']
                if k == 'guard': t.guard = True
                elif k == 'taunt': t.taunt = 2
                elif k == 'stat':
                    t.stage[sk['stat']] = max(-3, min(3, t.stage[sk['stat']] + sk['stages']))
                elif k == 'heal':
                    t.hp = min(t.mx, t.hp + sk['power'])
                else:
                    a = actor.eff('mag' if sk['magic'] else 'atk'); d = t.eff('res' if sk['magic'] else 'def')
                    dmg = max(1, sk['power'] * a // (a + d))
                    if t.guard: dmg = max(1, dmg // 2)
                    t.hp = max(0, t.hp - dmg)
        for t in self.teams:
            for m in t:
                if m.taunt > 0: m.taunt -= 1

def fight(team_a, team_b, skills_db, monsters, rng, max_rounds=80):
    """team_*: list of (species_id, level). Returns True if team_a wins."""
    p = [Mon(monsters[i], l, 0, skills_db) for i, l in team_a]
    e = [Mon(monsters[i], l, 1, skills_db) for i, l in team_b]
    b = Battle(p, e, rng)
    for _ in range(max_rounds):
        w = b.winner()
        if w >= 0: return w == 0
        acts = [b.choose_ai(m) for t in (0, 1) for m in b.alive(t)]
        b.resolve(b.order(acts))
    # timeout: more total HP fraction wins
    fa = sum(m.hp / m.mx for m in p); fb = sum(m.hp / m.mx for m in e)
    return fa > fb
