# Simulates dungeon runs with the dungeon rules (HP carries over, rest heals, relics, boss).
# The player picks paths, skills and targets at random, so a real player does better.
import random, statistics, sys
from engine import Mon, Battle
import data

FLOORS = 9
P = dict(rest_heal=0.6, normal=60, elite=80, boss=85, boss_lead=2, grow=2, early_two=9, rest_w=15)

RELICS = [dict(atk=15), {'def': 15}, dict(mag=15), dict(res=15), dict(spd=10), dict(hp=15),
          dict(heal=15), dict(atk=5, mag=5, **{'def': 5}, res=5, spd=5, hp=5)]

def gen_map(rng):
    floors = []
    for f in range(FLOORS):
        if f == FLOORS - 1: kinds = ['boss']
        elif f == FLOORS - 2: kinds = ['rest'] * rng.choice([1, 2])
        elif f == 0: kinds = ['battle'] * rng.choice([2, 3])
        else:
            kinds = []
            for _ in range(rng.choice([2, 3, 3])):
                pool = ['battle'] * 50 + ['treasure'] * 20
                if f >= 2: pool += ['elite'] * 15
                if f >= 2: pool += ['rest'] * P['rest_w']
                kinds.append(rng.choice(pool))
        floors.append(kinds)
    return floors

def enemies(kind, f, L, rng):
    ids = list(data.MONSTERS)
    grow = P['grow'] * f
    if kind == 'battle':
        n = 2 if f < P['early_two'] else 3
        return [(rng.choice(ids), L, P['normal'] + grow) for _ in range(n)]
    if kind == 'elite':
        return [(rng.choice(ids), L, P['elite'] + grow) for _ in range(3)]
    return [(rng.choice(ids), L, P['boss']), (rng.choice(ids), L + P['boss_lead'], P['boss']), (rng.choice(ids), L, P['boss'])]

def bonus(relics, k):
    return sum(r.get(k, 0) for r in relics)

def fight(party, foes, relics, rng, max_rounds=80):
    p = []
    for m in party:
        if m['hp'] <= 0: continue
        mon = Mon(data.MONSTERS[m['id']], m['lv'], 0, data.SKILLS)
        mon.mx = int(round(mon.mx * (100 + bonus(relics, 'hp')) / 100))
        for k in ('atk', 'def', 'mag', 'res', 'spd'):
            mon.base[k] = int(round(mon.base[k] * (100 + bonus(relics, k)) / 100))
        mon.base['spd'] = min(100, mon.base['spd'])
        mon.hp = max(1, int(round(m['hp'] * mon.mx)))
        mon.ref = m; p.append(mon)
    e = []
    for i, l, mult in foes:
        mon = Mon(data.MONSTERS[i], l, 1, data.SKILLS)
        mon.mx = mon.hp = max(1, int(round(mon.mx * mult / 100)))
        for k in ('atk', 'def', 'mag', 'res'):
            mon.base[k] = max(1, int(round(mon.base[k] * mult / 100)))
        e.append(mon)
    b = Battle(p, e, rng)
    for _ in range(max_rounds):
        if b.winner() >= 0: break
        acts = [b.choose_ai(m) for t in (0, 1) for m in b.alive(t)]
        b.resolve(b.order(acts))
    won = b.winner() == 0
    for mon in p: mon.ref['hp'] = mon.hp / mon.mx
    return won

def run(seed, L=3, team=('f1', 'f2', 'f3')):
    rng = random.Random(seed)
    party = [dict(id=i, lv=L, hp=1.0) for i in team]
    relics = []
    floors = gen_map(rng)
    for f, kinds in enumerate(floors):
        kind = rng.choice(kinds)
        if kind == 'rest':
            for m in party: m['hp'] = min(1.0, m['hp'] + P['rest_heal'])
            continue
        if kind == 'treasure':
            relics.append(rng.choice(RELICS)); continue
        if not fight(party, enemies(kind, f, L, rng), relics, rng):
            return f
        heal = bonus(relics, 'heal') / 100
        for m in party:
            if m['hp'] > 0: m['hp'] = min(1.0, m['hp'] + heal)
        if kind == 'elite': relics.append(rng.choice(RELICS))
    return FLOORS

def report(runs=600, L=3):
    res = [run(s, L) for s in range(runs)]
    clear = sum(1 for r in res if r == FLOORS)
    print(f'L{L}: clear {clear / runs:.0%}  median floor reached {statistics.median(res)}  '
          f'died per floor {[sum(1 for r in res if r == f) for f in range(FLOORS)]}')

if __name__ == '__main__':
    for L in (1, 3, 6, 10): report(L=L)
