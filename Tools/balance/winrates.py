# Win rate of each monster when it is on a random 3-monster team vs another random team,
# all at the same level. A balanced roster has every monster near 50%.
import itertools, random, sys
from engine import fight
import data

def winrates(monsters, skills, level=5, games=6000, seed=1):
    rng = random.Random(seed)
    ids = list(monsters)
    wins = {i: 0 for i in ids}; plays = {i: 0 for i in ids}
    for _ in range(games):
        a = rng.sample(ids, 3); b = rng.sample(ids, 3)
        won = fight([(i, level) for i in a], [(i, level) for i in b], skills, monsters, rng)
        for i in a:
            plays[i] += 1; wins[i] += won
        for i in b:
            plays[i] += 1; wins[i] += (not won)
    return {i: wins[i] / plays[i] for i in ids}

if __name__ == '__main__':
    r = winrates(data.MONSTERS, data.SKILLS)
    for i, w in sorted(r.items(), key=lambda kv: -kv[1]):
        print(f'{i} {data.MONSTERS[i]["name"]:<16} {w*100:5.1f}%')
