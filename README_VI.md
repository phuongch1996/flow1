# FLow — Unity gameplay prototype dựng từ APK Bug_Test_1.11.0

**Đây là một project Unity có mã C# mới viết để tái tạo/kiểm thử gameplay dựa trên dữ liệu level đã trích. Đây KHÔNG phải source C# nguyên bản của trò chơi.** APK gốc được build bằng Unity 6000.3.15f1 + IL2CPP; body các hàm native không được phục hồi. Không thể khẳng định mô phỏng này chạy giống game gốc 100%.

## Mở project trên máy Windows (đúng đường dẫn yêu cầu)

1. Giải nén toàn bộ file ZIP dự án vào `E:\FLow` sao cho tồn tại `E:\FLow\Assets`, `E:\FLow\Packages`, `E:\FLow\ProjectSettings`.
2. Mở **Unity Hub → Add → Add project from disk** → chọn thư mục `E:\FLow`.
3. Dùng **Unity 6**, ưu tiên **6000.3.15f1** (phiên bản mà APK đã dùng). Nếu Hub hỏi nâng/chuyển editor, hãy sao lưu trước khi đồng ý.
4. Đợi Unity import assets và UGUI package, mở `Assets/Scenes/Game.unity`, rồi bấm **Play**.
5. Trong Game View, chọn tỷ lệ **9:16 / Portrait** để xem UI đúng như game mobile. Dùng chuột để chọn block ở hàng đợi.
6. Nếu scene tự tạo bị mất script: **FLow → Rebuild Main Scene** rồi mở lại `Game.unity`.

**Nếu bấm các nút UI mà không có tác dụng:** vào `Edit → Project Settings → Player → Active Input Handling` và chọn **Both** hoặc **Input Manager (Old)**, khởi động lại Editor nếu được hỏi.

## Cấu trúc

- `Assets/Scenes/Game.unity`: scene duy nhất chứa `FlowBootstrap`.
- `Assets/Scripts/Runtime/FlowGame.cs`: vòng lặp gameplay, level, queue/tray, booster và win.
- `Assets/Scripts/Runtime/FlowBoard.cs`: xử lý pixel, màu, ô biên, khóa/chìa cơ bản.
- `Assets/Scripts/Runtime/FlowQueue.cs`: 3–5 cột queue, thứ tự y và xử lý thử Pipe.
- `Assets/Scripts/Runtime/FlowUI.cs`: tạo UI uGUI và pixel art bằng code; không cần mua asset.
- `Assets/Scripts/Runtime/FlowModels.cs`: các lớp DTO cho JSON đã trích.
- `Assets/Scripts/Runtime/FlowLevelRepository.cs`: nạp dữ liệu offline trên Windows/Android.
- `Assets/Scripts/Editor/FlowEditorTools.cs`: Tools → FLow → Validate Level Database / Rebuild Main Scene.
- `Assets/StreamingAssets/Levels/`: 1.000 level Flow. Dữ liệu B/C của APK cũ được lưu ngoài Unity Assets.
- `Research/Extracted_Original_Level_Data.zip`: lưu **toàn bộ file JSON gốc**, có `rid`, `source` và các báo cáo trích xuất.
- `Research/APK_ANALYSIS_vi.md`: báo cáo phân tích APK.
- `Research/il2cpp_gameplay_classes.json`: tên lớp/field/method trích được từ native metadata, **không phải C# method body**.

## Cách chơi bản prototype

- Bàn pixel hiển thị đúng màu và tọa độ các ô từ JSON APK.
- Chạm một block ở **đầu mỗi cột QUEUE** để đưa vào khay 5 chỗ. Mỗi block mang màu và `unitCount`.
- Các block trong khay tự xử lý những ô **cùng màu đang lộ trên mép hình**. Khi hết unit, block rời khay. Chọn màu phù hợp để mở thêm vùng pixel.
- **PREV / NEXT / RESTART** để chuyển hoặc chơi lại level.
- **MORE SLOT, SWEET PICK, UFO** là booster nguyên mẫu tiện thử nghiệm.
- Hoàn thành khi các ô pixel thông thường (trừ ô Wall) được xóa hết. Tiến trình level nhớ bằng PlayerPrefs.

