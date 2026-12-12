# Draws the function decomposition diagram (sơ đồ phân rã chức năng) of the game as a PNG.
from PIL import Image, ImageDraw, ImageFont

TREE = ("GAME ĐẤU TRƯỜNG TRIỆU HỒI", [
    ("1. Quản lý file và hệ thống", [
        "1.1 Tạo game mới, chọn độ khó (Dễ / Thường / Khó)",
        "1.2 Tiếp tục: tải 1 trong 3 file lưu",
        "1.3 Xóa file lưu",
        "1.4 Tự động lưu, giữ lại file hỏng",
        "1.5 Cài đặt: âm lượng, nhạc nền, toàn màn hình",
    ]),
    ("2. Quản lý quái", [
        "2.1 Triệu hồi quái (miễn phí / tốn vàng)",
        "2.2 Xem danh sách quái sở hữu",
        "2.3 Xem chỉ số và kỹ năng của quái",
        "2.4 Chọn đội hình 1–3 quái",
        "2.5 Sổ quái: tất cả / đã có / chưa có",
    ]),
    ("3. Đấu trường xếp hạng", [
        "3.1 Tìm đối thủ theo hạng",
        "3.2 Xem đội hình đối thủ",
        "3.3 Vào trận xếp hạng",
        "3.4 Nhận điểm hạng và EXP",
        "3.5 Chiêu mộ quái của đối thủ",
    ]),
    ("4. Hầm ngục", [
        "4.1 Sinh bản đồ 9 tầng",
        "4.2 Chọn ô đi tiếp",
        "4.3 Đánh quái hoang / tinh anh / trùm",
        "4.4 Nghỉ ngơi: hồi máu cả đội",
        "4.5 Kho báu: chọn cổ vật",
        "4.6 Bỏ cuộc, về sảnh",
        "4.7 Nhận thưởng, thu phục quái trùm",
    ]),
    ("5. Chiến đấu theo lượt", [
        "5.1 Hiển thị thứ tự lượt",
        "5.2 Chọn kỹ năng: kéo vào mục tiêu",
        "5.3 AI địch chọn hành động",
        "5.4 Thực thi lượt theo ưu tiên, tốc độ",
        "5.5 Bỏ cuộc",
        "5.6 Xác định thắng / thua",
    ]),
    ("6. Tháp vinh danh", [
        "6.1 Hạng hiện tại và cao nhất",
        "6.2 Số trận thắng / thua",
        "6.3 Số lần phá đảo hầm ngục",
        "6.4 Số quái và quái mạnh nhất",
    ]),
])

S = 2
F = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
FB = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
root_font, l1_font, l2_font = ImageFont.truetype(FB, 26 * S), ImageFont.truetype(FB, 17 * S), ImageFont.truetype(F, 14 * S)

COL_W, GAP, MARGIN = 300 * S, 24 * S, 40 * S
L1_H, L2_H, L2_GAP, INDENT = 62 * S, 58 * S, 14 * S, 26 * S
n = len(TREE[1])
W = MARGIN * 2 + n * COL_W + (n - 1) * GAP
rows = max(len(c) for _, c in TREE[1])
ROOT_Y, ROOT_H = 40 * S, 70 * S
L1_Y = ROOT_Y + ROOT_H + 70 * S
H = L1_Y + L1_H + 30 * S + rows * (L2_H + L2_GAP) + 40 * S

img = Image.new("RGB", (W, H), "white")
d = ImageDraw.Draw(img)
INK, LINE = (30, 34, 48), (70, 76, 96)
ROOT_BG, L1_BG, L2_BG = (40, 62, 110), (222, 232, 250), (248, 249, 252)


def wrap(text, font, width):
    words, lines, cur = text.split(), [], ""
    for w in words:
        t = (cur + " " + w).strip()
        if d.textlength(t, font=font) <= width: cur = t
        else: lines.append(cur); cur = w
    lines.append(cur)
    return lines


def box(x, y, w, h, text, font, bg, fg=INK, bold_border=False):
    d.rounded_rectangle((x, y, x + w, y + h), radius=8 * S, fill=bg, outline=LINE, width=(3 if bold_border else 2) * S)
    lines = wrap(text, font, w - 24 * S)
    lh = font.size * 1.25
    ty = y + (h - lh * len(lines)) / 2
    for ln in lines:
        d.text((x + w / 2, ty + lh / 2), ln, font=font, fill=fg, anchor="mm")
        ty += lh


rw = 620 * S
box((W - rw) / 2, ROOT_Y, rw, ROOT_H, TREE[0], root_font, ROOT_BG, "white", True)
bus_y = ROOT_Y + ROOT_H + 35 * S
d.line((W / 2, ROOT_Y + ROOT_H, W / 2, bus_y), fill=LINE, width=3 * S)
xs = [MARGIN + i * (COL_W + GAP) for i in range(n)]
d.line((xs[0] + COL_W / 2, bus_y, xs[-1] + COL_W / 2, bus_y), fill=LINE, width=3 * S)
for x, (title, children) in zip(xs, TREE[1]):
    d.line((x + COL_W / 2, bus_y, x + COL_W / 2, L1_Y), fill=LINE, width=3 * S)
    box(x, L1_Y, COL_W, L1_H, title, l1_font, L1_BG, bold_border=True)
    spine_x = x + INDENT / 2
    y = L1_Y + L1_H + 30 * S
    last_mid = None
    for c in children:
        box(x + INDENT, y, COL_W - INDENT, L2_H, c, l2_font, L2_BG)
        last_mid = y + L2_H / 2
        d.line((spine_x, last_mid, x + INDENT, last_mid), fill=LINE, width=2 * S)
        y += L2_H + L2_GAP
    d.line((spine_x, L1_Y + L1_H, spine_x, last_mid), fill=LINE, width=2 * S)

img.save("/home/claude/work/Docs/uml/2.1-so-do-phan-ra-chuc-nang.png")
print(img.size)
