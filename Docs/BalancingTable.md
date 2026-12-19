# Bảng cân bằng (Balancing Table)

Sinh tự động bởi *Tools > Export Balancing Table* từ `StreamingAssets/balance.json`, các asset `Data/Skills`, `Data/Monsters` và `Relics.All`.

## 1. Đường cong độ khó Đấu trường xếp hạng

| Bậc | RP | Cấp quái địch | Chỉ số địch | AI địch |
|---|---|---|---|---|
| Đồng III | 0 | 1–3 | 95% | random |
| Bạc III | 300 | 4–6 | 98% | aggressive |
| Vàng III | 600 | 7–9 | 101% | aggressive |
| Bạch Kim III | 900 | 10–12 | 104% | tactical |
| Kim Cương III | 1200 | 13–15 | 107% | tactical |
| Cao Thủ III | 1500 | 16–18 | 110% | tactical |
| Huyền Thoại | 1800 | 19–21 | 113% | tactical |

Thắng: +10 RP mỗi quái còn sống · Thua: −20 RP (không rơi khỏi bậc).

## 2. Hầm ngục

| Ô | Chỉ số địch | AI | EXP | Vàng |
|---|---|---|---|---|
| Thường | 60% + 2%/tầng | random | 100% | 20 + 4/tầng |
| Tinh anh | 80% + 2%/tầng | aggressive | 150% | 60 + 4/tầng |
| Trùm | 85%, quái đầu +2 cấp | tactical | 200% | 150 |

Tỉ lệ ô (từ tầng 3): Thường 50 · Kho báu 20 · Tinh anh 15 · Nghỉ 25. Nghỉ hồi 60% máu.

## 3. Cấp độ & triệu hồi

- Chỉ số +8%/cấp; EXP lên cấp = 60 + 30·(cấp − 1); EXP thắng = 30 + 20·cấp địch.
- 3 lần triệu hồi miễn phí, sau đó 150 vàng/lần.

## 4. Kỹ năng

| Kỹ năng | Loại | Mục tiêu | Sức mạnh | Năng lượng | Phép | Ưu tiên | Chỉ số | Trạng thái |
|---|---|---|---|---|---|---|---|---|
| Băng tiễn | Damage | OneEnemy | 52 | 0 | ✓ | 0 |  |  |
| Bão lửa | Damage | AllEnemies | 34 | 2 | ✓ | -1 |  | Burn 2 lượt |
| Bão sét | Damage | AllEnemies | 40 | 2 | ✓ | -1 |  |  |
| Bão tuyết | Damage | AllEnemies | 35 | 2 | ✓ | -1 |  |  |
| Cầu bóng tối | Damage | OneEnemy | 56 | 0 | ✓ | 0 |  |  |
| Chém xoáy | Damage | AllEnemies | 32 | 2 |  | -1 |  |  |
| Dậm đất | Damage | AllEnemies | 26 | 2 |  | -1 |  |  |
| Đánh thường | Damage | OneEnemy | 60 | 0 |  | 0 |  |  |
| Hào quang | Damage | AllEnemies | 35 | 2 | ✓ | -1 |  |  |
| Màn đêm | Damage | AllEnemies | 35 | 2 | ✓ | -1 |  | Poison 3 lượt |
| Roi gai | Damage | OneEnemy | 56 | 0 | ✓ | 0 |  | Poison 4 lượt |
| Roi lửa | Damage | OneEnemy | 56 | 0 | ✓ | 0 |  | Burn 3 lượt |
| Sét đánh | Damage | OneEnemy | 62 | 0 | ✓ | 0 |  |  |
| Tấn công nhanh | Damage | OneEnemy | 45 | 0 |  | +1 |  |  |
| Thánh quang | Damage | OneEnemy | 56 | 0 | ✓ | 0 |  |  |
| Hồi máu | Heal | OneAlly | 45 | 1 | ✓ | 0 |  | Cleanse 1 lượt |
| Mưa hồi phục | Heal | AllAllies | 28 | 2 | ✓ | -1 |  | Regen 3 lượt |
| Phòng thủ | Guard | Self | 0 | 0 | ✓ | +2 |  |  |
| Khiêu khích | Taunt | Self | 0 | 1 | ✓ | +2 |  |  |
| Cuồng nộ | Stat | Self | 0 | 1 |  | 0 | Atk +2 |  |
| Gầm thét | Stat | AllEnemies | 0 | 1 |  | 0 | Atk -1 |  |
| Giáp sắt | Stat | Self | 0 | 1 |  | 0 | Def +2 | Shield 3 lượt |
| Gió băng | Stat | AllAllies | 0 | 1 |  | 0 | Spd +1 |  |
| Tập trung | Stat | Self | 0 | 1 |  | 0 | Mag +2 |  |
| Tê liệt | Stat | OneEnemy | 0 | 1 |  | 0 | Spd -2 | Stun 1 lượt |
| Thiêu giáp | Stat | OneEnemy | 0 | 1 |  | 0 | Def -2 |  |

