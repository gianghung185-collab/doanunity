# Coin Knight – Hiệp Sĩ Xu Vàng (Unity 2D Platformer)

Game được làm đúng theo tài liệu "Phân tích thiết kế trò chơi": 5 màn + 1 màn boss, 3 mạng, hệ thống tim máu,
xu đồng/bạc/vàng lớn, 6 loại bẫy, 6 loại quái (kể cả boss 3 giai đoạn), 5 vật phẩm, cửa hàng nâng cấp,
tính điểm, sao đánh giá, lưu tiến trình.

## Cách chạy
1. Mở **Unity Hub** → *Add* → *Add project from disk* → chọn thư mục `CoinKnight` này.
2. Chọn một bản Unity đã cài (khuyên dùng Unity 2021.3 LTS trở lên, kể cả Unity 6). Nếu Hub hỏi về phiên bản, chọn bản bạn đang có.
3. Lần đầu mở, Unity tự tạo scene `Assets/Scenes/Main.unity` (chỉ chứa Camera) và thêm vào Build Settings.
   Nếu không thấy scene, chọn menu **Coin Knight → Tạo lại scene Main**.
4. Bấm **Play**. Toàn bộ game (sprite, âm thanh, nhạc) được tạo bằng code nên không cần asset ngoài.
5. Xuất file chạy: menu **Coin Knight → Build Windows (.exe)**.

> Nếu bấm Play mà không điều khiển được: vào *Edit → Project Settings → Player → Other Settings → Active Input Handling*
> và chọn **Both** (hoặc *Input Manager (Old)*).

## Điều khiển
| Hành động | Bàn phím | Tay cầm |
|---|---|---|
| Di chuyển | A / D hoặc ← / → | Cần trái |
| Nhảy (giữ lâu nhảy cao hơn) | Space hoặc W | Nút A |
| Chạy nhanh | Shift | Nút X |
| Tấn công | J | Nút B |
| Tạm dừng | Esc | Start |

Kỹ thuật: nhảy đạp đầu quái nhỏ, coyote time 0,1s, đệm lệnh nhảy 0,1s, nhảy đôi (mở từ Màn 4 hoặc mua ở cửa hàng).

## Cấu trúc
- `Assets/Scripts/` – toàn bộ mã nguồn (vật lý tự viết, không dùng Physics2D).
  - `Game*.cs` luồng game + giao diện, `World.cs` màn chơi đang chạy, `Player.cs`, `Enemies.cs`, `Props.cs` (bẫy/vật phẩm),
    `LevelArt.cs` (vẽ nền), `Gfx.cs` + `SpriteData.cs` (pixel-art), `Sfx.cs` (âm thanh 8-bit), `Cfg.cs` (thông số).
- `Assets/Resources/Levels/level1..6.txt` – dữ liệu màn chơi, **mở bằng Notepad để tự chỉnh sửa** (mỗi ký tự = 1 ô).
- `Assets/Editor/ProjectSetup.cs` – tự tạo scene & menu tiện ích.

## Ký hiệu trong file màn chơi
`#` đất · `I` băng · `-` bục xuyên · `P` điểm xuất phát · `E` cờ đích · `C` checkpoint · `o` xu đồng · `$` xu bạc · `G` xu vàng lớn
`^` gai · `s` gai thò ra · `O` cưa quay · `F` cột lửa · `L` nham thạch · `c` bục vỡ · `~`/`=` bục di chuyển · `D` cửa khóa · `k` chìa khóa
`S` slime · `b` dơi · `p` nhện · `K` hiệp sĩ xương · `M` pháp sư · `X` boss
`h` bình thuốc · `H` tim vàng · `z` khiên · `y` giày tốc độ · `n` nam châm
Dòng đầu file: `@name`, `@theme` (0-5), `@time` (giây, 0 = không giới hạn), `@dark`, `@tip`.

Chúc bạn chơi vui!
