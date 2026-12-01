# Logic gameplay cho 25 loại mechanic

## Quy tắc lõi

Board là lưới `(x, y)`. Mỗi ô màu có `colorId`, trạng thái `cleared`, loại block và có thể có health. Một điểm màu được mở khi ít nhất một trong bốn cạnh không có ô màu đang tồn tại. Sau mỗi lần xóa phải quét lại bốn cạnh của các ô lân cận.

Queue gồm nhiều cột. Chỉ block đầu mỗi cột được chọn. Mỗi block có `unitCount`; mỗi điểm bị xóa tiêu thụ một unit. Tray không được vượt capacity. Không tự bỏ qua block phía trước, trừ mechanic có quy tắc riêng.

### Replay level 1–5

Level 1–5 của A/B/C có một bộ block cố định cho mỗi màu: các block 10 điểm và tối đa một block chứa phần dư 1–9 điểm. Ví dụ 76 điểm tạo 7 block ×10 và 1 block ×6. Nếu tổng chia hết cho 10 thì không có block dư.

Mỗi lần mở lại hoặc RESTART chỉ xáo thứ tự/vị trí cột của các block có sẵn. Không đổi màu, số điểm hay số lượng block của bộ đó. Queue không trùng lượt liền trước trong cùng phiên chơi và có đường thắng không cần booster trong giới hạn tray. Block có thể chờ slime khác mở màu bị che. File level gốc không bị ghi đè khi replay; level 6 trở đi giữ cách sắp xếp đã thiết kế.

## Top blocks

### NormalTopBlockDef

Ô màu thường. Có thể xóa khi đúng màu đang chạy và có cạnh trống.

### HiddenTopBlockDef

Ô bị ẩn cho tới khi đủ điều kiện lộ. Khi chưa lộ, không được xóa và không được tính là cạnh trống. Khi các ô che quanh nó bị xóa, chuyển sang trạng thái visible.

### KeyTopBlockDef

Ô màu đặc biệt. Xóa như ô thường; sau khi xóa tăng `keysObtained` lên một.

### FrozenTopBlockDef

Ô băng. Không thể xóa khi chưa có Ice Melter. Khi Ice Melter được kích hoạt, xử lý như ô thường.

### BigTopBlockDef

Một block có nhiều tọa độ con trong `data.cells`. Phải tạo một cell runtime cho từng tọa độ, dùng chung màu và health. Chỉ khi toàn bộ cell/health của block về 0 mới coi block hoàn tất.

### BigHiddenTopBlockDef

Kết hợp BigTop và HiddenTop: các cell con bị khóa cho tới khi block lộ.

### CaveTopBlockDef

Một ô chứa nhiều màu/count. Khi cave lộ, đưa các entry màu/count vào board theo thứ tự khai báo; mỗi entry tạo số điểm tương ứng.

### WallTopBlockDef

Backing geometry, không phải điểm màu và không tiêu unit. Có thể coi là nền trống khi xét cạnh nhìn thấy.

## Queue blocks

### NormalQueueBlockDef

Block thường. Chọn vào tray nếu còn chỗ; mỗi unit xóa một điểm cùng màu đang lộ.

### FreezeQueueBlockDef

Đã đối chiếu mã native APK ngày 2026-11-16: block có sẵn `freezeThickness`; còn băng thì không chọn được. Khi một block khác được lấy khỏi queue, ICE ở ba hàng `y = 0, 1, 2` giảm một lớp, bất kể màu/cột. Sự kiện chạy trước khi dồn queue. Về 0 thì bỏ băng và cho chọn nếu là đầu cột; `unitCount` giữ nguyên. Click trực tiếp ICE còn băng không làm giảm lớp trong luồng thường.

Đã áp dụng nhánh ICE thường vào runtime: `FlowQueue.TakeFront` giảm băng trước khi dồn hàng; `FlowGame` chặn chọn ICE còn băng; vị trí hàng được cập nhật sau thao tác queue/UFO. UI hiển thị lớp băng khi chưa tan và số điểm màu khi đã tan. Chi tiết địa chỉ native, giới hạn và kiểm tra: [ICE_ANALYSIS_vi.md](APK_ICE/ICE_ANALYSIS_vi.md).

### ColorSwapQueueBlockDef

Khi kích hoạt, đổi màu theo `groupId` hoặc bảng mapping của level. Không đổi màu ô board; chỉ đổi màu runtime của block queue.