## 5. Cổ vật hầm ngục

| Cổ vật | Hiệu ứng |
|---|---|
| Nanh Sói | Cả đội +15% Tấn công |
| Khiên Đá | Cả đội +15% Phòng thủ |
| Ngọc Pháp | Cả đội +15% Phép |
| Áo Choàng Bạc | Cả đội +15% Kháng phép |
| Lông Vũ Gió | Cả đội +10% Tốc độ |
| Tim Rồng | Cả đội +15% Máu tối đa |
| Suối Nguồn | Thắng trận: hồi 15% máu |
| Vương Miện Cổ | Cả đội +5% mọi chỉ số |

## 6. Quái (197 loài, chỉ số cấp 1)

| | HP | ATK | DEF | MAG | RES | SPD |
|---|---|---|---|---|---|---|
| Thấp nhất | 85 | 8 | 13 | 6 | 12 | 20 |
| Trung bình | 117 | 28 | 23 | 24 | 25 | 49 |
| Cao nhất | 159 | 61 | 39 | 55 | 45 | 70 |

| Quái | Hệ | HP | ATK | DEF | MAG | RES | SPD | Kỹ năng |
|---|---|---|---|---|---|---|---|---|
| Abjudicator | Water | 104 | 34 | 22 | 27 | 21 | 49 | Đánh thường, Băng tiễn, Cuồng nộ, Bão tuyết |
| Aethermaster | Lightning | 107 | 11 | 17 | 39 | 30 | 54 | Sét đánh, Bão sét, Tập trung, Thiêu giáp |
| Alter Rexx |  | 124 | 45 | 24 | 20 | 19 | 45 | Đánh thường, Tấn công nhanh, Phòng thủ, Cuồng nộ |
| Araki Headhunter |  | 132 | 45 | 28 | 20 | 24 | 54 | Đánh thường, Tấn công nhanh, Tê liệt, Cuồng nộ |
| Arcade Player II |  | 128 | 35 | 23 | 16 | 15 | 55 | Đánh thường, Chém xoáy, Cuồng nộ, Thiêu giáp |
| Arcane Limiter | Light | 112 | 17 | 20 | 51 | 37 | 61 | Thánh quang, Hào quang, Tập trung, Tê liệt |
| Archon Spellbinder | Dark | 111 | 15 | 19 | 48 | 35 | 58 | Cầu bóng tối, Màn đêm, Tập trung, Tê liệt |
| Arrow Whistler |  | 109 | 34 | 20 | 13 | 29 | 54 | Đánh thường, Tấn công nhanh, Chém xoáy, Gió băng |
| Artifact Hunter |  | 148 | 50 | 30 | 21 | 30 | 54 | Đánh thường, Tấn công nhanh, Tê liệt, Gió băng |
| Artifice Reshaper | Lightning | 98 | 14 | 18 | 41 | 28 | 57 | Sét đánh, Bão sét, Tập trung, Phòng thủ |
| Artificer | Lightning | 100 | 9 | 22 | 42 | 29 | 58 | Sét đánh, Bão sét, Tập trung, Thiêu giáp |
| Ash Mephyt | Fire | 108 | 34 | 18 | 25 | 21 | 46 | Đánh thường, Roi lửa, Tập trung, Bão lửa |
| Astral Crusader | Light | 113 | 37 | 23 | 20 | 21 | 49 | Đánh thường, Thánh quang, Cuồng nộ, Hào quang |
| Astral Prime | Light | 103 | 29 | 23 | 23 | 16 | 46 | Đánh thường, Thánh quang, Tập trung, Hào quang |
| Azure Herald | Water | 94 | 37 | 23 | 28 | 25 | 46 | Đánh thường, Băng tiễn, Thiêu giáp, Bão tuyết |
| Azure Horn | Water | 109 | 30 | 19 | 24 | 17 | 48 | Đánh thường, Băng tiễn, Thiêu giáp, Bão tuyết |
| Beastmaster | Wood | 140 | 27 | 33 | 6 | 25 | 24 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
| Black Locust | Dark | 147 | 32 | 32 | 8 | 29 | 20 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Blast Demon | Light | 118 | 16 | 16 | 40 | 32 | 58 | Thánh quang, Hào quang, Tập trung, Thiêu giáp |
| Blistering Scorn | Fire | 132 | 41 | 24 | 15 | 19 | 51 | Đánh thường, Tấn công nhanh, Phòng thủ, Thiêu giáp |
| Bloodletter |  | 135 | 30 | 30 | 8 | 23 | 24 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
| Bloodshard Golem | Fire | 126 | 33 | 29 | 9 | 17 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Bloodstone Alchemist | Wood | 102 | 14 | 21 | 52 | 35 | 59 | Roi gai, Bão tuyết, Tập trung, Tê liệt |
| Blue Conjurer | Wood | 109 | 10 | 21 | 48 | 33 | 58 | Roi gai, Bão tuyết, Tập trung, Gió băng |
| Bonereaper | Dark | 136 | 25 | 32 | 8 | 22 | 22 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Boulder Breacher |  | 135 | 27 | 26 | 12 | 23 | 27 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Boulder Hurler |  | 152 | 29 | 38 | 6 | 25 | 24 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Brome Mk II |  | 140 | 32 | 30 | 10 | 22 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Calculator | Lightning | 98 | 16 | 16 | 39 | 29 | 58 | Sét đánh, Bão sét, Tập trung, Phòng thủ |
| Capricious Warrior |  | 104 | 34 | 20 | 16 | 12 | 54 | Đánh thường, Chém xoáy, Phòng thủ, Tấn công nhanh |
| Captain Hank Hart |  | 94 | 35 | 20 | 17 | 21 | 58 | Đánh thường, Tấn công nhanh, Chém xoáy, Gầm thét |
| Celebrant | Light | 98 | 19 | 16 | 31 | 35 | 53 | Thánh quang, Hồi máu, Mưa hồi phục, Tập trung |
| Chakkram |  | 100 | 37 | 20 | 21 | 22 | 54 | Đánh thường, Tấn công nhanh, Chém xoáy, Cuồng nộ |
| Chaos Elemental | Lightning | 101 | 13 | 20 | 44 | 30 | 59 | Sét đánh, Bão sét, Tập trung, Gió băng |
| Chloroara | Wood | 87 | 19 | 16 | 29 | 27 | 49 | Roi gai, Hồi máu, Mưa hồi phục, Phòng thủ |
| Contentious Brute |  | 134 | 26 | 32 | 7 | 23 | 22 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Crimson Mystic | Fire | 89 | 19 | 17 | 26 | 32 | 50 | Roi lửa, Hồi máu, Mưa hồi phục, Phòng thủ |
| Crossbones Golem | Dark | 135 | 29 | 25 | 9 | 24 | 34 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Cryptographer | Lightning | 109 | 13 | 14 | 42 | 30 | 58 | Sét đánh, Bão sét, Tập trung, Thiêu giáp |
| Dagger Kiri |  | 100 | 43 | 19 | 9 | 21 | 66 | Tấn công nhanh, Đánh thường, Tê liệt, Chém xoáy |
| Dagona |  | 132 | 28 | 37 | 9 | 23 | 24 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
| Dark Harbinger | Dark | 109 | 29 | 16 | 23 | 18 | 46 | Đánh thường, Cầu bóng tối, Tập trung, Màn đêm |
| Dark Harbinger Beast | Dark | 126 | 36 | 29 | 17 | 19 | 52 | Đánh thường, Tấn công nhanh, Phòng thủ, Cuồng nộ |
| Dark Nemesis | Dark | 143 | 53 | 25 | 19 | 30 | 62 | Tấn công nhanh, Đánh thường, Tê liệt, Phòng thủ |
| Day Watcher | Light | 138 | 33 | 36 | 11 | 23 | 24 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Deathblighter | Dark | 110 | 12 | 20 | 51 | 33 | 55 | Cầu bóng tối, Màn đêm, Tập trung, Gió băng |
| Deceptibot |  | 148 | 30 | 37 | 12 | 25 | 20 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Diamond Golem |  | 155 | 34 | 30 | 7 | 27 | 38 | Đánh thường, Khiêu khích, Phòng thủ, Gầm thét |
| Dragonbone Golem | Dark | 129 | 30 | 28 | 11 | 20 | 35 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Dragonhawk |  | 102 | 37 | 16 | 14 | 20 | 56 | Đánh thường, Tấn công nhanh, Chém xoáy, Cuồng nộ |
| Dust Wailer | Dark | 104 | 9 | 23 | 47 | 27 | 58 | Cầu bóng tối, Màn đêm, Tập trung, Thiêu giáp |
| Eclipse | Dark | 110 | 13 | 18 | 50 | 33 | 57 | Cầu bóng tối, Màn đêm, Tập trung, Thiêu giáp |
| EMP | Lightning | 105 | 12 | 18 | 42 | 31 | 58 | Sét đánh, Bão sét, Tập trung, Gió băng |
| Envybaer |  | 158 | 29 | 36 | 9 | 27 | 21 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Exploding Demon |  | 95 | 35 | 20 | 14 | 20 | 52 | Đánh thường, Tấn công nhanh, Phòng thủ, Chém xoáy |
| Exun | Water | 118 | 13 | 19 | 42 | 35 | 56 | Băng tiễn, Bão tuyết, Tập trung, Thiêu giáp |
| Feralu |  | 129 | 42 | 22 | 22 | 17 | 52 | Đánh thường, Chém xoáy, Cuồng nộ, Phòng thủ |
| Firestarter | Fire | 116 | 12 | 17 | 44 | 31 | 56 | Roi lửa, Bão lửa, Tập trung, Phòng thủ |
| Flameblood Warlock | Fire | 108 | 15 | 22 | 48 | 45 | 58 | Roi lửa, Bão lửa, Tập trung, Tê liệt |
| Flamewing | Fire | 108 | 41 | 16 | 17 | 21 | 54 | Đánh thường, Tấn công nhanh, Chém xoáy, Gió băng |
| Frostbone Naga | Water | 105 | 35 | 21 | 23 | 19 | 43 | Đánh thường, Băng tiễn, Thiêu giáp, Bão tuyết |
| Gambit Girl |  | 134 | 42 | 15 | 15 | 21 | 66 | Tấn công nhanh, Đánh thường, Cuồng nộ, Phòng thủ |
| Gambler | Wood | 121 | 11 | 17 | 48 | 38 | 58 | Roi gai, Bão tuyết, Tập trung, Tê liệt |
| Gauntlet Master |  | 137 | 41 | 24 | 13 | 19 | 52 | Đánh thường, Tấn công nhanh, Phòng thủ, Gầm thét |
| Gear Grinder | Lightning | 137 | 61 | 18 | 18 | 24 | 62 | Tấn công nhanh, Đánh thường, Tê liệt, Phòng thủ |
| Ghost Lynx | Dark | 104 | 42 | 21 | 14 | 16 | 61 | Tấn công nhanh, Đánh thường, Tê liệt, Chém xoáy |
| Ghoulie | Dark | 107 | 47 | 14 | 14 | 14 | 66 | Tấn công nhanh, Đánh thường, Tê liệt, Chém xoáy |
| Gnasher | Fire | 131 | 22 | 32 | 7 | 24 | 26 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Golden Hammer | Light | 108 | 25 | 21 | 24 | 19 | 49 | Đánh thường, Thánh quang, Thiêu giáp, Hào quang |
| Golden Justicar | Light | 105 | 27 | 23 | 29 | 17 | 46 | Đánh thường, Thánh quang, Cuồng nộ, Hào quang |
| Golem Shell |  | 141 | 29 | 30 | 12 | 23 | 38 | Đánh thường, Khiêu khích, Phòng thủ, Dậm đất |
| Golemling |  | 134 | 33 | 26 | 12 | 21 | 35 | Đánh thường, Khiêu khích, Phòng thủ, Tấn công nhanh |
| Grandmaster Noshrak | Lightning | 100 | 12 | 18 | 42 | 30 | 58 | Sét đánh, Bão sét, Tê liệt, Tập trung |
| Great White North | Water | 95 | 18 | 18 | 30 | 30 | 54 | Băng tiễn, Hồi máu, Mưa hồi phục, Gió băng |
| Grenadier |  | 127 | 46 | 24 | 24 | 27 | 54 | Đánh thường, Tấn công nhanh, Tê liệt, Cuồng nộ |
| Grimes | Dark | 101 | 14 | 24 | 53 | 36 | 58 | Cầu bóng tối, Màn đêm, Tập trung, Tê liệt |
| Grincher |  | 139 | 57 | 26 | 19 | 26 | 66 | Tấn công nhanh, Đánh thường, Tê liệt, Phòng thủ |
| Hatred | Dark | 102 | 12 | 22 | 42 | 31 | 55 | Cầu bóng tối, Màn đêm, Tập trung, Phòng thủ |
| Healing Mystic | Fire | 95 | 18 | 17 | 30 | 32 | 53 | Roi lửa, Hồi máu, Mưa hồi phục, Tập trung |
| Highhand | Water | 108 | 31 | 22 | 26 | 17 | 49 | Đánh thường, Băng tiễn, Cuồng nộ, Bão tuyết |
| Hollow Grovekeeper | Wood | 98 | 21 | 15 | 31 | 29 | 57 | Roi gai, Hồi máu, Mưa hồi phục, Tập trung |
| Hsuku | Water | 110 | 11 | 21 | 53 | 35 | 60 | Băng tiễn, Bão tuyết, Tập trung, Gió băng |
| Hydrax |  | 142 | 28 | 31 | 11 | 28 | 20 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
| Ice Golem | Water | 135 | 34 | 30 | 10 | 22 | 38 | Đánh thường, Khiêu khích, Phòng thủ, Tấn công nhanh |
| Incindy | Fire | 119 | 13 | 19 | 38 | 34 | 58 | Roi lửa, Bão lửa, Tập trung, Thiêu giáp |
| Inquisitor Kron | Dark | 107 | 31 | 20 | 29 | 15 | 47 | Đánh thường, Cầu bóng tối, Cuồng nộ, Màn đêm |
| Ironclad |  | 133 | 29 | 31 | 6 | 20 | 36 | Đánh thường, Khiêu khích, Giáp sắt, Dậm đất |
| Jax Truesight |  | 129 | 28 | 33 | 6 | 20 | 24 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Jaxi |  | 137 | 24 | 29 | 6 | 20 | 24 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Keeper of the Vault |  | 100 | 40 | 13 | 13 | 21 | 63 | Tấn công nhanh, Đánh thường, Cuồng nộ, Chém xoáy |
| Khymera |  | 148 | 30 | 36 | 8 | 25 | 24 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Koi | Water | 103 | 17 | 17 | 33 | 21 | 54 | Băng tiễn, Hồi máu, Mưa hồi phục, Gió băng |
| Komodo Kin | Wood | 129 | 27 | 33 | 6 | 23 | 30 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Lady Locke |  | 133 | 40 | 20 | 16 | 20 | 51 | Đánh thường, Tấn công nhanh, Phòng thủ, Cuồng nộ |
| Le Tigress |  | 103 | 42 | 15 | 9 | 17 | 62 | Tấn công nhanh, Đánh thường, Cuồng nộ, Chém xoáy |
| Lightning Beetle | Lightning | 154 | 29 | 37 | 8 | 29 | 25 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Loreweaver | Fire | 93 | 26 | 20 | 34 | 33 | 54 | Roi lửa, Hồi máu, Mưa hồi phục, Tập trung |
| Lux Ignis | Fire | 116 | 14 | 19 | 49 | 38 | 57 | Roi lửa, Bão lửa, Tập trung, Gió băng |
| Maehv Mk II | Fire | 110 | 32 | 22 | 26 | 20 | 46 | Roi lửa, Bão lửa, Thiêu giáp, Đánh thường |
| Mage Swarm | Fire | 115 | 18 | 18 | 46 | 35 | 58 | Roi lửa, Bão lửa, Tập trung, Gió băng |
| Master of the Seven | Fire | 106 | 36 | 18 | 25 | 19 | 44 | Đánh thường, Roi lửa, Cuồng nộ, Bão lửa |
| Mechaz0r Cannon | Lightning | 110 | 33 | 22 | 22 | 22 | 52 | Đánh thường, Tấn công nhanh, Chém xoáy, Gió băng |
| Mechaz0r Chassis | Lightning | 141 | 31 | 29 | 10 | 20 | 37 | Đánh thường, Khiêu khích, Giáp sắt, Sét đánh |
| Mechaz0r Helm | Lightning | 129 | 32 | 30 | 7 | 18 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Mechaz0r Sword | Lightning | 133 | 24 | 32 | 8 | 27 | 23 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Mechaz0r Wing | Lightning | 100 | 17 | 17 | 52 | 34 | 58 | Sét đánh, Bão sét, Tập trung, Tê liệt |
| Mega Brontodon |  | 140 | 28 | 34 | 8 | 24 | 24 | Đánh thường, Dậm đất, Khiêu khích, Gầm thét |
| Meltdown | Fire | 122 | 13 | 15 | 48 | 31 | 58 | Roi lửa, Bão lửa, Tập trung, Gió băng |
| Metaltooth |  | 141 | 26 | 28 | 6 | 24 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Dậm đất |
| Mirkwood Devourer | Wood | 131 | 42 | 25 | 22 | 16 | 51 | Đánh thường, Tấn công nhanh, Phòng thủ, Thiêu giáp |
| Mogwai |  | 132 | 23 | 35 | 11 | 20 | 24 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Molten Golem | Fire | 123 | 29 | 30 | 6 | 19 | 37 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Mr. Goldmclover | Wood | 100 | 23 | 15 | 34 | 30 | 54 | Roi gai, Hồi máu, Mưa hồi phục, Tập trung |
| Mystery | Dark | 103 | 14 | 21 | 43 | 29 | 56 | Cầu bóng tối, Màn đêm, Tập trung, Phòng thủ |
| Mythron the Singular |  | 123 | 42 | 22 | 22 | 20 | 52 | Đánh thường, Chém xoáy, Phòng thủ, Gầm thét |
| Nature Golem | Wood | 133 | 29 | 27 | 10 | 20 | 35 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Night Watcher | Dark | 102 | 40 | 19 | 18 | 18 | 58 | Tấn công nhanh, Đánh thường, Cuồng nộ, Chém xoáy |
| Nip |  | 122 | 44 | 21 | 20 | 21 | 63 | Tấn công nhanh, Đánh thường, Cuồng nộ, Phòng thủ |
| Oni |  | 110 | 39 | 19 | 14 | 14 | 70 | Tấn công nhanh, Đánh thường, Tê liệt, Chém xoáy |
| Onyx Scorpion |  | 100 | 44 | 17 | 13 | 18 | 62 | Tấn công nhanh, Đánh thường, Cuồng nộ, Chém xoáy |
| Owlshade Scholar | Light | 116 | 14 | 16 | 47 | 38 | 57 | Thánh quang, Hào quang, Tập trung, Gió băng |
| Paddo |  | 120 | 44 | 23 | 21 | 21 | 56 | Đánh thường, Tấn công nhanh, Phòng thủ, Gầm thét |
| Pandora | Light | 108 | 13 | 21 | 49 | 37 | 58 | Thánh quang, Hào quang, Tập trung, Tê liệt |
| Party Elf | Wood | 98 | 15 | 15 | 23 | 22 | 54 | Roi gai, Hồi máu, Mưa hồi phục, Phòng thủ |
| Phase Hound | Wood | 100 | 45 | 13 | 11 | 20 | 62 | Tấn công nhanh, Đánh thường, Cuồng nộ, Chém xoáy |
| Pirate | Light | 108 | 25 | 20 | 23 | 18 | 45 | Đánh thường, Thánh quang, Tập trung, Hào quang |
| Primus Shieldmaster |  | 132 | 33 | 32 | 13 | 23 | 38 | Đánh thường, Khiêu khích, Phòng thủ, Dậm đất |
| Prismatic Illusionist | Lightning | 106 | 13 | 15 | 42 | 36 | 60 | Sét đánh, Bão sét, Tập trung, Gió băng |
| Prongbok | Wood | 106 | 35 | 17 | 16 | 16 | 52 | Đánh thường, Tấn công nhanh, Cuồng nộ, Chém xoáy |
| Prophet of the White Palm | Water | 91 | 20 | 22 | 33 | 35 | 54 | Băng tiễn, Hồi máu, Mưa hồi phục, Gió băng |
| Purgatos |  | 141 | 57 | 24 | 20 | 24 | 61 | Tấn công nhanh, Đánh thường, Tê liệt, Phòng thủ |
| Quahog |  | 141 | 32 | 27 | 10 | 22 | 41 | Đánh thường, Khiêu khích, Phòng thủ, Dậm đất |
| Quartermaster Gauj | Water | 107 | 35 | 23 | 25 | 15 | 44 | Đánh thường, Băng tiễn, Cuồng nộ, Bão tuyết |
| Rawr |  | 128 | 29 | 31 | 6 | 23 | 24 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Razorcrag Golem |  | 124 | 30 | 28 | 10 | 23 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Tấn công nhanh |
| Reaper General |  | 105 | 34 | 20 | 14 | 16 | 52 | Đánh thường, Chém xoáy, Cuồng nộ, Tấn công nhanh |
| Red Synja | Fire | 103 | 41 | 18 | 7 | 22 | 64 | Tấn công nhanh, Đánh thường, Tê liệt, Chém xoáy |
| Rejuvenator | Water | 97 | 23 | 22 | 31 | 28 | 50 | Băng tiễn, Hồi máu, Mưa hồi phục, Gió băng |
| Replicator | Dark | 109 | 13 | 17 | 48 | 33 | 58 | Cầu bóng tối, Màn đêm, Tập trung, Thiêu giáp |
| Repulsion Beast | Wood | 128 | 29 | 32 | 6 | 25 | 24 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
| Rok |  | 159 | 27 | 39 | 9 | 36 | 20 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Ruby Rifter |  | 103 | 31 | 20 | 14 | 20 | 50 | Đánh thường, Chém xoáy, Cuồng nộ, Tấn công nhanh |
| Sapphire Seer | Water | 108 | 15 | 25 | 52 | 37 | 60 | Băng tiễn, Bão tuyết, Tập trung, Tê liệt |
| Sarlac II |  | 149 | 25 | 34 | 8 | 20 | 28 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
| Serpenti |  | 144 | 55 | 23 | 20 | 24 | 62 | Tấn công nhanh, Đánh thường, Tê liệt, Phòng thủ |
| Shadow Archer | Dark | 133 | 44 | 24 | 19 | 29 | 55 | Đánh thường, Tấn công nhanh, Tê liệt, Cuồng nộ |
| Shadowcaster | Dark | 108 | 14 | 23 | 48 | 31 | 61 | Cầu bóng tối, Màn đêm, Tập trung, Gió băng |
| Shield Oracle | Light | 91 | 18 | 16 | 28 | 29 | 55 | Thánh quang, Hồi máu, Mưa hồi phục, Phòng thủ |
| Shredding Mantis | Wood | 123 | 49 | 21 | 17 | 20 | 62 | Tấn công nhanh, Đánh thường, Cuồng nộ, Phòng thủ |
| Shuffler | Fire | 113 | 14 | 19 | 51 | 34 | 56 | Roi lửa, Bão lửa, Tập trung, Gió băng |
| Sightless Farseer | Light | 111 | 12 | 17 | 44 | 31 | 55 | Thánh quang, Hào quang, Tập trung, Thiêu giáp |
| Silver Mech | Lightning | 140 | 38 | 37 | 11 | 25 | 38 | Đánh thường, Khiêu khích, Phòng thủ, Gầm thét |
| Silverbeak |  | 129 | 45 | 23 | 19 | 26 | 54 | Đánh thường, Tấn công nhanh, Tê liệt, Gầm thét |
| Sinister Silhouette | Dark | 132 | 59 | 26 | 24 | 26 | 62 | Tấn công nhanh, Đánh thường, Tê liệt, Phòng thủ |
| Sister | Light | 85 | 15 | 21 | 23 | 27 | 54 | Thánh quang, Hồi máu, Mưa hồi phục, Phòng thủ |
| Skyfall Tyrant | Dark | 105 | 30 | 23 | 23 | 19 | 47 | Đánh thường, Cầu bóng tối, Tập trung, Màn đêm |
| Skywing |  | 98 | 31 | 21 | 16 | 20 | 53 | Đánh thường, Tấn công nhanh, Chém xoáy, Gầm thét |
| Soboro |  | 121 | 39 | 25 | 15 | 20 | 50 | Đánh thường, Tấn công nhanh, Cuồng nộ, Thiêu giáp |
| Sol | Light | 100 | 8 | 20 | 42 | 30 | 60 | Thánh quang, Hào quang, Tập trung, Phòng thủ |
| Songweaver | Fire | 98 | 16 | 18 | 30 | 29 | 56 | Roi lửa, Hồi máu, Mưa hồi phục, Tập trung |
| Spelljammer | Lightning | 105 | 17 | 17 | 42 | 32 | 58 | Sét đánh, Bão sét, Tập trung, Gió băng |
| Spelljammer II | Lightning | 92 | 12 | 18 | 44 | 29 | 57 | Sét đánh, Bão sét, Tập trung, Phòng thủ |
| Spirit Scribe | Dark | 97 | 15 | 17 | 29 | 29 | 54 | Cầu bóng tối, Hồi máu, Mưa hồi phục, Tập trung |
| Steel Golem |  | 141 | 35 | 36 | 12 | 24 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Gầm thét |
| Stone Golem |  | 139 | 32 | 27 | 12 | 23 | 38 | Đánh thường, Khiêu khích, Giáp sắt, Dậm đất |
| Sun Elemental | Light | 106 | 13 | 22 | 50 | 41 | 59 | Thánh quang, Hào quang, Tập trung, Gió băng |
| Sun Seer | Light | 101 | 17 | 17 | 25 | 27 | 55 | Thánh quang, Hồi máu, Mưa hồi phục, Tập trung |
| Sunsteel Defender | Light | 134 | 31 | 28 | 6 | 22 | 42 | Đánh thường, Khiêu khích, Phòng thủ, Tấn công nhanh |
| Super Doxx | Light | 106 | 13 | 19 | 47 | 33 | 59 | Thánh quang, Hào quang, Tập trung, Thiêu giáp |
| Super Mechaz0r | Lightning | 111 | 15 | 14 | 42 | 27 | 58 | Sét đánh, Bão sét, Tập trung, Tê liệt |
| Sword of Akrane | Wood | 106 | 27 | 22 | 28 | 19 | 46 | Đánh thường, Roi gai, Cuồng nộ, Bão tuyết |
| Sworn Avenger | Dark | 108 | 14 | 20 | 53 | 37 | 58 | Cầu bóng tối, Màn đêm, Tập trung, Tê liệt |
| Sworn Defender |  | 125 | 32 | 29 | 10 | 25 | 37 | Đánh thường, Khiêu khích, Giáp sắt, Dậm đất |
| Syvrel | Light | 111 | 12 | 18 | 44 | 28 | 54 | Thánh quang, Hào quang, Tập trung, Phòng thủ |
| Taura | Lightning | 98 | 29 | 21 | 26 | 20 | 46 | Đánh thường, Sét đánh, Cuồng nộ, Bão sét |
| Tethermancer | Lightning | 106 | 13 | 17 | 46 | 36 | 58 | Sét đánh, Bão sét, Tập trung, Tê liệt |
| The Collective | Wood | 109 | 8 | 18 | 49 | 32 | 58 | Roi gai, Bão tuyết, Tập trung, Thiêu giáp |
| The Great Protector |  | 144 | 34 | 30 | 11 | 24 | 42 | Đánh thường, Khiêu khích, Giáp sắt, Gầm thét |
| Thunderhorn | Lightning | 128 | 25 | 33 | 7 | 19 | 23 | Đánh thường, Dậm đất, Gầm thét, Khiêu khích |
| Timekeeper | Light | 95 | 18 | 21 | 30 | 29 | 52 | Thánh quang, Hồi máu, Mưa hồi phục, Gió băng |
| Trinity Wing |  | 101 | 38 | 22 | 12 | 20 | 50 | Đánh thường, Tấn công nhanh, Chém xoáy, Cuồng nộ |
| Twilight Mage | Light | 116 | 14 | 19 | 47 | 34 | 58 | Thánh quang, Hào quang, Tập trung, Tê liệt |
| Unseven |  | 100 | 40 | 17 | 11 | 21 | 61 | Tấn công nhanh, Đánh thường, Cuồng nộ, Chém xoáy |
| Veteran Flamewing | Fire | 111 | 34 | 18 | 12 | 20 | 54 | Đánh thường, Tấn công nhanh, Chém xoáy, Gió băng |
| Void Hunter | Dark | 110 | 28 | 16 | 11 | 18 | 54 | Đánh thường, Tấn công nhanh, Chém xoáy, Gầm thét |
| War Talon |  | 119 | 49 | 21 | 18 | 17 | 62 | Tấn công nhanh, Đánh thường, Cuồng nộ, Phòng thủ |
| Whistling Blade |  | 116 | 47 | 28 | 15 | 20 | 56 | Tấn công nhanh, Đánh thường, Cuồng nộ, Phòng thủ |
| White Widow | Water | 106 | 37 | 21 | 17 | 18 | 62 | Tấn công nhanh, Đánh thường, Tê liệt, Chém xoáy |
| Windrunner |  | 137 | 44 | 23 | 19 | 25 | 51 | Đánh thường, Tấn công nhanh, Tê liệt, Cuồng nộ |
| Windstopper |  | 137 | 35 | 25 | 16 | 19 | 51 | Đánh thường, Chém xoáy, Phòng thủ, Gầm thét |
| Wings of Paradise |  | 147 | 53 | 28 | 22 | 35 | 56 | Đánh thường, Tấn công nhanh, Tê liệt, Gió băng |
| Xho | Fire | 104 | 14 | 17 | 55 | 34 | 58 | Roi lửa, Bão lửa, Tập trung, Phòng thủ |
| Xyle II | Light | 116 | 13 | 20 | 46 | 26 | 62 | Thánh quang, Hào quang, Tập trung, Gió băng |
| Yun |  | 130 | 42 | 24 | 17 | 21 | 52 | Đánh thường, Chém xoáy, Phòng thủ, Thiêu giáp |
| Zenrui | Dark | 100 | 13 | 24 | 46 | 32 | 58 | Cầu bóng tối, Màn đêm, Tập trung, Thiêu giáp |
| Zukong |  | 145 | 31 | 37 | 8 | 24 | 24 | Đánh thường, Dậm đất, Gầm thét, Giáp sắt |
| Zurael |  | 141 | 28 | 37 | 8 | 24 | 20 | Đánh thường, Dậm đất, Gầm thét, Cuồng nộ |
