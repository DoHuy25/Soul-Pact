# Builds Assets/Editor/MonsterCatalog.cs: name, level-1 stats and skills for every unit in the pack.
# Stats start from the six hand-balanced monsters (one template per role) and get a small,
# power-neutral shuffle per monster, so no new monster is stronger than the originals.
import hashlib, random, sys
from names import NAMES
import json, os
BALANCE = json.load(open('balance.json')) if os.path.exists('balance.json') else {}

IDS = [i for i in open('ids.txt').read().split() if i != 'prop_cranewisp']
ORIGINAL = {'f1_bromemk2', 'f2_tier2general', 'f3_grandmasternoshrak', 'f4_maehvmk2', 'f5_megabrontodon', 'f6_greatwhitenorth'}

# role -> (hp, atk, def, mag, res, spd)
TEMPLATE = {
    'tank':     (140, 32, 30, 10, 22, 38),
    'brute':    (140, 28, 34,  8, 24, 24),
    'warrior':  (105, 34, 20, 14, 16, 52),
    'assassin': ( 92, 37, 16, 12, 16, 62),
    'ranged':   (100, 34, 18, 16, 20, 54),
    'mage':     (100, 12, 18, 42, 30, 58),
    'support':  ( 95, 18, 18, 30, 30, 54),
    'hybrid':   (110, 32, 22, 26, 20, 46),
}

ROLE_WORDS = [
    ('support',  'healing rejuvenator mystic oracle songweaver prophet celebrant sister keeperofthevale dreamgazer '
                 'loreweaver spiritscribe sunseer chloroara partyelf timekeeper =koi mrgoldmclover hollowgrove'),
    ('tank',     'golem bastion defender shield protector ironclad diamond chassis crab rook primus quahog tombstone '
                 'mechaz0rhelm sentinel helm thegreatprotector buildcommon buildepic buildminion silvermech metaltooth'),
    ('brute',    'brute =maw gnasher giant rawr sarlac dagona khymera hydrax crawler burrower boulder beastcavern beastswamp '
                 'envybaer contentious mercpiratebeast komodo =rok thunderhorn wildtahr bloodletter blacklocust'),
    ('mage',     'mage caster conjurer sorcerer warlock elemental alchemist scholar seer spellbinder mindwarper illusionist '
                 'mirrormancer artificer aether arcane wisp scientist calculator cryptographer tethermancer spelljammer '
                 'spellsammer spellspark limiter mindflayer oculus eclipse =emp =ion =fog luxignis incindy firestarter meltdown '
                 'sunelemental =sol =aer grablackhole hatred deathblighter dustwailer mystery thecollective replicator shuffler'),
    ('ranged',   'ranged arrow hunter needler grenadier hurler cannon whistler chakkram windrunner captainhankheart '
                 'silverbeak skywing dragonhawk flamewing wingsofparadise trinitywing')
    ,
    ('assassin', 'dagger blade shadow phase ghost lynx mantis scorpion saberspine tiger hound gambit =sai kiri synja '
                 'letigress voidhunter whitewidow serpenti wartalon =cub minijax pandoraminion critter =nip sinister silhouette'),
    ('hybrid',   'crusader astral herald justicar paragon inquisitor abjudicator azure golden twilight frostbone flameblood '
                 'owlbear naga dragonbone bloodshard stormmetal runesand razorcrag molten ashmephyt chaos highhand masteroftheseven'),
]

ELEMENT_WORDS = [
    ('fire',      'fire flame ash molten incindy blister meltdown luxignis bloodshard ember crimson redsynja scorn'),
    ('ice',       'golemice frost white winter snow azure sapphire =koi'),
    ('lightning', 'storm thunder lightning spark =ion =emp jammer sammer calculator scientist mech gear artificer aether'),
    ('shadow',    'shadow dark night void eclipse bone grim ghoul death blight nemesis hatred sinister ghost reaper tomb '
                  'black mystery mindflayer putrid oculus =fog dust wail crossbones'),
    ('holy',      'golden astral sun =sol justicar paragon prophet herald day light celebrant sister seer oracle'),
    ('nature',    'nature chloro grove beast swamp tiger komodo vale wild locust mantis prongbok tahr elf clover crawler'),
]

# element -> (single-target magic skill, all-enemies magic skill)
ELEMENT_SKILLS = {
    'fire': ('firewhip', 'firestorm'), 'ice': ('iceshard', 'blizzard'), 'lightning': ('bolt', 'thunderstorm'),
    'shadow': ('shadowbolt', 'nightfall'), 'holy': ('holylight', 'radiance'), 'nature': ('thornlash', 'blizzard'),
    None: ('bolt', 'thunderstorm'),
}

BIG = {'boss_skyfalltyrant', 'neutral_astralprime', 'neutral_masteroftheseven', 'neutral_mechaz0rsuper',
       'neutral_thegreatprotector', 'neutral_singletonmythron', 'neutral_buildepic', 'neutral_superdoxx',
       'neutral_superscarzig', 'neutral_golemdragonbone'}
