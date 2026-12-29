<div align="center">

# SOUL PACT

**Trò chơi nhập vai chiến thuật theo lượt, 3 đấu 3, thu thập và triệu hồi quái vật**

![Unity](https://img.shields.io/badge/Unity-6000.6.9f1-000000?logo=unity)
![C#](https://img.shields.io/badge/C%23-9.0-239120?logo=csharp)
![Render](https://img.shields.io/badge/URP-2D-4a90d9)
![Tests](https://img.shields.io/badge/EditMode%20tests-191-success)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey)

Bài tập lớn học phần **MI4090 – Lập trình hướng đối tượng**
Đại học Bách khoa Hà Nội

</div>

---

## Mục lục

- [Giới thiệu](#giới-thiệu)
- [Tính năng](#tính-năng)
- [Cơ chế chiến đấu](#cơ-chế-chiến-đấu)
- [Cài đặt và chạy](#cài-đặt-và-chạy)
- [Điều khiển](#điều-khiển)
- [Kiến trúc](#kiến-trúc)
- [Cấu trúc thư mục](#cấu-trúc-thư-mục)
- [Kiểm thử](#kiểm-thử)
- [Tài liệu](#tài-liệu)
- [Tác giả](#tác-giả)
- [Bản quyền và tài nguyên](#bản-quyền-và-tài-nguyên)

---

## Giới thiệu

Người chơi vào vai một Triệu hồi sư: triệu hồi quái vật, xếp đội ba con và đưa chúng vào các trận đấu theo lượt. Mỗi lượt, mỗi quái chọn một chiêu bằng cách **kéo biểu tượng chiêu thả vào mục tiêu**; thứ tự hành động được quyết định bởi độ ưu tiên của chiêu rồi tới tốc độ.

Trò chơi có **197 loài quái** với chỉ số, bộ chiêu, hệ nguyên tố và hoạt ảnh riêng, cùng hai chế độ chính là **đấu trường xếp hạng** và **hầm ngục 9 tầng**.

Toàn bộ luật chơi được viết bằng C# thuần, tách hẳn khỏi Unity, nên có thể kiểm thử tự động mà không cần mở cảnh nào.

## Tính năng

| Nhóm | Nội dung |
|---|---|
| **Chiến đấu** | 3 đấu 3 theo lượt; kéo thả chiêu vào mục tiêu; thứ tự theo ưu tiên → tốc độ → ngẫu nhiên; giới hạn 50 vòng |
| **Chiều sâu chiến thuật** | Năng lượng Hồn, 6 trạng thái có thời hạn, đội hình hàng trước/hàng sau, 6 hệ nguyên tố |
| **Đấu trường xếp hạng** | 6 bậc từ Đồng tới Cao Thủ, mỗi bậc 3 phân hạng, đỉnh là Huyền Thoại; đối thủ mạnh dần theo hạng; thắng được chiêu mộ quái của đối thủ |
| **Hầm ngục** | Bản đồ 9 tầng rẽ nhánh, các ô Chiến đấu, Tinh anh, Kho báu, Nghỉ và Trùm; máu giữ nguyên giữa các trận; cổ vật tăng chỉ số cả đội |
| **Triệu hồi** | 3 lượt miễn phí, sau đó tốn vàng; trúng loài đã có được đổi thành kinh nghiệm |
| **Độ khó** | Dễ (mở khoá mọi quái), Thường, Khó (quái gục bị loại cho tới khi triệu hồi lại) |
| **AI đối thủ** | Ba chiến lược: Ngẫu hứng, Hung hăng, Chiến thuật |
| **Lưu trữ** | 3 ô lưu độc lập, lưu tự động sau mọi thay đổi và đầu mỗi vòng đấu (tắt game giữa trận, mở lại đánh tiếp), phát hiện và cách ly file hỏng |
| **Tra cứu** | Tháp tàng thư (bách khoa 197 loài, tìm theo tên, sắp xếp), Tháp vinh danh (thành tích và bảng điểm cao) |
| **Bản đồ trận đấu** | 2 bản đồ dựng bằng Tilemap (đấu trường Tàn tích, hầm ngục Thánh địa); chỗ đứng của quái đặt trực tiếp trên bản đồ |
| **Tuỳ chỉnh** | Âm lượng nhạc và hiệu ứng, chọn nhạc nền và nhạc chiến đấu |

## Cơ chế chiến đấu

| Cơ chế | Tóm tắt |
|---|---|
| **Năng lượng Hồn** | Mỗi quái có 0–5 năng lượng, +1 mỗi vòng. Chiêu mạnh tốn năng lượng, nên không thể dùng liên tục. Phòng thủ hồi thêm 1. |
| **Trạng thái có thời hạn** | Bỏng, Độc, Choáng, Lá chắn, Hồi phục và Giải trừ. Hiển thị bằng biểu tượng; di chuột vào để xem chi tiết. |
| **Đội hình** | 2 quái hàng trước, 1 quái hàng sau. Quái cận chiến chỉ với tới hàng sau khi hàng trước đã gục; quái đánh xa và chiêu đánh xa vượt được hàng. |
| **Hệ nguyên tố** | Hoả > Mộc > Lôi > Thuỷ > Hoả, Quang ⇄ Ám. Đòn khắc chế gây ×1,5 sát thương kèm hiệu ứng phụ; đòn bị kháng chỉ gây ×0,75. |

Đặc tả đầy đủ, kèm tham số và ánh xạ mã nguồn: [Docs/3.4-CoCheChienDau.md](Docs/3.4-CoCheChienDau.md).

## Cài đặt và chạy

### Chơi ngay (Windows, không cần Unity)

1. Tải file `.zip` ở trang [**Releases**](https://github.com/DoHuy25/Soul-Pact/releases/latest).
2. Giải nén toàn bộ, rồi chạy `SOUL PACT.exe`.

Nếu Windows SmartScreen cảnh báo (file chưa ký số), chọn **More info → Run anyway**.

### Mở mã nguồn bằng Unity

- **Unity 6000.6.9f1** (Unity 6), cài qua Unity Hub
- Windows 10/11; màn hình đề xuất 1920 × 1080
- Git

### Các bước

```bash
git clone https://github.com/DoHuy25/Soul-Pact.git
```

1. Mở **Unity Hub** → **Add** → **Add project from disk** → chọn thư mục `Soul-Pact`.
2. Mở dự án bằng đúng phiên bản Unity ở trên. Lần mở đầu tiên Unity sẽ nhập toàn bộ tài nguyên, mất vài phút.
3. Nếu dữ liệu quái chưa có, chạy menu **Tools → Build Game Data and Lobby**.
4. Mở cảnh `Assets/Scenes/MainMenu.unity` và bấm **Play**.

> Để chữ và hình pixel hiển thị sắc nét, đặt cửa sổ **Game** ở độ phân giải **1920 × 1080** và **Scale 1x**.

### Dữ liệu lưu

Các ô lưu nằm ở `Application.persistentDataPath` (`save_1.json` … `save_3.json`). File hỏng được giữ lại dưới tên `save_N.corrupt.json` để không mất dữ liệu.

## Điều khiển

| Thao tác | Tác dụng |
|---|---|
| Chuột trái | Chọn, bấm nút |
| Kéo chiêu → thả vào mục tiêu | Chọn chiêu và mục tiêu cho quái đang tới lượt |
| Di chuột vào chiêu hoặc biểu tượng trạng thái | Xem mô tả chi tiết |
| `Esc` | Đóng cửa sổ cài đặt |
| `F12` | Chụp màn hình vào `Docs/screens/` |

## Kiến trúc

Dự án chia thành bốn tầng; chiều phụ thuộc chỉ đi từ trên xuống.

```mermaid
flowchart TD
    View["<b>View</b> · Assembly-CSharp<br/>BattleView, BattleHud, LobbyView, DungeonView…<br/>chỉ hiển thị, chuyển thao tác người chơi"]
    Game["<b>Game</b> · Assembly-CSharp<br/>GameSession, GameAudio, adapter lưu file<br/>gốc lắp ráp (composition root)"]
    Meta["<b>Game.Meta</b> · C# thuần<br/>ArenaRun, DungeonRun, Ranks, SaveSlots, Balance"]
    Battle["<b>Game.Battle</b> · C# thuần<br/>Battle, Monster, SkillDef, TurnManager, IBattleAI, ISkillEffect"]
    Core["<b>Game.Core</b> · C# thuần<br/>IRandom, ngoại lệ miền"]
    View --> Game
    Game --> Meta --> Core
    Game --> Battle --> Core
    View --> Meta
    View --> Battle
```

- `Game.Core`, `Game.Battle` và `Game.Meta` đặt `noEngineReferences: true`: trình biên dịch không cho các tầng này gọi tới Unity, nên toàn bộ luật chạy được trong kiểm thử EditMode.
- **Mẫu thiết kế GoF** (3 mẫu, 2 nhóm):
  - **Strategy:** hiệu ứng chiêu (`ISkillEffect`) và AI đối thủ (`IBattleAI`).
  - **Observer:** sự kiện báo lỗi của `GameSession`.
  - **Adapter:** lưu file (`ISaveStorage`, `ISnapshotSerializer`).
- **Không tính là GoF:** `BattleAIs.Create` là Simple Factory; `TurnManager` là máy trạng thái dùng `enum TurnPhase`, không phải mẫu State.
- **Tiêm phụ thuộc:** tiêm qua hàm khởi tạo. Ví dụ `Battle(players, enemies, IRandom)` cho phép kiểm thử cố định mọi lần tung xúc xắc.
- **Dữ liệu:** dữ liệu tách khỏi mã. Chiêu và loài quái là `ScriptableObject` (`SkillData`, `MonsterData`); tham số kinh tế nằm trong `StreamingAssets/balance.json` và sửa được mà không cần biên dịch lại.

Phân tích chi tiết: [4.3 Kiến trúc phân tầng](Docs/4.3-KienTrucPhanTang.md), [4.5 SOLID và DI](Docs/4.5-SOLID-DI.md), [4.6 Mẫu thiết kế](Docs/4.6-DesignPattern.md).

## Cấu trúc thư mục

```
Soul-Pact/
├── Assets/
│   ├── Scripts/
│   │   ├── Core/          # Game.Core: IRandom, ngoại lệ miền
│   │   ├── Battle/        # Game.Battle: luật chiến đấu, AI, hiệu ứng chiêu
│   │   ├── Meta/          # Game.Meta: đấu trường, hầm ngục, xếp hạng, lưu trữ
│   │   ├── Data/          # ScriptableObject: SkillData, MonsterData, GameDatabase
│   │   ├── Game/          # GameSession, âm thanh, adapter lưu file
│   │   └── View/          # Toàn bộ giao diện (uGUI dựng bằng mã)
│   ├── Editor/            # Công cụ dựng dữ liệu, nhập sprite, danh mục loài
│   ├── Tests/EditMode/    # Kiểm thử NUnit (Game.Battle.Tests)
│   ├── Data/              # Tài sản chiêu và quái (.asset)
│   ├── Resources/         # Hình giao diện, font, nhạc
│   ├── StreamingAssets/   # balance.json, relics.json
│   └── Scenes/            # MainMenu, Lobby, SampleScene (trận đấu), Dungeon
├── Docs/                  # Tài liệu phân tích, thiết kế, kiểm thử, sơ đồ UML
├── Packages/
├── ProjectSettings/
├── CHANGELOG.md
└── README.md
```

## Kiểm thử

Dự án có **191 ca kiểm thử EditMode** viết bằng NUnit, kiểm tra trực tiếp lõi luật mà không cần chạy cảnh.

**Cách chạy:** Unity → **Window → General → Test Runner** → thẻ **EditMode** → **Run All**.

Hoặc bằng dòng lệnh (đóng Unity trước, máy đã kích hoạt giấy phép Unity; đổi đường dẫn tới `Unity.exe` cho đúng máy):

```powershell
& "<thư mục Unity 6000.6.9f1>\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile test.log | Out-Null
```

| Bộ kiểm thử | Nội dung |
|---|---|
| `BattleTests`, `TurnManagerTests` | Công thức sát thương, thứ tự lượt, khiêu khích, thắng/thua, máy trạng thái lượt |
| `SkillEffectTests` | Từng chiến lược hiệu ứng chiêu |
| `EnergyTests`, `StatusTests`, `RowTests`, `ElementTests` | Bốn cơ chế chiến đấu mở rộng |
| `AITests` | Ba chiến lược AI |
| `MetaTests`, `DungeonTests`, `BalanceTests` | Đấu trường, xếp hạng, hầm ngục, cấu hình cân bằng |
| `DomainModelTests`, `EncapsulationTests` | Bất biến của mô hình miền, tính đóng gói |
| `BattleSaveTests`, `RegressionTests` | Lưu và tải giữa trận; mỗi lỗi trong nhật ký lỗi một ca |
| `ErrorHandlingTests`, `RandomInjectionTests` | Xử lý lỗi, file lưu hỏng, tiêm bộ sinh số ngẫu nhiên |

Ma trận truy vết yêu cầu ↔ kiểm thử, nhật ký lỗi và kết quả chơi thử: [Docs/5.1-5.3-KiemThu.md](Docs/5.1-5.3-KiemThu.md).

## Tài liệu

| Mục | Tài liệu |
|---|---|
| 3.1 | [Luật chơi, Use Case và vòng lặp lượt](Docs/3.1-LuatChoi-UseCase-TurnLoop.md) |
| 3.2 | [Mô hình miền](Docs/3.2-MoHinhMien.md) |
| 3.3 | [Thuật toán AI](Docs/3.3-ThuatToan-AI.md) |
| 3.4 | [Đặc tả cơ chế chiến đấu](Docs/3.4-CoCheChienDau.md) |
| — | [Bảng cân bằng](Docs/BalancingTable.md) |
| 4.1 | [Sơ đồ lớp UML](Docs/4.1-UML-SoDoLop.md) |
| 4.2 | [Sơ đồ hành vi](Docs/4.2-SoDoHanhVi.md) |
| 4.3 | [Kiến trúc phân tầng](Docs/4.3-KienTrucPhanTang.md) |
| 4.4 | [Đóng gói, kế thừa, đa hình](Docs/4.4-DongGoi-KeThua-DaHinh.md) |
| 4.5 | [SOLID và tiêm phụ thuộc](Docs/4.5-SOLID-DI.md) |
| 4.6 | [Mẫu thiết kế](Docs/4.6-DesignPattern.md) |
| 5.1–5.3 | [Kiểm thử](Docs/5.1-5.3-KiemThu.md) |
| — | [Lịch sử thay đổi](CHANGELOG.md) |

Sơ đồ UML (nguồn Mermaid `.mmd` và ảnh `.png`) nằm trong [Docs/uml](Docs/uml).

## Tác giả

| Họ và tên | MSSV | Ngành |
|---|---|---|
| Đỗ Phạm Quang Huy | 202418916 | Toán – Tin, Đại học Bách khoa Hà Nội |

## Bản quyền và tài nguyên

Mã nguồn được viết cho mục đích học tập trong khuôn khổ học phần MI4090.

| Tài nguyên | Nguồn |
|---|---|
| Font **PixelPurl** | Igor Ovsyannykov (HipFonts), bản miễn phí dùng cho mục đích cá nhân; dự án bổ sung dấu tiếng Việt thành `PixelPurl-VN.ttf` |
| Ô và đồ vật của bản đồ trận đấu | *Pixel Art Top Down – Basic* (Cainos), *EPIC RPG World – Ancient Ruins (Free Demo)* (RafaelMatos), *Free Pixel Art Spell Effects*; chi tiết trong [CREDITS.md](CREDITS.md#battle-maps) |
| Nhạc nền | 16 bản nhạc của các tác giả Kaazoom, Guilherme Bernardes, Andorios, Nick Panek, RubyZephyr, Vespidaze, Toby Lane, Alex Morgan…; danh sách đầy đủ trong [CREDITS.md](CREDITS.md#music) |
| Hiệu ứng âm thanh, nhạc chiptune | Tạo riêng cho trò chơi bằng thủ tục sinh âm, không dùng mẫu âm thanh của bên thứ ba |
| Hình ảnh quái vật và giao diện | Thuộc về các tác giả tương ứng, chỉ dùng trong dự án với mục đích học tập, phi thương mại |

Chi tiết nguồn và giấy phép: [CREDITS.md](CREDITS.md).
