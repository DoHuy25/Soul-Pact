# Nudges every new monster's stats (not speed) until it wins about half its random 3v3 battles
# against the whole pool, the six original monsters included (they stay as they are).
import json, random, statistics, subprocess
from sim import ORIG, winrates, load_catalog
bal = {}
json.dump(bal, open('balance.json', 'w'))
for it in range(8):
    subprocess.run(['python3', 'catalog.py'], check=True)
    specs = ORIG + load_catalog()
    wr = winrates(specs, 40000, random.Random(it))
    new = [k for k in wr if not k.startswith('f')]
    for k in new:
        bal[k] = round(bal.get(k, 1.0) * (0.5 / max(0.2, wr[k])) ** 0.35, 4)
    json.dump(bal, open('balance.json', 'w'), indent=0, sort_keys=True)
    v = [wr[k] for k in new]; o = [round(wr[k], 3) for k in wr if k.startswith('f')]
    print(it, 'new mean', round(statistics.mean(v), 3), 'sd', round(statistics.pstdev(v), 3), 'min', round(min(v), 3), 'max', round(max(v), 3), 'orig', o)
subprocess.run(['python3', 'catalog.py'], check=True)
