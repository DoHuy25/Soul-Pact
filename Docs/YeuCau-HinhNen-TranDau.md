# Yêu cầu vẽ hình nền trận đấu — SOUL PACT

Tài liệu dành cho người vẽ hình nền cho hai màn chiến đấu của trò chơi SOUL PACT, một game nhập vai theo lượt 3 đấu 3 theo phong cách pixel art.
Mục tiêu: đưa ảnh vào game **không phải co giãn hay nén lại**, để giữ nguyên độ sắc nét như bản vẽ.

Gửi kèm tài liệu này:

| File | Nội dung |
|---|---|
| `arena_main_hien_tai.png` | Nền đấu trường hiện tại, dùng tham khảo bố cục và không khí |
| `dungeon_battle_bg_hien_tai.png` | Nền hầm ngục hiện tại, dùng tham khảo |
| `mau_vung_dau_truong.png`, `mau_vung_ham_nguc.png` | Ảnh mẫu đánh dấu các vùng giao diện và chỗ quái đứng (mục 3) |

---

## 1. Sản phẩm cần giao

| # | Màn | Tên file giao | Bối cảnh |
|---|---|---|---|
| 1 | Đấu trường | `arena_main.png` | Đấu trường đá kiểu La Mã: khán đài, cổng vòm, sân cát |
| 2 | Hầm ngục | `dungeon_battle_bg.png` | Vùng đất kỳ ảo ngoài trời: núi đá, tinh thể tím, bãi cỏ |

Với **mỗi** ảnh, giao **hai** file:
- **Bản gốc** theo lưới pixel (mục 2.2), ví dụ `arena_main_480x270.png`.
- **Bản hoàn chỉnh 1920 × 1080** phóng từ bản gốc theo đúng quy tắc ở mục 2.2. Đây là file đưa vào game.

## 2. Thông số kỹ thuật (bắt buộc)

### 2.1 File

| Thông số | Yêu cầu |
|---|---|
| Kích thước bản hoàn chỉnh | **Đúng 1920 × 1080 px** (16:9). Không chấp nhận kích thước khác, kể cả lệch 1 px. |
| Định dạng | **PNG**. Không dùng JPG/JPEG, kể cả ở bước trung gian. |
| Màu | RGB 8-bit mỗi kênh, hệ màu sRGB. |
| Kênh trong suốt | Không cần. Ảnh phủ kín, không có điểm ảnh trong suốt hay bán trong suốt. |
| Nội dung | Không có chữ, logo, watermark, khung viền, nhân vật, quái vật hay giao diện. |

### 2.2 Pixel art: lưới và cách phóng

Game hiển thị nền **1 điểm ảnh của file = 1 điểm ảnh màn hình** ở 1080p. Để các ô pixel vuông và sắc cạnh:

1. Vẽ trên canvas gốc **480 × 270 px**. Mỗi pixel vẽ sẽ thành một ô **4 × 4** trên màn hình.
   Nếu cần ô to hơn thì được dùng **384 × 216 px** (ô 5 × 5) hoặc **640 × 360 px** (ô 3 × 3), nhưng **mỗi ảnh chỉ dùng một lưới**.
2. Phóng lên 1920 × 1080 bằng **Nearest Neighbor**, đúng **×4**, **×5** hoặc **×3** theo lưới đã chọn.
   - Photoshop: Image Size → Resample: *Nearest Neighbor (hard edges)*.
   - Aseprite: Export → Resize 400%.
3. Không được:
   - phóng theo tỉ lệ lẻ;
   - phóng bằng Bilinear, Bicubic hay các công cụ phóng ảnh bằng AI;
   - vẽ trực tiếp ở 1920 × 1080 rồi giả pixel bằng hiệu ứng.

Quy tắc khi vẽ trên canvas gốc:
- **Không khử răng cưa:** mọi nét vẽ, cạnh hình và chữ đều tắt anti-aliasing.
- **Không làm mềm:** không dùng bút mềm, không làm mờ (blur), không dùng chuyển màu mịn (gradient) giữa các pixel. Bóng và chuyển sắc làm bằng các mảng màu rời hoặc dithering.
- **Bảng màu hạn chế:** khuyến nghị tối đa 64 màu cho mỗi ảnh. Không dùng nhiều sắc gần giống nhau làm bẩn cạnh.
- **Mỗi pixel là một màu đặc**, không có pixel nửa trong suốt.

### 2.3 Kiểm tra trước khi giao

