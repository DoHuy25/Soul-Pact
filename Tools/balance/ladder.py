# Simulates full arena climbs with the M3 rules (EXP, half EXP on a loss, back to floor 1 on a
# loss, recruit one enemy monster after a win). Both sides pick skills at random, so a real
# player should do better than these numbers.
import random, statistics, sys
from engine import fight
import data

def exp_to_next(l): return 60 + 30 * (l - 1)
def win_exp(avg): return int(round(30 + 20 * avg))

def climb(ladder, seed, max_battles=400):
    rng = random.Random(seed)
    roster = [dict(id=i, lv=1, exp=0) for i in ('f1', 'f2', 'f3')]
    floor = 0; battles = 0; tries = [0] * len(ladder); best = 0
    while battles < max_battles:
        team = sorted(roster, key=lambda o: -o['lv'])[:3]
        won = fight([(o['id'], o['lv']) for o in team], ladder[floor]['team'], data.SKILLS, data.MONSTERS, rng)
        battles += 1; tries[floor] += 1
        avg = sum(l for _, l in ladder[floor]['team']) / len(ladder[floor]['team'])
        exp = win_exp(avg) if won else win_exp(avg) // 2
        for o in team:
            o['exp'] += exp
            while o['exp'] >= exp_to_next(o['lv']):
                o['exp'] -= exp_to_next(o['lv']); o['lv'] += 1
        if not won:
            floor = 0; continue
        offers = [(i, l) for i, l in ladder[floor]['team'] if all(r['id'] != i for r in roster)]
        if offers:
            i, l = max(offers, key=lambda x: x[1]); roster.append(dict(id=i, lv=l, exp=0))
        floor += 1; best = max(best, floor)
        if floor == len(ladder):
            return battles, sorted((o['lv'] for o in roster), reverse=True)[:3], tries
    return None, sorted((o['lv'] for o in roster), reverse=True)[:3], tries

def report(ladder, runs=400):
    res = [climb(ladder, s) for s in range(runs)]
    done = [r for r in res if r[0]]
    print(f'champion within 400 battles: {len(done)}/{runs}')
    if done:
        b = sorted(r[0] for r in done)
        print(f'battles to champion: p10 {b[len(b)//10]}  median {statistics.median(b)}  p90 {b[9*len(b)//10]}')
        print('team level at the end (median avg of top 3):', statistics.median(sum(r[1]) / 3 for r in done))
    print('attempts per floor:', [round(sum(r[2][i] for r in res) / runs, 1) for i in range(len(ladder))])

if __name__ == '__main__':
    report(data.LADDER)
