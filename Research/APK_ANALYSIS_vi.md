# Phân tích gameplay APK Bug_Test_1.11.0_11100.apk

## Đọc được trực tiếp từ APK
- **Unity:** 6000.3.15f1, Android ARM64, **IL2CPP**, chứa `libil2cpp.so` và `global-metadata.dat`. Không có DLL C# gameplay thông thường.
- **Nguồn dữ liệu:** local Addressables bundle `local_assets_all_...bundle`, parsed Unity SerializedFile/MonoBehaviour và ManagedReference v2.
- **Bộ level:** `LevelDatabase_A`, `LevelDatabase_B`, `LevelDatabase_C`; **370 level mỗi bộ**, tên từ `Level_1` đến `Level_370`. Tổng **1.110 bản ghi**, không phải 1.110 level liên tiếp.
- **Tham số database:** `minRandomIndex = 40`, `maxRandomIndex = -1` trong cả 3 database. Ý nghĩa chọn database chưa thể xác minh chỉ từ dữ liệu.
- **Biến thể:** 323 số level có gameplay data A/B/C giống nhau; 47 số level có dữ liệu khác. Xem `database_variant_comparison.csv`.
- **Độ khó:** `difficulty = 0/1/2`; số bản ghi theo từng bộ gần như tương đồng (0: 285–286, 1: 62–63, 2: 22).
- **Tray:** tất cả bản ghi có `capacity = 5`, có thể có `BlockedTrayCellDef` từ level 152 (ở database A).
- **Top Grid:** mỗi ô có `position(x,y,z)`, `colorId`, `isWalkable`. Kích thước dữ liệu width/height trải từ 19–67 và 18–64; 185–3249 block.
- **Queue Grid:** từ 3–5 cột; mỗi block có `gridPosition(x,y)`, `colorID`, `unitCount`, `linkGroupId`, `linkOrder`. 14–146 block tùy level.
- **Kiểm chứng về màu:** ở level cơ bản (ví dụ A-Level 1, 6, 21), tổng `unitCount` của các queue block theo từng `colorID` bằng đúng số Top Grid block của màu tương ứng. Các level mechanic đặc biệt có thể khác (ví dụ A-Level 90 chứa Pipe block) và cần xét hiệu ứng riêng.

## Các loại object có mặt trong dữ liệu

### Top Grid
- `NormalTopBlockDef`: ô màu thường.
- `HiddenTopBlockDef`: ô bị ẩn (suy luận từ tên; cần xác minh cách mở).
- `KeyTopBlockDef`: ô chìa khóa.
- `CaveTopBlockDef`: có `colorEntries[]` gồm `{colorId,count}`.
- `FrozenTopBlockDef`: ô đóng băng.
- `BigTopBlockDef`, `BigHiddenTopBlockDef`: có `size`, `cells[]`, `health`.
- `WallTopBlockDef`: ô tường.

### Queue
- `NormalQueueBlockDef`: block cơ bản.
- `FreezeQueueBlockDef`: thêm `freezeThickness`.
- `ColorSwapQueueBlockDef`: thêm `groupId`.
- `LockQueueBlockDef`: thêm `keysRequired`.
- `HiddenQueueBlockDef`, `RocketQueueBlockDef`, `IceMelterQueueBlockDef`, `TrayKeyQueueBlockDef`.
- `RowBlockerQueueBlockDef`, `ToggleQueueBlockDef` (thêm `isDefaultOpen`).
- `PipeQueueBlockDef`: thêm `pipeBlocks[]` chứa `{type,colorID,unitCount,groupId}`.

### Overlay
- `CookieOverlayDefinition`: `coveredPositions[]`, `requiredBlocksToRelease`.
- `ObstacleOverlayDefinition`: `coveredPositions[]`, `requiredHits`.
- `ColorSlotObstacleOverlayDefinition`: `coveredPositions[]`, `slotColorIds[]`.
- `BugMagnetOverlayDefinition`: `coveredPositions[]`, `requiredUnitCount`, `colorId`.

### Tray
- `NormalTrayCellDef`: `slotIndex`.
- `BlockedTrayCellDef`: `slotIndex`.

## Mốc xuất hiện đầu tiên (bộ A)

