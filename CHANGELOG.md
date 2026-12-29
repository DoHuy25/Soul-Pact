# Lịch sử thay đổi

Mọi thay đổi đáng chú ý của dự án được ghi tại đây.
Định dạng theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số phiên bản theo [Semantic Versioning](https://semver.org/lang/vi/).

## 1.2.0 — 2026-12-19

### Thêm mới

- **Lưu giữa trận.** Đầu mỗi vòng, game lưu máu, năng lượng, trạng thái và bậc chỉ số của cả 6 quái; TIẾP TỤC mở thẳng lại trận đang dở (đấu trường và hầm ngục).
- **Bảng điểm cao** của các file lưu trong Tháp vinh danh.
- Nút **Về màn hình chính** trong Cài đặt (ẩn khi đang trong trận).
- [Bảng cân bằng](Docs/BalancingTable.md) xuất từ dữ liệu thật; công cụ xuất có thêm cột năng lượng, trạng thái và hệ.
- 9 ca kiểm thử mới: `BattleSaveTests`, `RegressionTests`.

### Thay đổi

- Ô tìm kiếm và danh sách sắp xếp được thiết kế lại.
- Mỗi chế độ còn một bản đồ: Tàn tích (đấu trường), Thánh địa (hầm ngục).
- Danh mục còn 197 loài quái.

### Sửa lỗi

- Chế độ Khó: cả đội gục mà không có vàng thì không chơi tiếp được; nay được một lượt triệu hồi miễn phí.
- Máu trong hầm ngục có thể tăng 1 sau khi lưu rồi tải lại.
- Game bị tắt đúng lúc đang thay file lưu làm ô lưu hiện "Trống".

### Loại bỏ

- Đường dẫn cứng tới thư mục Downloads trong công cụ nhập quái; mã dựng bản đồ không còn dùng.
- Đội hình mẫu và bậc thang đối thủ cũ (`SampleRoster`, `OpponentData`), trang chào của mẫu Unity 2D, ảnh giao diện và ô bản đồ không còn dùng.

## 1.1.0 — 2026-12-12

Bản cập nhật chiều sâu chiến đấu, dựa trên khảo sát 5 trò chơi cùng thể loại: Pokémon Scarlet & Violet, Temtem, Cassette Beasts, Summoners War và Monster Sanctuary.

### Thêm mới

- **Năng lượng Hồn.** Mỗi quái có 0–5 năng lượng, vào trận với 1, +1 mỗi vòng, Phòng thủ hồi thêm 1. Chiêu có giá năng lượng; quái không đủ năng lượng cho chiêu nào thì tự dùng Thủ thế.
- **Trạng thái có thời hạn.**
  - Có 6 trạng thái: Bỏng, Độc, Choáng, Lá chắn, Hồi phục, Giải trừ.
  - Gắn vào 8 chiêu sẵn có.
  - Tác dụng cuối mỗi vòng và không cộng dồn.
- **Đội hình 2 trước – 1 sau.** Khi hàng trước còn quái, chỉ quái đánh xa hoặc chiêu đánh xa mới nhắm được hàng sau. Khiêu khích chỉ có tác dụng trong tầm với của đòn. Khi kéo chiêu, quái hàng sau được che chắn sẽ tối màu và hiện "ĐƯỢC CHE CHẮN".
- **Hệ nguyên tố.**
  - Có 6 hệ (Hoả, Thuỷ, Mộc, Lôi, Quang, Ám) và nhóm Vô hệ.
  - Đòn khắc chế gây ×1,5 sát thương kèm hiệu ứng phụ; đòn bị kháng gây ×0,75.
  - 167 trong 286 loài được gán hệ tự động.
- **Giao diện trận đấu:**
  - thanh năng lượng 5 ô dưới thanh máu;
  - biểu tượng trạng thái có ô gợi ý khi di chuột;
  - chữ bật lên "KHẮC!", "KHÁNG".
- **Bản đồ trận đấu dựng bằng Tilemap.** 4 bản đồ (Đấu trường Colosseum, Đấu trường Tàn tích, Hầm mộ, Thánh địa) thay cho ảnh nền, chọn ngẫu nhiên mỗi trận; chỗ đứng của 6 quái là các điểm đặt trên bản đồ. Công cụ `Tools > Battle Maps` dựng lại bản đồ mặc định. Ảnh nền cũ chỉ còn dùng khi thiếu bản đồ.
- **Tìm kiếm và sắp xếp** trong mọi danh sách quái: tìm theo tên, không phân biệt dấu; sắp xếp bằng danh sách thả xuống, mặc định theo cấp từ cao xuống thấp. Mỗi hàng tối đa 4 quái.
- Giao diện mới cho thông báo thắng, thua, kết quả trận và hộp thoại đầu hàng.
- Bộ sinh số ngẫu nhiên tiêm được (`IRandom`) cho phép kiểm thử mọi lần tung xúc xắc.
- 32 ca kiểm thử EditMode mới: `EnergyTests`, `StatusTests`, `RowTests`, `ElementTests`, `RandomInjectionTests`.
- Tài liệu [3.4 Đặc tả cơ chế chiến đấu](Docs/3.4-CoCheChienDau.md), [4.3 Kiến trúc phân tầng](Docs/4.3-KienTrucPhanTang.md), [4.5 SOLID và DI](Docs/4.5-SOLID-DI.md), [5.1–5.3 Kiểm thử](Docs/5.1-5.3-KiemThu.md); bổ sung mục Factory vào [4.6](Docs/4.6-DesignPattern.md).

### Thay đổi

- Bố cục trận đấu:
  - nền sáng hơn, phân rõ mặt đất và tường;
  - quái đứng theo đội hình 2 trước – 1 sau, áp dụng cho cả đấu trường lẫn hầm ngục.
- Thanh máu quái địch gọn lại: chỉ còn tên và thanh mỏng, nằm sát trên đầu quái.
- Cửa sổ quái sở hữu và thanh tìm kiếm được thiết kế lại cho đồng bộ với bách khoa quái.
- Ô chân dung quái địch trong cột thứ tự lượt dùng cùng màu nền với quái ta.
- Quái cận chiến chạy lên đánh và chạy về nhanh gấp đôi.
- Độ sắc nét đồ hoạ:
  - font pixel lọc Point;
  - Canvas khớp điểm ảnh nguyên;
  - thẻ quái vẽ đúng 100% kích thước ảnh gốc;
  - kích thước quái được làm tròn theo điểm ảnh màn hình.
- Ảnh giao diện và nền trận đấu không còn bị nén (trước đây BC7/DXT1 làm nhoè cạnh pixel); nền hầm ngục được dựng lại thành 1920 × 1080 trên lưới pixel nguyên và vẽ đúng 1:1.
- Tối ưu đồ hoạ:
  - Sprite dùng lưới Tight;
  - tách Canvas con cho các hiệu ứng chuyển động.

### Loại bỏ

- Dòng ghi công ở màn hình chính.
- Nút bật/tắt toàn màn hình trong Cài đặt; trò chơi luôn chạy toàn màn hình.
- Màu đỏ phủ lên quái địch trong trận; quái hiện đúng màu gốc.

## 1.0.0

Bản nền tảng.

### Thêm mới

- Trận đấu 3 đấu 3 theo lượt, thứ tự theo ưu tiên → tốc độ → ngẫu nhiên, giới hạn 50 vòng.
- Năm loại chiêu (sát thương, hồi máu, phòng thủ, khiêu khích, thay đổi chỉ số), bậc chỉ số −3…+3.
- Ba chiến lược AI: Ngẫu hứng, Hung hăng, Chiến thuật.
- Đấu trường xếp hạng 6 bậc, chiêu mộ quái của đối thủ.
- Hầm ngục 9 tầng rẽ nhánh với cổ vật, kho báu, ô nghỉ và trùm.
- Triệu hồi, kinh nghiệm và lên cấp, ba mức độ khó.
- 286 loài quái có hoạt ảnh.
- 3 ô lưu với lưu tự động và cách ly file hỏng.
- Cài đặt âm thanh, nhạc nền, toàn màn hình.
- Bộ kiểm thử EditMode cho lõi luật.
- Tài liệu phân tích, thiết kế và sơ đồ UML.

