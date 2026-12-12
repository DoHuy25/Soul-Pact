# Candidate M4 data: skills, the 6 monsters, and the 10-floor ladder.
SKILLS = {
    # key: name, kind, target, power, magic, prio, stat, stages, anim
    'strike':       dict(name='Đánh thường',    kind='damage', target='one_enemy',   power=60, magic=False, prio=0),
    'quick':        dict(name='Tấn công nhanh', kind='damage', target='one_enemy',   power=45, magic=False, prio=1),
    'guard':        dict(name='Phòng thủ',      kind='guard',  target='self',        power=0,  magic=False, prio=2),
    'whirl':        dict(name='Chém xoáy',      kind='damage', target='all_enemies', power=32, magic=False, prio=-1),
    'bolt':         dict(name='Sét đánh',       kind='damage', target='one_enemy',   power=62, magic=True,  prio=0),
    'thunderstorm': dict(name='Bão sét',        kind='damage', target='all_enemies', power=40, magic=True,  prio=-1),
    'firewhip':     dict(name='Roi lửa',        kind='damage', target='one_enemy',   power=56, magic=True,  prio=0),
    'firestorm':    dict(name='Bão lửa',        kind='damage', target='all_enemies', power=34, magic=True,  prio=-1),
    'stomp':        dict(name='Dậm đất',        kind='damage', target='all_enemies', power=26, magic=False, prio=-1),
    'iceshard':     dict(name='Băng tiễn',      kind='damage', target='one_enemy',   power=52, magic=True,  prio=0),
    'heal':         dict(name='Hồi máu',        kind='heal',   target='one_ally',    power=45, magic=True,  prio=0),
    # new in M4
    'taunt':        dict(name='Khiêu khích',    kind='taunt',  target='self',        power=0,  magic=False, prio=2),
    'ironwall':     dict(name='Giáp sắt',       kind='stat',   target='self',        power=0,  magic=False, prio=0, stat='def', stages=2),
    'rage':         dict(name='Cuồng nộ',       kind='stat',   target='self',        power=0,  magic=False, prio=0, stat='atk', stages=2),
    'focus':        dict(name='Tập trung',      kind='stat',   target='self',        power=0,  magic=False, prio=0, stat='mag', stages=2),
    'paralyze':     dict(name='Tê liệt',        kind='stat',   target='one_enemy',   power=0,  magic=False, prio=0, stat='spd', stages=-2),
    'meltarmor':    dict(name='Thiêu giáp',     kind='stat',   target='one_enemy',   power=0,  magic=False, prio=0, stat='def', stages=-2),
    'roar':         dict(name='Gầm thét',       kind='stat',   target='all_enemies', power=0,  magic=False, prio=0, stat='atk', stages=-1),
    'healrain':     dict(name='Mưa hồi phục',   kind='heal',   target='all_allies',  power=28, magic=True,  prio=-1),
    'tailwind':     dict(name='Gió băng',       kind='stat',   target='all_allies',  power=0,  magic=False, prio=0, stat='spd', stages=1),
}

MONSTERS = {
    'f1': dict(name='Kim Giáp',       hp=140, atk=32, **{'def': 30}, mag=10, res=22, spd=38, skills=['strike', 'taunt', 'ironwall', 'quick']),
    'f2': dict(name='Tướng Lưỡi Hái', hp=105, atk=34, **{'def': 20}, mag=14, res=16, spd=52, skills=['strike', 'whirl', 'rage', 'quick']),
    'f3': dict(name='Lôi Sư',         hp=100, atk=12, **{'def': 18}, mag=42, res=30, spd=58, skills=['bolt', 'thunderstorm', 'paralyze', 'focus']),
    'f4': dict(name='Hỏa Ma',         hp=110, atk=32, **{'def': 22}, mag=26, res=20, spd=46, skills=['firewhip', 'firestorm', 'meltarmor', 'strike']),
    'f5': dict(name='Cự Long Thú',    hp=140, atk=28, **{'def': 34}, mag=8,  res=24, spd=24, skills=['strike', 'stomp', 'taunt', 'roar']),
    'f6': dict(name='Băng Dực',       hp=95,  atk=18, **{'def': 18}, mag=30, res=30, spd=54, skills=['iceshard', 'heal', 'healrain', 'tailwind']),
}

LADDER = [
    dict(name='Tân binh Lâm',         team=[('f4', 1), ('f5', 1)]),
    dict(name='Cô bé Mai',            team=[('f6', 2), ('f2', 1)]),
    dict(name='Thợ săn Vy',           team=[('f2', 2), ('f4', 2), ('f6', 2)]),
    dict(name='Pháp sư Khôi',         team=[('f3', 3), ('f6', 3), ('f5', 3)]),
    dict(name='Kỵ sĩ Phong',          team=[('f1', 4), ('f2', 4), ('f4', 4)]),
    dict(name='Đấu sĩ Hùng',          team=[('f5', 5), ('f1', 5), ('f2', 5)]),
    dict(name='Nữ vương Băng Tâm',    team=[('f6', 6), ('f3', 6), ('f1', 6)]),
    dict(name='Hỏa thần Liệt',        team=[('f4', 7), ('f2', 7), ('f5', 7)]),
    dict(name='Song sinh Hắc Bạch',   team=[('f3', 8), ('f6', 8), ('f1', 8)]),
    dict(name='Nhà vô địch Hắc Long', team=[('f5', 10), ('f4', 10), ('f6', 10)]),
]