### HiddenQueueBlockDef

Nội dung/màu không hiển thị khi chưa lộ. Chỉ cho chọn khi điều kiện reveal của cột đạt; sau đó trở thành block thường.

### LockQueueBlockDef

Không chọn được nếu `keysObtained < keysRequired`. Khi đủ key, xử lý như block thường.

### RocketQueueBlockDef

Mỗi unit xóa một điểm màu bất kỳ đang lộ, ưu tiên điểm có nhiều cạnh trống nhất.

### PipeQueueBlockDef

Khi mở pipe, thay pipe bằng chuỗi `pipeBlocks` theo đúng thứ tự `linkOrder`. Các phần tử trở thành block queue độc lập; không tạo thêm unit ngoài dữ liệu.

### ToggleQueueBlockDef

Nếu `isDefaultOpen = 0`, click đầu mở gate; click kế tiếp mới chọn. Gate đóng/mở phải ảnh hưởng các block bị gate trong cùng group.

### TrayKeyQueueBlockDef

Khi đưa vào tray, giải phóng một blocked tray slot. Nếu UFO trả block trước khi tiêu thụ, phải khóa slot lại.

### IceMelterQueueBlockDef

Khi đưa vào tray, bật khả năng xóa FrozenTopBlock. Nếu UFO trả block trước khi kích hoạt hoàn tất, tắt hiệu ứng nếu không còn Ice Melter nào trong tray.

### RowBlockerQueueBlockDef

Khóa một hàng/cột queue hoặc nhóm block liên kết. Khi block blocker bị tiêu thụ hết, mở các block thuộc cùng row/group.

## Overlays

### CookieOverlayDefinition

Bao phủ các tọa độ. Cookie giảm một lớp sau mỗi số block/unit đạt `requiredBlocksToRelease`; khi hết lớp, các cell bên dưới trở nên tương tác được.

### ObstacleOverlayDefinition

Mỗi hit hợp lệ giảm `requiredHits`. Chỉ hit từ đúng điểm/rocket theo rule level mới tính; về 0 thì gỡ overlay.

### BugMagnetOverlayDefinition

Theo dõi tổng unit của đúng màu `colorId` đi qua vùng. Khi đạt `requiredUnitCount`, gỡ overlay.

### ColorSlotObstacleOverlayDefinition

Chỉ nhận unit có màu nằm trong `slotColorIds`. Mỗi slot được lấp/xóa độc lập; khi toàn bộ slot hoàn tất thì gỡ overlay.

## Tray

### NormalTrayCellDef

Slot có thể chứa một QueuePiece.

### BlockedTrayCellDef

Slot không thể chứa block cho tới khi TrayKeyQueueBlockDef giải phóng.

## Thứ tự xử lý mỗi frame

1. Xử lý input và mechanic gate của queue.
2. Chọn block đầu cột nếu tray còn chỗ.
3. Chạy các hiệu ứng mở khóa queue/overlay.
4. Các slime trong tray ăn đồng thời, mỗi con có animation và thời gian chờ riêng. Mỗi frame, với từng slime đã đến slot và sẵn sàng ăn:
   - tìm đúng điểm màu đang lộ;
   - xóa một điểm;
   - trừ một unit;
   - cập nhật overlay/key/health;
   - quét lại các ô lân cận.
   Ô được đánh dấu đã xóa ngay khi slime nhận mục tiêu, nên hai slime cùng màu không thể ăn trùng một ô. Slime đang bay, đang ăn hoặc bị chặn không làm các slime khác dừng lại. Sweet Pick dùng chung giới hạn 25 điểm cho tất cả slime được chọn khi kích hoạt.
5. Xóa QueuePiece hết unit khỏi tray.
6. Kiểm tra thắng khi không còn điểm màu/overlay bắt buộc; hiện popup sau khi tất cả animation ăn kết thúc.
7. Kiểm tra thua khi tray đầy hoặc không còn thao tác hợp lệ.

## Booster

- More Slot: tăng tray capacity theo số lần dùng, không làm thay đổi board.
- Sweet Pick: xóa tối đa 25 điểm từ các màu đang có trong tray, trừ unit tương ứng và quét lại sau từng điểm.
- UFO: trả block còn unit về queue, xáo trộn block đầu cột, ưu tiên màu vừa trả; hoàn tác TrayKey/IceMelter nếu block bị trả.

