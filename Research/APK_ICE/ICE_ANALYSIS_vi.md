# ICE trong APK 1.11.0 (11100)

Ngày kiểm tra: 2026-11-16. Phạm vi: ICE của **queue** (`FreezeQueueBlockDef`), khác `FrozenTopBlockDef` trên board.

## Kết luận từ mã native

- ICE được tạo sẵn với `freezeThickness` của level. `unitCount` là số điểm màu riêng, không phải số lớp băng.
- Khi còn băng, block không đạt điều kiện chọn. Click vào chính ICE không gọi hàm giảm băng trong luồng chọn thông thường.
- Khi **một block khác được lấy khỏi queue**, các ICE đang đăng ký sự kiện và có `gridPosition.y <= 2` giảm **1 lớp**. Với tọa độ queue không âm, đây là ba hàng `y = 0, 1, 2` (đếm từ đầu queue).
- Không có điều kiện cùng màu, cùng cột hoặc đứng sát nhau trong callback giảm băng.
- ICE ở `y >= 3` không giảm lớp qua sự kiện này. Khi được dồn vào ba hàng đầu, nó bắt đầu đủ điều kiện cho những sự kiện sau.
- Sự kiện giảm băng chạy **trước** bước cập nhật đầu cột và dồn queue của luồng lấy block `brz`.
- Về 0: phát callback hết băng; số điểm màu còn nguyên. Block vẫn cần đạt điều kiện đầu cột để được chọn. Không tự đưa block vào tray.
- UI dùng số lớp băng khi `freezeThickness >= 1`; hết băng thì dùng `unitCount`.

Ví dụ: ICE có 3 lớp ở hàng `y = 0`. Lấy thành công ba block khác ra khỏi queue: `3 → 2 → 1 → 0`. Sau đó ICE mới có thể được chọn theo điều kiện queue/tray. Không cần đợi ba block đó ăn hết điểm màu để hàm giảm băng chạy.

## Dấu vết xác nhận

Địa chỉ dưới đây là virtual address trong ELF ARM64, không cộng ASLR. Tên obfuscated lấy từ metadata cùng APK.

| Địa chỉ | Hàm | Bằng chứng |
|---|---|---|
| `0x387d298` | `FreezeQueueBlockDef.CreateInstance` | Copy `gridPosition` từ definition `+0x10` sang runtime `+0x10`; copy `freezeThickness` từ `+0x28` sang `+0x50`; `unitCount` sang `+0x2c`. |
| `0x3877bd0` / `0x387d290` | `dh.bnp` / `FreezeQueueBlockDef.get_BlockType` | Cùng trả enum `3` (Freeze). Visual cũng cast về đúng type được factory dùng. |
| `0x3877be8` | `dh.bny` | Trả `frontFlag && freezeThickness < 1`; virtual slot 6. |
| `0x3876b94` | `QueueGridManager.brm`, nhánh chọn | Gọi virtual slot 6, chỉ gọi `brz` khi kết quả true. |
| `0x3877f40` | `dh.boe` | Tạo delegate `dh.bpl`, đăng ký bằng `QueueGridManager.bra`. |
| `0x3872168` | `QueueGridManager.bra` | Thêm delegate vào event runtime `+0x60`. |
| `0x3877fcc` | `dh.bof` | Gỡ cùng delegate bằng `QueueGridManager.brb`. |
| `0x3878058` | `dh.bpl` | Bỏ qua nếu `other == this` hoặc trường `gridPosition.y` (`+0x14`) > 2; còn lại gọi `bpm`. |
| `0x3878074` | `dh.bpm` | Tính `thickness - 1`; kết quả âm thì return. Ghi lại `+0x50`, gọi callback thay đổi `+0x60`; nếu về 0 gọi callback hết băng `+0x58`. Không ghi `unitCount`. |
| `0x38799f4` | `QueueGridManager.brz` | Xóa block khỏi dictionary queue (`0x3879ad0`), gỡ hook của block (`0x3879ae4`), phát sự kiện `+0x60` với block đó (`0x3879b04–0x3879b1c`), rồi cập nhật đầu cột (`0x3879b24`) và dồn cột (`0x3879b30`). |
| `0x3879268` | `QueueGridManager.brl` | Tìm `y` nhỏ nhất theo cột, cập nhật cờ đầu cột `+0x30`. |
| `0x37fe394` | `FreezeBlockVisual.bjf` | Chọn số hiển thị: còn băng dùng `+0x50`, hết băng dùng `+0x2c`. |

Kiểm tra chéo delegate: GOT `0x7b68c10` trỏ ô metadata `0x7d2da28`, giá trị `0x600199ef`. Giải mã theo Unity `GlobalMetadataFileInternals.h` được method definition index `52471`, tức `QueueGridSystem.Logic.dh.bpl`, token `0x06000403`. Nhờ vậy không suy đoán callback chỉ từ tên lớp.