| Level | Loại |
|---:|---|
| 1 | NormalTop, NormalQueue, NormalTray |
| 6 | FreezeQueue |
| 9 | ColorSwapQueue |
| 16 | HiddenQueue |
| 21 | HiddenTop |
| 33 | KeyTop, LockQueue |
| 45 | CookieOverlay |
| 56 | RocketQueue, ObstacleOverlay |
| 73 | BigTop |
| 82 | BigHiddenTop |
| 86 | PipeQueue |
| 103 | CaveTop |
| 127 | ToggleQueue |
| 152 | TrayKeyQueue, BlockedTray |
| 192 | FrozenTop, IceMelterQueue |
| 233 | RowBlockerQueue |
| 302 | BugMagnetOverlay |
| 306 | ColorSlotObstacleOverlay |
| 340 | WallTop |

Các mốc chỉ nói object được **sử dụng trong dữ liệu**, không chứng minh chúng được giới thiệu lần đầu khi người chơi tiến trình tới đó.

## Các hệ thống code xác nhận qua IL2CPP metadata
Có tên lớp `GameplayManager`, `GameplayFlowCoordinator`, `LevelManager`, `QueueGridManager`, `TrayManager`, `RocketMechanic`, `KeyLockMechanic`, `TrayKeyMechanic`; còn tìm thấy file-path gốc chứa `CaveMechanic`, `CookieMechanic`, `DifficultyTuningService`, `LevelDataService`, `BoosterManager`, `UFOBoosterCommand`, `MoreSlotBoosterCommand`, `SweetPickBoosterCommand`.

**Lưu ý:** Phần lớn tên hàm bị obfuscate (`bxe`, `bsm`, `dub`...), thân hàm đã biên dịch native ARM64. `il2cpp_gameplay_classes.json` chỉ chứa **metadata tên class, field, method**, không phải mã nguồn C# gốc hoặc thuật toán khôi phục chính xác. Không khẳng định được từ APK một cách tự động điều kiện thắng/thua, thứ tự chọn block, tính khả dụng thao tác hoặc cách xử lý của từng booster.

## Cấu trúc file bàn giao
- `levels/A_level_001.json` … `A_level_370.json`: 370 bản A.
- `levels/B_level_001.json` … `B_level_370.json`: 370 bản B.
- `levels/C_level_001.json` … `C_level_370.json`: 370 bản C.
- `level_summary.csv`: chỉ số cho từng bản ghi.
- `mechanic_counts.csv`: tổng block của mỗi loại và số bản ghi chứa loại đó.
- `mechanic_first_appearance.csv`: mốc xuất hiện đầu tiên theo bộ A.
- `database_variant_comparison.csv`: 47 level có sự khác nhau A/B/C.
- `sample_mechanics.json`: thông tin thống kê từ các level mẫu.
- `il2cpp_gameplay_classes.json`: trích metadata lớp/method/field có liên quan gameplay.
- `unity_reference_types.json`: cây field serialization cho các class managed-reference.
- `GameplayLevelPreview.cs`: script dựng **preview ô màu** từ JSON trong Unity bằng Newtonsoft.Json (không phải source game gốc).
- `gameplay_level_previews.png`: ảnh tổng hợp 6 bàn chơi được vẽ từ dữ liệu top grid (không phải screenshot trong game).

## Ví dụ cấu trúc JSON
```json
{
  "database": "A", "level": 1, "difficulty": 0,
  "topGrid": { "width": 20, "height": 32, "palette": [], "blocks": [], "overlays": [] },
  "queueGrid": { "columns": 3, "rows": 5, "initialBlocks": [] },
  "tray": { "capacity": 5, "cells": [] }
}
```

Trong mỗi block: `{"rid":123,"class":"NormalTopBlockDef","data":{"position":{"x":0,"y":0,"z":0},"colorId":0,"isWalkable":1}}`. Các phần tử `rid` là ID serialize nội bộ, không phải gameplay ID.

## Giới hạn của bản trích xuất
1. Game có cấu hình **Addressables remote catalog** bản `1.11.0`; đây là **dữ liệu được đóng sẵn trong APK**, có thể bị thay đổi/ghi đè bởi dữ liệu tải từ server khi chơi thật.
2. Không thực thi APK qua Android emulator; không ghi lại tương tác gameplay thực tế, chưa xác minh điều kiện win/lose hoặc thử giải level.
3. Không sao chép được source C# gốc nguyên vẹn từ Unity IL2CPP chỉ bằng metadata.
4. Trích xuất đã kiểm tra đọc 1.110/1.110 bản ghi thành công; tính đúng đắn khi game chạy thực tế phụ thuộc các hàm runtime.