- [ ] Bản hoàn chỉnh đúng 1920 × 1080; bản gốc đúng 480 × 270 (hoặc lưới đã thống nhất).
- [ ] Phóng 400% bản hoàn chỉnh thì mọi ô là hình vuông cùng cỡ (4 × 4 hoặc cỡ đã chọn), cạnh cứng, không có viền mờ.
- [ ] Bản hoàn chỉnh thu nhỏ lại đúng hệ số đã phóng (÷4, ÷5 hoặc ÷3) bằng Nearest Neighbor phải trùng khớp từng điểm ảnh với bản gốc.
- [ ] Không có điểm ảnh trong suốt; file là PNG, không qua JPG.

## 3. Bố cục và các vùng của màn hình

Xem `mau_vung_dau_truong.png` và `mau_vung_ham_nguc.png`. Toạ độ tính bằng px trên ảnh 1920 × 1080, gốc (0, 0) ở góc **trên bên trái**.

| Vùng | Toạ độ (x; y) | Có gì đè lên | Yêu cầu với nền |
|---|---|---|---|
| **A** Cột thứ tự lượt | x 0–140; y 0–720 | Cột chân dung quái | Ít chi tiết, tông trầm |
| **B** Dòng thông báo | x 360–1560; y 0–64 | Khung chữ tối | Không đặt chi tiết quan trọng |
| **C** Nút | x 1540–1920; y 0–120 | Nút Đầu hàng, nút Cài đặt | Ít chi tiết |
| **D** Thẻ quái phe ta | x 0–1920; y 880–1080 | 3 thẻ quái và ô chiêu | Nền vẫn liền mạch phía dưới thẻ nhưng nên tối dần, không có chi tiết sáng |
| **E** Mặt đất, chỗ quái đứng | x 260–1660; Đấu trường y 705–895; Hầm ngục y 680–860 | Chân 6 con quái (vòng đỏ trong ảnh mẫu) | **Mặt phẳng, thông thoáng**: không vật cản cao, không hố, không bậc; phối cảnh nhìn ngang hơi chếch xuống |
| **F** Thân quái | x 260–1660; khoảng 350 px phía trên vùng E | Thân quái (cao khoảng 350 px) và thanh máu quái địch | Tường hoặc cảnh xa phía sau, **độ tương phản thấp** để quái nổi lên |

Vị trí chân quái (tâm vòng đỏ), với y chạy từ mép trên đến mép dưới của vùng E:
- **Phe ta**, bên trái: hai con hàng trước ở x = 640 (một ở mép trên, một ở mép dưới vùng E), một con hàng sau ở x = 380, giữa vùng E.
- **Phe địch**, bên phải: đối xứng qua giữa màn hình, x = 1280 và x = 1540.

Yêu cầu chung về bố cục:
- **Ranh giới đất – tường rõ ràng**, nằm ngay trên vùng E. Quái phải trông như đứng trên mặt đất, không đứng trên tường.
- **Cân đối trái – phải**, vì hai phe đứng đối xứng. Tránh để một bên nặng chi tiết hơn hẳn.
- **Không có vật thể** (cột, cây, đá lớn) đặt ngay chỗ chân quái hoặc che thân quái.

## 4. Màu sắc và độ sáng

- **Tông tổng thể:** trung bình đến hơi tối. Quái là pixel art sáng, có viền, nên nền không được sáng hơn quái.
- **Vùng E và F:** độ bão hoà vừa phải. Tránh mảng **đỏ** hoặc **xanh lơ** lớn và rực, vì game dùng hai màu này cho vòng triệu hồi hai phe và chữ sát thương.
- **Nguồn sáng:** một hướng nhất quán, khuyến nghị từ trên xuống, hơi chếch. Bóng đổ trên mặt đất nhẹ, để game tự vẽ bóng dưới chân quái.
- **Tham khảo không khí:** giữ đúng chủ đề của hai ảnh hiện tại, nhưng sạch và sắc nét hơn.

## 5. Đưa vào game (dành cho nhóm phát triển)

| Ảnh | Ghi đè vào |
|---|---|
| Đấu trường | `Assets/Sprites/Backgrounds/Arena/arena_main.png` |
| Hầm ngục | `Assets/Resources/Castle/dungeon_battle_bg.png` |

Game đã được thiết lập sẵn:
- **Không nén:** ảnh được nhập dạng RGBA thô.
- **Lọc Point:** khi hiển thị không làm mịn điểm ảnh.
- **Vẽ đúng 1:1:** mỗi điểm ảnh của file là một điểm ảnh màn hình ở 1080p. Đấu trường dùng `Pixels Per Unit = 108`; hầm ngục tự tính theo chiều cao ảnh.

Chỉ cần ghi đè file, không phải chỉnh gì thêm. Nếu muốn dời chỗ quái đứng cho khớp ảnh mới, sửa các hằng số `ArenaTop/ArenaBottom` và `DungeonTop/DungeonBottom` trong `BattleView.cs`.
