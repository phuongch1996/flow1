# Level 1–5: queue không cần booster

**Quy tắc cố định:** mỗi màu có các block 10 điểm và tối đa một block chứa phần dư. Replay chỉ xáo thứ tự/vị trí của bộ block này, không đổi số điểm hay số lượng block. Ví dụ 76 điểm = 7 ×10 + 1 ×6 ở level 1–5.

Dùng chính FlowBoard.TryClearColor và FlowQueue để tạo và kiểm chứng. Không sửa hình, palette hay tray. Tổng điểm từng màu khớp board.

Đường chọn cột thay đổi theo từng lượt replay. Một slime có thể chờ slime khác mở đường; không bắt buộc ăn hết block đó trước lần chọn tiếp theo. Đã kiểm tra 600 biến thể theo đường giải xây dựng được và cách chọn nhiều slime cùng lúc trong 5 slot: tất cả đều thắng không cần booster, giữ nguyên bộ block.

| Level | Điểm màu | Slime | Điểm tối đa/slime | Slot cao nhất khi giải đồng thời |
|---|---:|---:|---:|---:|
| A-001 | 171 | 19 | 10 | 5 |
| A-002 | 426 | 47 | 10 | 5 |
| A-003 | 285 | 31 | 10 | 5 |
| A-004 | 330 | 35 | 10 | 5 |
| A-005 | 592 | 61 | 10 | 5 |
| B-001 | 364 | 37 | 10 | 5 |
| B-002 | 185 | 19 | 10 | 5 |
| B-003 | 557 | 57 | 10 | 5 |
| B-004 | 330 | 35 | 10 | 5 |
| B-005 | 592 | 61 | 10 | 5 |
| C-001 | 364 | 37 | 10 | 5 |
| C-002 | 185 | 19 | 10 | 5 |
| C-003 | 557 | 57 | 10 | 5 |
| C-004 | 330 | 35 | 10 | 5 |
| C-005 | 592 | 61 | 10 | 5 |
