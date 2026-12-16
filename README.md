# YunyunRE · Việt hóa và DENPA.EXE

Bản mod cộng đồng cho **Yunyun Syndrome!? Rhythm Psychosis** trên Windows x64. Bản Việt hóa có 7.037 mục văn bản, gồm 11 bảng nội dung và 160 kịch bản ANovel. DENPA.EXE thêm một câu chuyện lúc 3 giờ sáng, ba bài nhạc và bốn kết thúc. Nhân vật, giọng phản ứng, hoạt ảnh và hiệu ứng được nạp từ game bạn đã cài.

**[Tải YunyunRE-Setup.exe cho Windows x64](https://github.com/dangthailinh/YunyunRE/releases/latest/download/YunyunRE-Setup.exe)** · [Bản phát hành và SHA-256](https://github.com/dangthailinh/YunyunRE/releases/latest) · [Game trên Steam](https://store.steampowered.com/app/2914150/) · [Báo lỗi](https://github.com/dangthailinh/YunyunRE/issues)

## Cài bằng một nút

Bạn cần Windows 10 hoặc 11 x64, **4 GB trống** trên ổ chứa hồ sơ Windows và game Steam **build 27023341**. Bộ cài dùng .NET Framework có sẵn trên Windows. Bạn có thể cài bản Việt hóa và DENPA.EXE mà không cần Python, .NET SDK hay PowerShell.

1. Đăng nhập Steam bằng tài khoản sở hữu game. Mở game gốc một lần rồi thoát.
2. Mở `YunyunRE-Setup.exe` và bấm **Cài đặt**. Nếu đường dẫn tự nhận chưa đúng, bấm **Chọn thư mục…** rồi chọn nơi chứa `Yunyun_Syndrome.exe`. Steam có thể mở thư mục này từ **Library → Manage → Browse local files**.
3. Bấm **Chơi ngay**. Những lần sau, mở **YunyunRE** trên Desktop. Trong game, chọn **Tiếng Việt**, sau đó chọn **DENPA.EXE** ở menu chính hoặc nhấn **F8**.

Bộ cài đọc các tệp từ bản Steam trên máy, tạo bản sao trong thư mục tạm và kiểm tra SHA-256 trước khi đưa bản chơi vào `%LOCALAPPDATA%\YunyunRE\Game`. Bản phát hành chứa phần chênh lệch dữ liệu và `Denpa.dll`. Nút Play trên Steam vẫn mở game gốc.

![Giao diện tiếng Việt của DENPA.EXE](docs/screenshots/home.png)

## Chơi bằng tiếng Việt

Chọn **Tiếng Việt** trong phần ngôn ngữ của game. Gói dịch dùng vị trí `es-ES` và hiển thị hai lựa chọn English và Tiếng Việt. Nếu game đang dùng ngôn ngữ khác từ lần chơi trước, hãy chọn lại rồi mở DENPA.

Tại menu chính, chọn **DENPA.EXE** ngay phía trên **Thoát** hoặc bấm **F8**.

![Nút DENPA.EXE trong menu chính](docs/screenshots/title.png)

| Mục | Cách chơi |
| --- | --- |
| Web & 666ch | Đọc hai bài cùng ký hiệu, mở thảo luận rồi phản hồi chủ đề. |
| Hồ sơ | Ghép hai manh mối cùng ký hiệu để giải vụ việc. Bấm ô **Tiếp theo** bên trái khi cần gợi ý. |
| Đăng bài | Ghép ba mẩu câu, đăng bài rồi quyết định cách xử lý phản ứng của người xem. Có 216 tổ hợp. |
| Live | Chọn Tim, Cà khịa hoặc Hát theo yêu cầu. Mỗi lượt có 3 giây. Hoàn thành 10 lượt để nhận DP. |
| Phòng | Dùng DP mua và trưng bày vật phẩm. Trò chuyện, xoa đầu hoặc cho nhân vật nghỉ để thay đổi độ thân và thời gian. |
| Overload | Gõ **S D K L** hoặc bấm phím trên màn hình khi nốt chạm vạch. Đạt 65.000 điểm để qua bài. |
| Kết | Mở bộ sưu tập để xem điều kiện và phát lại những kết đã mở. |

**Esc** đưa bạn về màn trước khi đang live, chơi nhạc hoặc xem kết. Ở màn chính của DENPA, **Esc** hoặc **F8** đưa bạn về game. Các câu thoại mới dùng văn bản, kết hợp với giọng phản ứng có sẵn của nhân vật.

| Phòng live | Overload |
| --- | --- |
| ![Q-chan trong phòng live](docs/screenshots/live.png) | ![Bốn phím và hiệu ứng Perfect](docs/screenshots/rhythm.png) |

<details>
<summary>Điều kiện mở cả bốn kết (có tiết lộ nội dung)</summary>

- **Mất mạng là mất nước** — Giải 2.4G, đăng ít nhất một bài, xử lý xong drama và qua một bài nhạc.
- **Người xem cuối cùng** — Giải REC, đạt 500 fan và đáp đúng ít nhất 6 yêu cầu trong cùng một buổi live.
- **Ngủ đi, đồ quỷ** — Giải ZZZ, đạt 75 điểm thân và trưng bày ít nhất 3 món.
- **03:01 / Trời sáng** — Giải cả ba vụ, xem ba kết trước và qua cả ba bài nhạc.

</details>

## Gỡ mod và sao lưu

Đóng game, mở lại `YunyunRE-Setup.exe` cùng phiên bản, chọn **Gỡ mod** rồi xác nhận. Bộ gỡ đối chiếu từng tệp với danh sách đã cài, giữ lại tệp người chơi thêm hoặc sửa và dữ liệu tiến trình. Muốn chuyển sang phiên bản khác, gỡ bản hiện tại trước rồi mở EXE mới.

**Sao lưu** — Bấm Win + R và mở đường dẫn bên dưới. Sao chép `denpa-03.json` cùng `denpa-03.json.bak` nếu có. Các bản cài trên cùng tài khoản Windows dùng chung đường dẫn này. Trước khi thay đổi tệp, hãy đóng game.

~~~text
%USERPROFILE%\AppData\LocalLow\AllianceArts\Yunyun_Syndrome
~~~

## Trợ giúp cho bản EXE

| Hiện tượng | Cách xử lý |
| --- | --- |
| Bộ cài yêu cầu build 27023341 | Kiểm tra dòng `buildid` trong `steamapps\appmanifest_2914150.acf`. Chọn thư mục Steam gốc của đúng build. |
| Thiếu lối tắt Desktop | Bấm Win + R và mở `%LOCALAPPDATA%\YunyunRE\Game\Yunyun_Syndrome.exe`. |
| Thư mục đích đã có dữ liệu | Đóng game và chuyển thư mục `%LOCALAPPDATA%\YunyunRE\Game` sang nơi sao lưu trước khi cài lại. |
| Thiếu DENPA.EXE trong menu | Kiểm tra bạn đã mở lối tắt YunyunRE. Thử F8 tại menu chính. |
| Log ghi `SteamAPI_Init() failed` | Trong lần thử v1.0.0, DENPA vẫn chạy đủ ba bài nhạc. Các tính năng phụ thuộc Steamworks như thành tích và DLC chưa được xác nhận trên bản sao. |

Khi báo lỗi, gửi phiên bản YunyunRE, build game, phiên bản Windows và thông báo trên màn hình. Hãy ẩn tên tài khoản và đường dẫn cá nhân.

## Tự cài từ mã nguồn

Phần này dành cho người muốn chỉnh sửa hoặc tự biên dịch mod. [Tải mã nguồn dạng ZIP](https://github.com/dangthailinh/YunyunRE/archive/refs/heads/main.zip)

### Chuẩn bị

- Cài game trên Steam, **build 27023341** cho Windows x64, Unity 6000.0.58f2 Mono. Mở game gốc một lần rồi thoát. Đăng nhập Steam bằng tài khoản sở hữu game khi chơi.
- Cài [Python 3.11 x64](https://www.python.org/downloads/windows/) và chọn **Add python.exe to PATH**. Cài [.NET SDK 10 x64](https://dotnet.microsoft.com/download/dotnet/10.0) để biên dịch phần C#.
- Dành khoảng **6 GB trống** trên ổ chứa thư mục mod cho bản sao game, bản sao lưu và các tệp tạm. Lần đầu cần Internet để tải UnityPy và Mono.Cecil.
- Kiểm tra phiên bản trong PowerShell bằng hai lệnh sau. Dòng đầu cần hiện Python 3.11 hoặc mới hơn, dòng sau cần liệt kê SDK.

~~~powershell
python --version
dotnet --list-sdks
~~~

### Chạy tập lệnh

1. Nếu Windows đánh dấu tệp tải từ Internet, mở **Properties → Unblock → Apply** sau khi kiểm tra nguồn tải. Giải nén vào thư mục riêng, ví dụ `D:\Mods\YunyunRE`, bên ngoài thư mục game.
2. Mở thư mục chứa `install.ps1`. Nhấp vào thanh địa chỉ của File Explorer, gõ `powershell` và nhấn Enter.
3. Nếu Steam cài game ở đường dẫn mặc định, chạy lệnh sau.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\install.ps1
~~~

Nếu dùng thư viện Steam khác, chọn game trong **Library → Manage → Browse local files**. Sao chép đường dẫn thư mục chứa `Yunyun_Syndrome.exe` và dùng lệnh dưới đây ngay từ lần cài đầu. Đổi đường dẫn ví dụ thành đường dẫn vừa sao chép.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\install.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Yunyun_Syndrome"
~~~

Bộ cài đối chiếu SHA-256 của `App.dll` và `data.unity3d`, tạo bản sao tại `portable_build\YunyunSyndrome_Portable` rồi cài DENPA và tiếng Việt trên bản sao này. Thư mục `build` lưu dữ liệu để khôi phục. Hãy giữ cả hai thư mục trong suốt thời gian sử dụng.

Khi PowerShell in `Ready`, mở tệp sau trong thư mục mod.

~~~text
portable_build\YunyunSyndrome_Portable\Yunyun_Syndrome.exe
~~~

### Cập nhật và khôi phục bản cài từ mã nguồn

**Cập nhật** — Đóng game, cập nhật mã nguồn bằng `git pull --ff-only` hoặc giải nén ZIP mới vào cùng thư mục mod. Chạy lại lệnh cài. Bộ cài dùng lại bản sao game đã có. Muốn đổi nguồn game, hãy dùng thư mục mod mới.

**Gỡ cả hai phần** — Đóng game rồi chạy lệnh sau tại thư mục chứa `install.ps1`. Lệnh khôi phục các tệp gốc trong bản sao, gỡ `Denpa.dll` và giữ tiến trình để bạn có thể cài lại.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\install.ps1 -Restore
~~~

### Xử lý lỗi khi chạy tập lệnh

| Hiện tượng | Cách xử lý |
| --- | --- |
| `Game not found` | Truyền `-GameDir` trỏ đến thư mục chứa tệp EXE, cao hơn `Yunyun_Syndrome_Data` một cấp. |
| Sai build hoặc `Unexpected App.dll` | Kiểm tra build trong Steam và các mod đã cài. Dùng bản sạch đúng build 27023341 trong thư mục mod mới. |
| PowerShell chặn script | Kiểm tra nguồn ZIP, mở Properties của ZIP, chọn Unblock nếu có rồi giải nén lại. |
| Python hoặc SDK thiếu | Cài đúng bản x64 và mở lại PowerShell. Chạy hai lệnh kiểm tra trong phần Chuẩn bị. |
| Tải gói thất bại | Kiểm tra kết nối tới PyPI và NuGet rồi chạy lại lệnh cài. |
| Game mở lại qua Steam hoặc thiếu DENPA.EXE | Mở đúng EXE trong `portable_build` sau khi cài xong. Kiểm tra Steam đang hoạt động và chạy lại bộ cài để phục hồi cấu hình bản sao. |
| `Game files changed since last build` | Tệp bản sao đã khác danh sách kiểm tra. Giữ thư mục hiện tại và cài từ game sạch trong một thư mục mới. |
| `LỖI LƯU` | Sao lưu hai tệp tiến trình trước, kiểm tra quyền ghi và dung lượng ổ đĩa. Game tự thử bản `.bak` nếu tệp chính hỏng. |

Khi báo lỗi, gửi build game, phiên bản Python và SDK, lệnh đã chạy cùng phần thông báo lỗi liên quan. Ẩn tên tài khoản và đường dẫn cá nhân trong log.

## Chỉnh sửa và kiểm thử

- [Mã nguồn DENPA](src/Denpa) — `Entry.cs` đưa `DenpaScene` vào luồng màn hình của game. `NativeUI.cs`, `Desktop.cs`, `Room.cs` và `Presentation.cs` dựng giao diện và điều khiển nhân vật. `Network.cs`, `Cases.cs`, `Live.cs`, `Story.cs` phụ trách hoạt động và hội thoại. `Overload.cs` và `Tracks.cs` phụ trách nhạc, nốt và chấm điểm. `Profile.cs` lưu tiến trình.
- [Bản dịch](vi.json) — Sửa nội dung chuỗi, giữ thứ tự, số mục, ký hiệu định dạng và mã xuống dòng. [Công cụ Việt hóa](tools/viet_hoa.py) dùng UnityPy 1.25.4 để đóng gói rồi đọc lại các bảng và kịch bản.
- [Bộ build](tools/denpa.ps1) — Biên dịch bằng Roslyn, dùng Mono.Cecil 0.10.0 để đăng ký `Denpa.Entry.Install` tại `App.Main.Start` trên bản sao. Các DLL tham chiếu đến từ bản game của người chơi.

Sau lần cài đầy đủ, đóng game và chạy lệnh tương ứng từ thư mục mod.

~~~powershell
# Kiểm tra bản dịch bằng cách đóng gói tạm và đọc lại
.\.venv\Scripts\python.exe .\tools\viet_hoa.py

# Biên dịch riêng mã C#
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tools\denpa.ps1 -CompileOnly

# Cài lại DENPA và kiểm thử trong game
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tools\denpa.ps1 -QA

# Chạy thêm cả ba bài nhạc theo thời gian thực
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\tools\denpa.ps1 -FullQA
~~~

[Quality.cs](src/Denpa/Quality.cs) dùng hồ sơ DENPA tạm, tắt tiếng trong lần kiểm thử và chạy bàn phím mô phỏng của Unity. Kết quả nằm ở `portable_build\YunyunSyndrome_Portable\denpa-qa.txt`. Kiểm tra dòng `PASS ALL` cuối tệp.

### Đóng gói lại bộ cài

Trên Windows x64, cài từ mã nguồn và chạy thử thành công trước. Đặt `$gameDir` trỏ đến bản Steam gốc chứa 344 tệp của build 27023341. Dùng Python trong môi trường vừa tạo.

~~~powershell
$gameDir = "C:\Program Files (x86)\Steam\steamapps\common\Yunyun_Syndrome"
.\.venv\Scripts\python.exe .\installer\pack.py $gameDir
.\.venv\Scripts\python.exe .\installer\build.py
~~~

[pack.py](installer/pack.py) dùng MSDelta của Windows để tạo bản vá từ thư mục Steam và bản đã dịch. Riêng với `data.unity3d`, công cụ so sánh từng nhóm khối giải nén của `resources.assets`. [build.py](installer/build.py) dùng Roslyn của .NET SDK để tạo chương trình WinForms x64 chạy trên .NET Framework. Kết quả nằm trong `build\release\YunyunRE-Setup.exe` và `build\release\SHA256SUMS.txt`.

Đây là dự án của người chơi. Game, nhân vật, âm thanh và hình ảnh thuộc các chủ sở hữu tương ứng. Để chia sẻ bản mod, hãy gửi liên kết repo cho người chơi tự cài từ bản game của họ.