Pseudocode diễn giải từ native (tên biến đặt lại cho dễ đọc, không phải C# gốc):

```csharp
bool CanSelect() => isFrontOfColumn && freezeThickness <= 0;

void OnOtherBlockRemoved(QueueBlock other)
{
    if (other == this || gridPosition.y > 2) return;
    ReduceIceOneLayer();
}

void ReduceIceOneLayer()
{
    int next = freezeThickness - 1;
    if (next < 0) return;
    freezeThickness = next;
    OnIceChanged?.Invoke(this);
    if (freezeThickness <= 0) OnThawed?.Invoke(this);
}
```

## Nhánh booster riêng

`Gamio.Ant.Gameplay.Boosters.kh.dvi` (`0x381fa4c`) có nhánh cast Freeze, gọi `dh.bpm` trong vòng lặp đến khi hết băng (`0x381fb0c–0x381fb2c`). Nhánh này không đi qua kiểm tra `y <= 2` của callback thường. Chưa xác nhận tên booster hiển thị trên UI từ riêng đoạn mã này; không gán nó cho Sweet Pick/UFO dựa trên phỏng đoán.

## Áp dụng vào prototype Unity

Đã thay quy tắc mô phỏng cũ `piece.FreezeLeft--` khi click ICE bằng nhánh thường đã xác minh:

- `FlowGame.SelectQueueColumn`: ICE còn băng chỉ báo bị chặn, không thay đổi băng/điểm màu.
- `FlowQueue.TakeFront`: chặn lấy ICE còn băng; sau một lần lấy block thành công, giảm một lớp cho ICE ở `Row <= 2` trước khi cập nhật hàng.
- Cập nhật `Row`/`Column` sau lấy block, trả block, shuffle, ưu tiên màu và mở Pipe, để ICE sử dụng đúng vị trí hiện tại. Trả/shuffle/ưu tiên block không tự làm giảm băng.
- Khi Pipe prototype bị thay bằng các phần con, việc lấy parent khỏi queue đi qua cùng đường giảm băng, một lần. Bản thân mechanic Pipe vẫn là mô phỏng, chưa khôi phục đầy đủ hành vi APK.
- `FlowUI`: còn băng hiển thị `ICE <số lớp>`, hết băng hiển thị số điểm màu của slime.

Kiểm tra tự động bằng runtime thật trong `Tools/ReplayQueueChecks/IceQueueChecks.cs`: **11/11 tình huống qua**, gồm bấm ICE bị chặn, khác màu/cột, ngưỡng hàng, thứ tự trước dồn hàng, giữ nguyên điểm màu, trả/shuffle/ưu tiên queue, Pipe và màn mở đầu level 6 của A/B/C. Ở level 6, ba block giữa làm hai ICE ngoài cùng giảm `3 → 0`, còn ICE giữa từ hàng 3 lên đầu giữ lại 1 lớp; chọn tiếp ICE bên làm lớp cuối cùng đó tan.

- `dotnet run --project Tools/ReplayQueueChecks -- E:/FLow`: 11 tình huống ICE và **600/600 lượt mô phỏng level 1–5** qua; vẫn thắng không dùng booster, giữ nguyên inventory/số điểm từng block qua replay.
- `dotnet build Tools/ReplayQueueChecks -p:CheckEditor=true --no-restore`: toàn bộ script runtime/editor biên dịch với references Unity 6000.3.15f1, **0 warning, 0 error**.
- Đây là kiểm tra logic bằng console harness, chưa phải lần chơi trực tiếp trong Unity Editor. Nhánh booster riêng bên trên chưa được gán vào booster prototype.

## Nguồn và giới hạn

- APK: `C:/Users/passl/Downloads/Bug_Test_1.11.0_11100.apk`.
- SHA-256 APK: `D5862837CA1637BB46D713B53B026EE573DDBB2073743D03434F88270738DF0E`.
- Hai member đọc từ cùng APK: `lib/arm64-v8a/libil2cpp.so` và `assets/bin/Data/Managed/Metadata/global-metadata.dat` (metadata v39).
- SHA-256 ELF: `518EC81C08C9EF0AF01B38B3ACDEA72D0D514A16C5D0DAFEC949728A0927647A`.
- SHA-256 metadata: `587659D5B3DCB01A25BB033E39AE989887ADEE67DF7A30661D306B6EF2934500`.
- Phương pháp: parser offline `Tools/inspect-apk-ice.cjs`, đối chiếu layout với headers IL2CPP của Unity 6000.3.15f1; disassemble bằng LLVM có sẵn trong Unity Android NDK. Đây là bằng chứng shell/native thông thường, không phải REA Evidence.
- Giữ lại `assembly_gameplay_index.json`, `metadata_usage_crosscheck.json`, `ice_direct_calls.json`, `queue-disassembly-annotated.txt`, `freeze-visual-disassembly-annotated.txt`, `ice-booster-disassembly.txt` trong thư mục này để kiểm tra lại.
- Chưa chạy APK trên thiết bị/emulator; chưa kiểm thử animation hoặc mọi đường đi booster/link. Các kết luận chính mô tả những nhánh native đã lần theo, không khẳng định đã test trực tiếp trong game.