## Mechanic: cái nào là dữ liệu thật, cái nào là mô phỏng

Đọc trực tiếp được từ APK: các loại `FreezeQueueBlockDef`, `ColorSwapQueueBlockDef`, `HiddenQueueBlockDef`, `KeyTopBlockDef`, `LockQueueBlockDef`, `RocketQueueBlockDef`, `PipeQueueBlockDef`, `BigTopBlockDef`, `CaveTopBlockDef`, `CookieOverlayDefinition`, `ObstacleOverlayDefinition`, `FrozenTopBlockDef`, `IceMelterQueueBlockDef`, `TrayKeyQueueBlockDef`, `ToggleQueueBlockDef`, `RowBlockerQueueBlockDef`, `BugMagnetOverlayDefinition`, `ColorSlotObstacleOverlayDefinition`, `WallTopBlockDef`; màu sắc, tọa độ, unitCount, tham số đặc biệt và tray đều lấy từ dữ liệu thật.

**Phạm vi xác minh và giới hạn của các quy tắc hiện tại:**

| Thành phần | Quy tắc trong bản dựng thử | Giới hạn |
|---|---|---|
| Queue | Chọn block đầu cột theo `gridPosition.y` | Chưa xác minh blocker/link/unlock hàng đợi gốc |
| Tray | Tối đa 5 block đang xử lý | Tương ứng `capacity=5`, nhưng logic sử dụng khay là mô phỏng |
| Clear pixel | Tự loại ô cùng màu khi tiếp xúc mép hình | Chưa chứng minh cách di chuyển/target thực tế của bug |
| Freeze | Lấy block khác khỏi queue giảm 1 lớp cho ICE ở hàng y=0..2, trước khi dồn queue; hết băng mới chọn được | Nhánh thường đã đối chiếu native APK; xem Research/APK_ICE/ICE_ANALYSIS_vi.md |
| Key / Lock | Thu chìa trên bàn để mở block có khóa | Đơn giản hóa khóa |
| Pipe | Tháo thành dãy block theo `pipeBlocks[]` | Chưa tái tạo luồng Pipe gốc |
| Hidden | Che màu block tiếp theo / một số ô board | Chưa xác minh quy tắc hiện màu |
| IceMelter | Cho phép xóa ô FrozenTop | Hiệu ứng mô phỏng |
| Rocket | Có thể xóa ô bất kỳ trên mép | Hiệu ứng mô phỏng |
| ColorSwap, Toggle, RowBlocker, Big, Cave | Có hiển thị dữ liệu / xử lý cơ bản | Chưa khôi phục đầy đủ thuật toán |
| Cookie, Obstacle, BugMagnet, ColorSlot | Dữ liệu lưu trong DTO, chưa áp dụng gameplay gốc | Cần triển khai và thử bằng game gốc |
| Boosters | MORE SLOT, SWEET PICK, UFO tương tác được | Hành vi tự xây, không phải thuật toán APK |

**Không cam kết rằng tất cả 370 level đều giải được với logic prototype này.** Đặc biệt là level có mechanic phức tạp. Mục đích project: mở Unity, xem dữ liệu thực, có lõi gameplay cơ bản để tiếp tục viết GDD/code đúng theo video hoặc build mẫu.

## Nghiên cứu thêm

Dùng `FLow → Validate Level Database (1110 JSON)` để kiểm tra JSON nào đọc được bằng `JsonUtility`. Đối chiếu `Research/` để xác định type và trường của mechanic. Để sao chép gameplay sát hơn cần video thao tác thực tế theo từng mechanic hoặc phân tích native `libil2cpp.so` sâu hơn.

## Không thể có từ APK lần này

- Source C# nguyên bản khôi phục chính xác (build IL2CPP native ARM64).
- Scene gốc, prefab liên kết, toàn bộ asset runtime/remote, shader hoặc cấu hình Addressables tải từ server.
- Mã nguồn của những hệ thống backend hoặc code chỉ tồn tại phía server.

## Build Android

Trong Unity 6, cài Android Build Support qua Unity Hub, mở Build Profiles → Android → Switch Platform → Add Scene, sau đó Build. `FlowLevelRepository` đã có đường nạp StreamingAssets qua UnityWebRequest cho Android; thiết lập orientation Portrait trong Player Settings.