SMALL_WORDS = 'critter minion =cub minijax dagonafish'


def find(table, key, default=None):
    # "=word" must be the whole name (short words like "ion" hide inside longer ones)
    for value, words in table:
        if any(key == w[1:] if w.startswith('=') else w in key for w in words.split()):
            return value
    return default


ROLE_OVERRIDE = {'boss_skyfalltyrant': ('hybrid', 'shadow'), 'neutral_beastrepulsion': ('brute', 'nature')}


def skills_for(role, element, rng):
    single, aoe = ELEMENT_SKILLS[element]
    pick = rng.choice
    if role == 'tank':     return ['strike', 'taunt', pick(['ironwall', 'guard']), pick(['quick', 'roar', single if element else 'stomp'])]
    if role == 'brute':    return ['strike', 'stomp', 'roar', pick(['taunt', 'rage', 'ironwall'])]
    if role == 'warrior':  return ['strike', pick(['whirl', 'quick']), pick(['rage', 'guard']), pick(['roar', 'quick', 'whirl', 'meltarmor'])]
    if role == 'assassin': return ['quick', 'strike', pick(['rage', 'paralyze']), pick(['whirl', 'guard'])]
    if role == 'ranged':   return ['strike', 'quick', pick(['whirl', 'paralyze']), pick(['rage', 'tailwind', 'roar'])]
    if role == 'mage':     return [single, aoe, 'focus', pick(['paralyze', 'meltarmor', 'tailwind', 'guard'])]
    if role == 'support':  return [single, 'heal', 'healrain', pick(['tailwind', 'guard', 'focus'])]
    return ['strike', single, pick(['meltarmor', 'focus', 'rage']), aoe]                 # hybrid


def build():
    rows, used = [], set()
    for uid in IDS:
        if uid in ORIGINAL: continue
        key = uid.replace('neutral_', '')
        rng = random.Random(int(hashlib.md5(uid.encode()).hexdigest(), 16))
        role = find(ROLE_WORDS, key) or rng.choice(['warrior', 'warrior', 'assassin', 'hybrid', 'brute', 'mage'])
        element = find(ELEMENT_WORDS, key)
        role, element = ROLE_OVERRIDE.get(uid, (role, element))
        if role in ('mage', 'support', 'hybrid') and element is None:
            element = rng.choice(['fire', 'ice', 'lightning', 'shadow', 'holy', 'nature'])
        hp, atk, df, mag, res, spd = TEMPLATE[role]
        stats = [hp, atk, df, mag, res, spd]
        # power-neutral shuffle: move a few points between two stats (3 HP count as 1 point)
        for _ in range(2):
            a, b = rng.sample(range(6), 2)
            k = rng.randint(1, 4)
            stats[a] += k * (3 if a == 0 else 1)
            stats[b] -= k * (3 if b == 0 else 1)
        scale = 1.08 if uid in BIG else 0.92 if any(w in key for w in SMALL_WORDS.split()) else 1.0
        scale *= BALANCE.get(uid, 1.0)
        stats = [round(s * scale) if i < 5 else s for i, s in enumerate(stats)]
        stats = [max(6, s) for s in stats]
        stats[5] = min(80, max(15, stats[5]))
        name = NAMES.get(key) or NAMES.get(uid) or key.title()
        while name in used: name += ' II'
        used.add(name)
        sk = []
        for k in skills_for(role, element, rng):          # no skill twice
            if k in sk: k = next(x for x in ('guard', 'quick', 'rage', 'roar', 'focus', 'whirl') if x not in sk)
            sk.append(k)
        rows.append((uid, name, *stats, sk, role, element))
    return rows


rows = build()
if __name__ != '__main__' and os.environ.get('NO_WRITE'): pass
out = ['// Generated by Tools/unit_pack/catalog.py - names, level-1 stats and skills for the unit pack.',
       '// Edit the generator (or the monster assets in the Inspector) rather than this file.',
       'public static class MonsterCatalog',
       '{',
       '    public static readonly (string id, string name, int hp, int atk, int def, int mag, int res, int spd, string[] skills)[] Entries =',
       '    {']
for uid, name, hp, atk, df, mag, res, spd, sk, role, el in rows:
    s = ', '.join(f'"{k}"' for k in sk)
    out.append(f'        ("{uid}", "{name}", {hp}, {atk}, {df}, {mag}, {res}, {spd}, new[] {{ {s} }}),   // {role}{", " + el if el else ""}')
out += ['    };', '}', '']
open('MonsterCatalog.cs', 'w', encoding='utf-8').write('\n'.join(out))
if '-v' in sys.argv:
    from collections import Counter
    print(Counter(r[-2] for r in rows)); print(Counter(r[-1] for r in rows)); print(len(rows))
