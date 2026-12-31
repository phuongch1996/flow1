# Event trong flow1

Mở Assets/Scenes/Game.unity, chạy Play. Sau khi vượt level 10 và nhận quà ngày đầu, nút Events nằm bên phải Home, dưới Slimes. Trong Editor có thể dùng ô nhập level trên Home, chọn 61 rồi trở về Home để hiện các mục đã mở. Dùng dữ liệu chơi thử vì rời màn được tính là bỏ lượt. Test offers ảnh hưởng trực tiếp số dư lưu trên máy, không có giao dịch tiền thật.

## Dữ liệu và phạm vi mô phỏng

- `Assets/Resources/Flow/Events/Schedule.json`, `CardPacks.json`, `CardDrop.json`, `AlbumRewards068.json` và `RushDifficulty.bytes` chứa trọn bộ cấu hình đóng gói trích trực tiếp từ `FoodHunt_068`. Toàn bộ mesh Spine `.skel` của sự kiện đã được lấy mẫu 60 Hz sang `.bytes` và chạy động qua `FlowSpinMesh` cùng PNG/atlas và âm thanh WAV gốc.
- `simulation.showPreviewEvents` đang bật trong `TestMode` để chạy thử Tree Climb, Food Streak và Album ngoài lịch đóng gói; khi gắn `IFlowRemoteConfigService` (hỗ trợ cả khóa gốc `treeTopClimbEvent`, `foodStreakEvent`, `cardCollectionLiveOps`, `speedUpPack`, `EnableSurvey`, `unlockBoosterReward`, `monthlyLeaderboardEnabled` lẫn `flow_events_v1`) và `IFlowEventClockStatus`, hệ thống ưu tiên cấu hình từ xa và giờ máy chủ.
- Toàn bộ bảng thưởng bộ/album (13.000 xu + Avatar 26 + Khung 11/12 Spine động), gacha 4 gói thẻ + thẻ đơn thắng màn, và Lucky Spin (SplitMix64 + FNV-1a, 4 bảng / 48 ô, trừ vé trước khi quay + journal v2 SHA-256) đã đối chiếu khớp từng bit ARM64.
- Monthly Leaderboard tách biệt hoàn toàn bảng hiển thị Preview với giao dịch chốt hạng World (`IMonthlySettlementBackend` / `IMonthlyRewardBackend`), hỗ trợ hàng đợi 16 trường `PendingLevelPass`, `MonthlyLeaderboardCountryConfig` (23 quốc gia + 24 alias) và `MonthlyLeaderboardCloudSave`. Các gói thương mại (39 SKU, 5 giá gạch ngang, 6 Coin Packs, 3 Bundles, 5 Fail Offers, `PendingIAPHandler`) vận hành an toàn trong `TestMode` / `QaSandbox`, sẵn sàng cắm `IFlowBillingService` thật.

## Kiểm thử

FlowEventChecks.cs chỉ được biên dịch khi có UNITY_EDITOR và FLOW_EVENT_CHECKS. Trong môi trường kiểm thử riêng, thêm define FLOW_EVENT_CHECKS qua csc.rsp, chạy Unity batchmode với -executeMethod FLow.FlowGame.CheckEvents và không thêm -quit vì chương trình tự thoát khi kiểm thử xong. Không bật define này khi chơi thường vì nó thay PlayerPrefs bằng bộ nhớ tạm. Đã gỡ csc.rsp tạm và biên dịch lại bình thường.

Unity 6000.3.30f1, Game.unity. Đã qua kiểm tra mốc mở, thắng và thua, thưởng một lần, đủ 48 ô quay, hoàn tất bộ và album, nhận lại tiến trình trong bộ nhớ thử, đổi mùa cây, ưu đãi thử và xử lý FinishWin hai lần sau khi tải level 51. Bài thử chủ động gọi FinishWin, không tự giải màn. Chưa kiểm tra trên Android hoặc đối chiếu video hai bản. Ảnh ghép Event-preview.png ở thư mục cha được chụp trong môi trường thử với dữ liệu tạo sẵn.
## Lucky Spin 0.68 trong Unity

FlowLuckySpin.cs đọc enabled, quantity, weight và repeat. Lượt cũ dùng spinMask được chuyển sang tồn kho khi quay tiếp. Với 4 bảng đóng gói, mỗi bảng có 12 lượt, bảng cuối lặp. LiveProgress giữ 20 bản ghi gần nhất. Gọi SpinEvent với cùng mã trả lại chỉ số ô cũ, không phát thưởng lần nữa. Chỉ số thuộc bảng ban đầu nên khi hiển thị lại cần đọc rewardPoolId của bản ghi.

Journal `FLow.Events.v1.spin.pending` (v2, ghi kép kèm SHA-256) trừ vé trước khi chọn ô theo `RID 12514`, lưu bảng đã commit trước khi cấp thưởng theo `RID 12642`; nếu cấp thưởng thất bại thì rollback bảng/lịch sử/vật phẩm và giữ nguyên khoản vé đã trừ theo nhánh ARM64 đã đọc. Khi có xung đột số dư, giữ journal để tránh ghi đè. PlayerPrefs không có cam kết giao dịch nguyên tử khi mất nguồn.

FlowWheelIcon dùng dữ liệu 5 vùng ảnh của Spin_Christmas.skel và Spin_Christmas.atlas lấy mẫu 60 Hz, gồm Active, Idle và Idle + Active. Script tạo dữ liệu ở Audit068/spinframes.mjs. Âm thanh bắt đầu, chuyển ô và kết thúc lấy từ sfx_Collection_Halloween_Spin của bản gốc. Chưa có video đối chứng để xác nhận thời điểm phát, vị trí và chuyển động toàn màn hình.

Kiểm thử Unity dùng FlowEventChecks.cs. Log ở Audit068/SpinTests.log, ảnh ở Audit068/SpinCheck.png. Chưa có trace Android để xác nhận cùng mã giao dịch cho cùng kết quả.

### Hiệu ứng chọn ô và đổi bảng

FlowSpinBoard.cs dùng đường đi theo orderedRemainingEntryIdsBeforeSpin. Với n ô còn lại và vị trí trúng k tính từ 0 trong danh sách này, số bước nhanh bằng max(1, minimumPasses) × n. Số bước giảm tốc bằng n + k + 1. Nếu n bằng 1 thì bỏ qua cả hai đoạn. Giữ kết quả 0,8 giây. TryGetSpinResult trả bản sao độc lập của giao dịch, có cả presentationMode.

Đối chiếu RID 12564, 12582, 12537, 12623, 12624, 12642 trong Audit068/LuckyARM.txt. Audit068/spin_motion.py trích các đường cong và thời gian vào SpinMotion.json. Bố cục vuông dựa trên bốn góc ở chỉ số 0, 3, 6, 9. Tọa độ, chiều chạy và cách kết hợp hiệu ứng vẫn cần đối chiếu giao diện Android. Xem SpinBoardTests.log, SpinLanding.png và SpinCheck.png trong Audit068.

### Dữ liệu scene Lucky Spin

Audit068/scene_spin.py đọc danh sách luckySpinSlots của component 15948 trong level1 và đối chiếu 12 tâm ô với FlowSpinBoard.cs. Chạy từ Food-hunt. Script cũng chép sprite giao diện từ thư mục gốc. SpinLayout.json ghi kích thước bảng 915 × 921, kích thước ô 225 × 225 và 4 bộ sprite theo CardCollectionLuckySpinConfig. Góc trên trái là ô đầu tiên. Các ô kế tiếp đi theo chiều kim đồng hồ. Ô đã nhận dùng mặt nạ đen alpha 200/255.

FlowSpinMesh dựng lưới động từ vertex, UV và tam giác đã lấy mẫu ở 60 Hz. Từ Audit068 chạy node spin_mesh.mjs và node spin_pop.mjs để xuất lại clip idle3 của Collection_Christmas_Mascot và pop của fx_select. Clip được chọn theo giá trị lưu trong scene. Menu dùng FlowWheelIcon riêng. Header và thanh kết quả được bố trí cho khung Events hiện tại. Chưa xác minh thay đổi animation do code lúc chạy hoặc độ khớp toàn màn hình trên Android.

Kiểm tra trong SpinSceneTests.log và SpinSceneNormal.log. Ảnh màn hình SpinCheck.png và SpinLanding.png ở Audit068.

### Popup Christmas Spin

SpinPopup.json trong Audit068 ghi các RectTransform và sprite lấy từ level1, sharedassets1.assets và sharedassets0.assets. Khung tham chiếu rộng 1064 và cao 1800 được chọn để vừa cả tiêu đề và nút. Tiến độ ba bảng đầu dùng số ô đã nhận trên 12. Bảng lặp dùng ribbon_bonus_More_Rewards. Khi thiếu vé dùng bt_gray_4. Khi đủ vé dùng bt_green_01 do chưa xác nhận được sprite do runtime gán. Nhãn kết quả giữa bảng và điều hướng đóng về Events là tích hợp riêng cho flow1.

SpinPopupTests.log kiểm tra nhấn nút hai lần liên tiếp, tăng revision một lần, đóng popup và trở lại Events. SpinPopupNormal.log ghi lần biên dịch sau khi gỡ define kiểm thử. Chưa có đối chiếu Android trực tiếp.

### Nhận thưởng sau khi quay

FlowSpinRewardUI.cs giữ bảng cũ đến khi người chơi đóng phần thưởng. CardCollectionSpinerReward trong level1 dùng Collection_Christmas_card và Card_collect. Bản Unity hiện phát open_new (80 mẫu) hoặc open_duplicate (44 mẫu) từ Collection_Christmas_card qua FlowSpinMesh. Chạy node spin_card.mjs trong Audit068 để tạo lại dữ liệu. Cửa sổ nhận thẻ dùng thời gian phóng 0,25 giây và trễ mở 0,15 giây theo asset 2780. Khi chạm tiếp, Unity phát drop_in của Collection_Christmas_card. Thẻ mới phát thêm open_new_fx từ Card_collect. Đường bay vé dùng CardTokenConfig. Chưa đối chiếu RewardPopup chung trên Android.

Kiểm thử SpinRewardTests.log gồm chặn chạm sớm, chạm lặp không cấp quà lần hai, thẻ trùng và chuyển bảng sau khi đóng. Ảnh SpinCard.png, Duplicate.png và SpinPrize.png trong Audit068. Số vé trùng dùng duplicateTicketsByStars. Ảnh gói vàng chọn theo key, chưa xác nhận phép ánh xạ lúc chạy trên Android.

### Chuyển động thẻ

Từ Audit068 chạy node spin_card.mjs rồi node spin_card.mjs --fx để tạo đủ bốn clip. Trong scene level1 component 14151 có skin normal, component 16295 dùng mặc định. Từng mẫu lưu hai hệ số co giãn theo xương card trước dữ liệu mesh. Vùng flash được cắt bằng SkeletonClipping. Sự kiện appear ở 0,2 giây sau khi lật và disappear ở cuối drop_in (28/60 giây). CardRewardConfig đặt delayConvertToken là 0,3 giây. Kiểm tra RID 12178, 12197, 12203 trong LuckyARM.txt. SpinFxTests.log ghi kiểm thử giữa lúc lật, khi thẻ hiện và lúc thu vé. SpinFxNormal.log ghi kết quả sau khi gỡ cấu hình kiểm thử.



### Vé từ thẻ trùng

CardCatalog trong sharedassets1.assets quy định 10, 30, 80 và 200 vé theo thứ tự 1–4 sao. RID 12361 đọc CardRarityData ở offset 0x14 và cộng vào cardToken khi thẻ đã sở hữu. RID 12358, 12359 và 12212 cùng tra bảng theo độ hiếm. Dữ liệu cũ giữ nguyên số dư. Các giao dịch mới từ vòng quay và gói thẻ dùng Schedule.json, trường duplicateTicketsByStars.

Chạy python Audit068/spin_token.py tại Food-hunt để đối chiếu 54 thẻ và trích SpinToken.json. RID 12208 và 12218–12220 xác định đường Bézier bậc hai, trễ di chuyển 0,5 giây và thời lượng 0,5 + khoảng cách / 3800. Đích là TokenIcon. Unity quy đổi tọa độ theo chiều rộng popup 1064, giữ cửa sổ đến khi hiệu ứng thu vé kết thúc. Đây là lựa chọn tích hợp cần đối chiếu thời gian thực trên Android. SpinTokenTests.log ghi kiểm thử các mức thưởng, vị trí giữa đường và trạng thái nhận vé.


### Quy tắc gói thẻ

FlowAlbumPacks.cs dùng CardPacks.json. Từ thư mục Food-hunt chạy python Audit068/gacha068.py để tạo lại hai cấu hình từ các tệp UnityFS. Bốn định nghĩa BasicPack, RarePack, EpicPack và SpecialPack có 2, 3, 4 và 5 vị trí. Thẻ đầu lần lượt có 1, 2, 3 và 4 sao. Các vị trí còn lại dùng tổng trọng số thực, gồm tổng 9999 ở hai vị trí cuối của SpecialPack.

Theo RID 11807, 11808, 11815–11817, mỗi lượt chọn độ hiếm, bộ rồi thẻ. Tiến độ của bộ là tỷ lệ đã sở hữu trong số thẻ hợp lệ cho luật đó. Hệ số hoàn thành bằng 1 + FinishValue × progress^Curve nếu bật. Thẻ chưa có được nhân NewValue nếu bật. Bốn loại gói không bật bảo đảm sau số lần trượt. NormalGachaRule riêng cho thẻ đơn không nằm trong các định nghĩa này.

RID 12353, 12359 cho thấy kết quả được chốt lúc cấp gói. LiveProgress.pendingPacks lưu danh sách thẻ và số vé trùng của từng gói. Khi mở chỉ lấy kết quả đầu hàng đợi. Gói cũ không có loại và nguồn cấp thử nghiệm của flow1 dùng RarePack do có ba thẻ như giao diện cũ. Đây là giả định tích hợp, chưa xác minh nguồn cấp từng loại trong APK. Thắng màn xét thẻ đơn, không cấp gói định kỳ. PackTests.log kiểm tra 2048 gói, bao gồm album trống và đầy, cùng hai lần tải lại giữa các lần mở.


### Thẻ khi thắng màn

Audit068/card_drop.py đọc level2 và CardDropRateConfig, tạo CardDrop.json từ bảng NormalGachaRule. Cả ba tham chiếu normal, hard, extreme đều trỏ tới sharedassets2.assets PathID 2115. RID 12409 chuẩn bị kết quả khi bắt đầu. RID 11034 và 12367 nhận thẻ khi thắng. Các chỉ số 0, 1, 2 và từ 3 trở đi có tỷ lệ 100%, 60%, 25% và 10%. Nếu trượt tại chỉ số 1 thì dừng xét đến khi đổi màn. Tối đa ba lần rơi trong một màn, kể cả lượt sau đó bị thua. Flow1 đếm lần đầu chơi là chỉ số 0. Cần đối chiếu thứ tự gọi GameEventLogs.LevelStart trên Android.

FlowCardDrop.cs áp dụng trọng số sao 600/300/100/0 và điều chỉnh theo sáu bộ. Ưu tiên bộ còn thẻ chưa sở hữu khi vượt ngưỡng số lượt chưa có thẻ mới. Thẻ bốn sao không thuộc tập thẻ đơn. Thẻ trùng nhận vé theo độ hiếm. Không cấp vé cố định hoặc gói sau ba lần thắng. Gói đã có vẫn mở được. Bộ đếm gắn với màn và mã số mùa. Giao diện chiến thắng dùng vị trí thích ứng với panel hiện có.

DropTests.log gồm kiểm thử các ngưỡng, giới hạn, chặn nhận lại, 500 lượt thẻ đơn, 2048 gói và màn thắng 51. Ảnh VictoryCard.png dùng album đầy để kiểm tra vé trùng. DropNormal.log ghi kết quả biên dịch thông thường.

## Đối chiếu ARM64 bản 0.68

- TreeClimbExecution.ApplyWin và ApplyFail (RID 14343–14344) tăng một điểm và trả về ngưỡng vừa đạt khi thua. Trước rương đầu, điểm trở về 0. Lượt vắt qua mùa bị bỏ qua để tránh tính vào mùa mới.
- Food Rush dùng 3 bảng trong Audit068/rush.csv. Xem chi tiết bên dưới.
- Lịch sử tháng cũ chỉ có số tổng thưởng và tháng gần nhất. Các tháng mới lưu điểm, hạng, thưởng, tình trạng nhận. Nhận một lần cho tổng các tháng đang chờ.

## Food Rush 0.68

- Mở từ cấp 61. Khi sẵn sàng, lưu hạn 24 giờ và một mã bảng từ 1 đến 3. Join không đổi hạn. Xem FoodRushData..ctor (3780), GetRandomRemainingRateTable (3787), JoinFoodRush (3653) và GetFoodRushRemainingTime (3645).
- Khi mở lời mời, lưu thời điểm nhắc tiếp sau 8 giờ (3647, 3663). Xét lại khi về Home ở độ khó 0, sau luồng quà ngày. Hiện hướng dẫn lần đầu, lưu khi bấm Got it. Ưu tiên kết quả Food Rush trước liên kết và lời mời sau khi xử lý quà ngày. Chưa xác nhận thứ tự toàn bộ hàng đợi liên sự kiện.
- Thua về 0 (3784), đợi 900 giây (3646), tạo lại bảng và giữ hạn cũ (3648). Hết thời gian chuyển sang Expired (3648), khởi tạo lại khi gọi InitEvents lúc tải game (3642). Chưa xác nhận mọi điểm khởi tạo trên thiết bị.
- Đủ 6 trận (3783), popup kết quả cộng một lần số xu làm tròn từ 10000 chia số người còn lại (3682). Giữ kết quả đến hết hạn. Nếu còn thưởng chưa xem thì ưu tiên xử lý trước khi tạo cửa sổ mới. Bản lưu cũ đã vào đua hoặc có thưởng được tiếp tục, nếu thiếu bảng sẽ chọn một lần khi tải.
- FlowEventChecks kiểm tra 60/61, giờ nhắc, hạn sau Join, thử lại, hết hạn giữa màn, lưu sau thắng 3, tải lại trước và sau phát thưởng. Đối chiếu cả ba dãy và số xu độc lập với Schedule.json. Nhật ký ở Audit068/RushTests.log và RushNormal.log.

### Đảo Food Rush

- Audit068/race.mjs dùng Spine Core đọc export_leaf (01–05), export_island, export_mascot, export_decor và icon_food_rush trong TextAsset. Lấy texture từ Texture2D. Xuất 19 clip dạng lưới tại 60 mẫu/giây, có cắt vùng hiển thị. FlowSpinMesh phát lại dữ liệu đã tính trước.
- Level1 có island.controller 9963, các lá ở 9663, 9159, 7910, 9266, 9677 và đảo đích 9713. Bố cục thu gọn cho popup Events. Bảng số hình đại diện 16/13/11/9/7/5/3 lấy từ InitializeArray RID 3780, địa chỉ 0x44cdb48. Đây là số hình hiển thị, riêng với bảng tính thưởng.
- Dùng 16 ảnh bg_avatar và island_level_00 gốc. Vị trí, lựa chọn avatar và quỹ đạo nhảy/rơi do Unity nội suy. Không đồng bộ avatar mạng. Lời hướng dẫn viết lại bằng tiếng Anh. Âm thanh dùng FoodRush_Jump_1, Jump_2, Move, Lose.

## Tree Climb 0.68

Mở Game.unity, chọn cấp 48 rồi trở về Home. Trong Events, chọn Tree Climb, kéo dọc để xem rương và chạm vào rương để xem thưởng. Cờ showPreviewEvents vẫn bật phục vụ kiểm thử offline.

- RID 14343–14351 và 10732. Chỉ tính lượt bắt đầu đủ điều kiện. Thắng hợp lệ tăng 1 đến tối đa 75. Thua hoặc bỏ lượt trở về mốc gần nhất. Có cảnh báo số điểm mất. Chờ quyết định hồi sinh trước khi kết toán thua. Lượt còn dang dở khi tải dữ liệu được xử lý như bỏ màn.
- RID 14346 gọi 12896. Chu kỳ tính từ startTime UTC, 72 giờ. Nếu lần đầu chỉ còn tối đa 2/3 chu kỳ, hạn được kéo dài thêm một chu kỳ. Mùa mới xóa điểm, mặt nạ thưởng và hiệu ứng cũ. Phiên bản offline dùng đồng hồ máy, chưa đồng bộ remote revision và thời gian server.
- TreeClimbConfig ở sharedassets1.assets, path ID 2705. Rương theo nhóm 4/3/2/1. Mốc thứ tám trong scene có tên Marker_45, config thực ở offset 7559728 là 43. RID 14427–14429 nội suy theo vị trí marker. Content cao 6175, marker đầu 512, bước 472, thanh ở 215. Xem FlowTreeClimb.cs.
- Cấp quà khi vượt mốc, tách trạng thái đã cấp và chờ diễn hoạt. Mở lại popup chỉ phát phần còn chờ. Hướng dẫn và cảnh báo viết lại. Dùng sprite gốc, 4 clip từ LiveOp_Treetop_Climb và icon_TreeTop_Climb lấy mẫu bằng Audit068/tree.mjs. Bố cục trong khung Events, chuyển động cuộn, mở nắp và bay icon được dựng lại. Thứ tự với các popup khác chưa được đối chiếu trên Android.
- Kiểm thử ở FlowEventChecks.cs. Xem Audit068/TreeTests.log, TreeNormal.log và ảnh Climb*.png. Kiểm tra offline không xác nhận tương đương tuyệt đối với ứng dụng gốc.


### Đối chiếu Card Collection 0.68

- Chạy python Audit068/gacha068.py --check ở thư mục Food-hunt để so sánh hai JSON với level2, sharedassets0/1/2 và danh mục Event-cards.csv. Mã quy tắc Basic 4,5. Rare 6,7,7. Epic 8,9,10,11. Special 12,13,14,15,15. Normal 1. Mỗi luật giữ đủ sáu bộ, cả cờ bật và hệ số gốc khi cờ tắt.
- RID 11807, 11826 và generic-assembly.txt tại 0x235d74c dùng mẫu số thực nhân tổng, so sánh nhỏ hơn tổng tích lũy. RID 12364 và 12368 tạo hai System.Random riêng. Với bảo đảm, chỉ chọn sao và thẻ chưa có trong bộ được ưu tiên. RID 11810 so sánh priority × missed / limit, rồi priority, missed và mã bộ tăng dần. Mốc của sáu bộ Normal lần lượt 1, 2, 35, 40, 30, 45. Các bộ hoàn tất theo thẻ hợp lệ không tham gia. Bộ đếm thuộc Normal, gói không tăng bộ đếm này.
- RID 6062 và 12409 chỉ dùng UnityEngine.Random.Range khi xác suất nằm giữa 0 và 100. RID 12713–12714 đánh dấu theo mùa, màn, chỉ mục lượt. RID 6463, 6638, 11209 và 11317 liên kết bộ đếm với thao tác bắt đầu chơi. Trong Unity, chọn quân hoặc dùng booster xác nhận lượt. Khi quay lại trước thao tác đó, dùng kết quả đã chuẩn bị. Chưa so sánh từng sự kiện chạm và trạng thái khởi động lại trên Android.
- Kiểm thử GachaTests.log dùng mẫu giữa từng đơn vị trọng số trong 14 vị trí (103998 mẫu), kiểm tra 500 cặp chỉ mục và số nguyên xét rơi, 500 lượt rút đơn, 2048 gói, nhiều bộ cùng đủ điều kiện và khôi phục. Kiểm thử phân phối không chứng minh hai thiết bị dùng cùng seed hoặc cho chuỗi thẻ giống nhau.

### Kiểm tra trực tiếp trọng số và lượt rơi

- RID 11815 tại 0x1fb2884. Từ tiến độ 1 trở lên, nhánh 0x1fb2978 trả về trọng số cơ sở. Không nhân FinishBoost hay MissBoost khi bộ đã đủ thẻ hợp lệ cho quy tắc. RID 11816 tại 0x1fb29c0 tính trọng số thẻ. RID 11754 so sánh mã thẻ theo thứ tự chuỗi Ordinal. Trong mỗi nhóm 9 thẻ của bản 0.68 thứ tự này trùng thứ tự danh mục.
- Từ Food-hunt chạy python Audit068/gacha068.py --check, python Audit068/gacha_arm.py và python Audit068/gacha_vectors.py. Chạy trước khi mở bộ kiểm thử FLOW_EVENT_CHECKS. Hai script sau tạo dữ liệu tạm trong flow1/Library. Nếu thiếu dữ liệu, xem các dòng SKIPPED trong nhật ký. Thư viện unicorn 2.1.4 cho Python nằm ở .analysis-libs.
- gacha_arm.py chạy mã ARM64 của hai hàm tính trọng số trong libil2cpp.so với 78 cấu hình thật. Môi trường lớp IL2CPP được khởi tạo giả lập, phép Math.Pow được cung cấp bởi Python. So sánh trọng số bộ với sai số tương đối tối đa 1e-13. Trọng số thẻ so sánh trực tiếp.
- Thử thêm RID 12409, 6062, 12713, 12714 trên ARM64 với 4000 tổ hợp chỉ số lượt, bộ đếm, cờ cấm và giá trị 0–99. Đầu vào tài khoản, bộ nhớ, đồng hồ phiên, hàm truy cập danh sách và nguồn số ngẫu nhiên là giả lập. Trên mỗi tổ hợp, gọi lại cùng khóa để kiểm tra không quay lại lần hai. Unity kiểm tra cả số lần tiêu thụ Random.Range và trạng thái trả về.
- gacha_vectors.py dùng các CSV độc lập với JSON của Unity, sinh 10240 kịch bản với 30720 lượt, trong đó có 845 trường hợp nhiều bảo đảm cùng đến hạn. Đây là kiểm tra theo mô hình đối chiếu, chưa chạy toàn bộ ứng dụng Android. Xem Audit068/CardReplayTests.log.

### Đối chiếu bộ chọn và seed cố định

Chạy lại Audit068/gacha_arm.py trước khi chạy FlowEventChecks để có bốn bảng bổ sung trong Library. Kết quả kiểm tra nằm trong Audit068/SelectionTests.log.

- GuaranteeArm.tsv dùng RID 11810 cùng phép Decimal và Int32 từ bản gốc. 1.684 cặp có thứ tự, bao gồm tỷ lệ bằng nhau và số lượt trượt gần Int32.MaxValue. Các ngưỡng của sáu bộ đều khác nhau, nên khi bằng tỷ lệ và ưu tiên, số lượt trượt phân biệt được hai bộ.
- SelectorArm.tsv chạy RID 11826 tại 0x235d74c. Cấp trực tiếp danh sách ứng viên, giá trị NextDouble và các thao tác truy cập danh sách. 359 trường hợp có cả ranh giới tích lũy và hai giá trị double kề bên.
- RandomArm.tsv dùng hàm tạo System.Random với seed tại 0x35cd374 và Sample tại 0x35cd534. So sánh từng bit của 512 giá trị cho mỗi seed 0, 1, -1, 6804, 161803398, Int32.MaxValue, Int32.MinValue.
- SeededArm.tsv dùng chung seed đầu vào cho Unity và các hàm ARM64 trên. Python điều phối thứ tự xử lý, danh mục, kiểm tra điều kiện và lưu kết quả. 128 kịch bản mỗi loại Basic, Rare, Epic, Special và Normal, tổng 1.920 lượt. Đối chiếu thứ tự thẻ, vé từng thẻ, tổng vé, tập thẻ sở hữu và sáu bộ đếm. Không đặt seed cố định trong bản chơi thường. Chưa kiểm tra luồng tạo seed tự động và thứ tự gọi trong phiên Android thực tế.

### Card Collection khi đổi mùa

RID 12691 (0x2000c2c) tạo CardCollectionData mới. Dữ liệu giữ lại ở offset 0x80 là ownedAlbumCardIds, tách biệt với ownedCardIds ở 0x60. Unity đặt lại thẻ đang sưu tập, vé, gói chờ, trạng thái rơi thẻ, bảo đảm và Lucky Spin khi ID mùa hoạt động thay đổi. Gia hạn xem trước cùng ID giữ nguyên tiến trình. Unity lưu một bản dự phòng gần nhất tại FLow.Events.v1.previousAlbum và giữ spinRevision để bảo vệ nhật ký giao dịch. Bản dự phòng chưa triển khai chức năng trưng bày ownedAlbumCardIds của game gốc.

Kiểm thử đổi mùa giữa màn, giữ nguyên cùng mùa và kiểm tra bản lưu nằm trong FlowEventChecks.cs. Xem Audit068/LifecycleTests.log.

### Tiến độ bộ thẻ và bộ đếm lượt chưa nhận thẻ mới

Chạy python ../Audit068/progress_arm.py từ flow1 trước khi chạy FlowEventChecks. Script thực thi CalculateRuleProgress (RID 11817) và nhánh 0x1fb0780–0x1fb07b8 của TryBuildProgressUpdates (RID 11821). Các hàm truy cập danh mục, so sánh ID và lọc độ hiếm dùng dữ liệu mô phỏng theo cấu hình 0.68. Unity đối chiếu từng bit của tỷ lệ hoàn thành và giá trị bộ đếm sau cập nhật trong 3.588 ca, bao gồm int.MaxValue. Kết quả ARM_PROGRESS_OK tại Audit068/ProgressTests.log. Kiểm tra nhánh tính toán cho mọi rule không có nghĩa mọi rule đều lưu bộ đếm. Chỉ Normal bật cờ theo dõi ở cấu hình hiện tại.

### Vòng đời Random theo scene 0.68

globalgamemanagers.assets định danh script 2208 là CardCollectionGameplayController (level2, GameObject 58), 2235 là CardCollectionExecution (level1, GameObject 91 CardCollectionManager). Hàm khởi tạo RID 12368 và 12364 gọi Random..ctor không tham số và lưu vào offset 0x60 và 0x30. RID 14141, 10473, 10605 và 10701 tải scene 2 khi vào màn hoặc chơi lại, RID 10471 và 10603 tải scene 1 khi về Home. RID 10786 có cả hai nhánh. RID 14502 và 4708 chuyển tiếp chế độ Single.

Unity tạo lại Random rút thẻ màn chơi tại BeginAttempt sau chốt inAttempt, giữ kết quả chuẩn bị khi quay lại trước tương tác. ReturnHome tạo lại Random mở gói sau khi xác nhận đã rời màn. SceneRngTests.log kiểm tra bằng tham chiếu đối tượng trong Unity, gồm cả gọi lặp khi chưa đổi scene. Việc tạo đúng thời điểm trong vòng đời scene không bảo đảm hai máy có cùng seed mặc định.

### Cấp gói qua GameRewardManager

RID 7472 nhận loại 53–56 và gọi RID 4859 với chỉ mục (int)value - 1. Giá trị 1–4 chọn một gói theo SGRewardCatalog.cardPackConfigs. Bốn PathID trong sharedassets0.assets theo thứ tự là 438 Basic, 440 Rare, 439 Epic, 441 Special. Audit068/gacha068.py --check đọc trực tiếp các tham chiếu này. FlowBattlePass.GrantPrizes chuyển từng phần thưởng sang GrantAlbumPack và lưu kết quả trước khi mở. PreviewOffer lưu cùng cờ đã nhận. Dữ liệu preview vẫn dùng Rare, chưa đủ bằng chứng xác định danh sách sản phẩm thương mại thực tế.

Audit068/CatalogTests.log có CARD_REWARD_CATALOG_OK 16 cho 4 loại nhân 4 chỉ mục, đối chiếu ID, kích thước và sao thẻ đầu sau khi tải lại. Không suy ra tất cả loại gói đều có nguồn phát đang hoạt động.

### Sản phẩm gói thẻ độc lập

Trong level1, bốn IAPCardPack (script 3192) trỏ vào resources.assets. Audit068/gacha068.py --check xác minh đường dẫn từ GameObject qua sản phẩm đến định nghĩa sharedassets0 trước khi so sánh CardPacks.json.

| GameObject | PathID sản phẩm | Key | PathID định nghĩa | Gói |
|---|---|---|---|---|
|1647|2659|24|438|Basic|
|820|2665|25|440|Rare|
|211|2660|26|439|Epic|
|1192|2666|27|441|Special|

Cả bốn có justBuyOneTime = 0. Trong TestMode khi album hoạt động, Offers → Test card packs cấp một gói mỗi lần chọn, lưu vào hàng đợi và mở trang Cards. Open pack hiển thị theo thứ tự nhận. Thẻ và vé thực sự thay đổi trong bản lưu đang chơi. Không thực hiện giao dịch tiền thật. Đây là luồng thử sản phẩm độc lập với KitPackHalloween và PickOneHalloween. Audit068/ProductTests.log kiểm tra mỗi sản phẩm hai lần, từ chối khóa ngoài danh mục và tải lại đủ tám gói.

### Collection kit và Pick One trong Offers

Audit068/gacha068.py đọc resources.assets 2661–2664 và danh sách quà trong level1 (GameObject 2103, script 915). RID 7046 ánh xạ IAPReward 11 qua giá trị 1–4 thành loại 53–56. RID 7233 xác định các tài nguyên đi kèm. RID 11927–11929 kiểm tra và ghi hai cờ quà miễn phí riêng.

| Mã | Phần thưởng |
|---|---|
|30|2.000 xu, tăng tốc 8 phút|
|Kit miễn phí 1|Rare, vô hạn tim 15 phút|
|Kit miễn phí 2|Slot, Sweet Pick, Blaster|
|31|Basic, 1.000 xu, Slot, Sweet Pick|
|32|Rare, 2.000 xu, Slot, Sweet Pick, Blaster|
|33|Epic, 3.000 xu, tăng tốc 12 phút, Sweet Pick, Blaster, UFO|

TestMode cấp phần thưởng vào bản lưu đang chơi. Chọn Collection kit rồi mở lại bằng Free để lấy từng quà. Pick One chỉ nhận một trong ba lựa chọn. Giữ cờ đã nhận từ bản preview cũ và xóa cờ ưu đãi album khi thay ID mùa. Thời hạn ưu đãi vẫn dùng đồng hồ preview chung của Unity. Không mô phỏng xác minh thanh toán. Audit068/BundleTests.log có CARD_BUNDLES_OK.

### Bắt đầu lượt khi bật booster

CherryPickBooster.ActiveBooster (RID 10235), GunBooster.ActiveBooster (10254) và UFOBooster.ActiveBooster (10293) gọi GameplayController.GameStart (11209) khi vào chế độ chọn mục tiêu. FlowGame.ToggleTarget ghi trạng thái bắt đầu sau khi kiểm tra có thể dùng booster, trước khi chọn mục tiêu. Hủy thao tác không khôi phục lượt chưa chơi, không tiêu booster và không rút lại thẻ. Kiểm thử trên màn 51 đọc lại PlayerPrefs giả lập sau khi bật và hủy từng loại. Xem CARD_TARGET_START_OK 3 trong Audit068/TargetTests.log.

### Thưởng album và điều kiện ưu đãi 0.68

AlbumRewards068.json trong Resources/Flow/Events lấy từ CardCollectionRewardConfig bằng Audit068/album_rewards068.py. PathID 454–459 tương ứng bộ 1–6. Tổng thưởng cả sáu bộ và giải cuối là 13.000 xu, 35 phút x2, Slot 13, Sweet Pick 15, UFO 13, Blaster 8, khung 11 và 12, avatar 26. ClaimAlbum vẫn phát giải cuối cùng lần nhận bộ thứ sáu. Cờ đã nhận từ phiên bản cũ giữ nguyên, bổ sung quyền sở hữu ngoại hình theo cờ, không phát lại tiền hay booster. Khi đổi mùa, quyền sở hữu không bị xóa.

sharedassets0 ánh xạ avatar 26 đến sprite 324 bg_avatar_40_xmas. Khung 11 và 12 qua RectTransform 413 và 411, SkeletonGraphic 486 và 484, SkeletonData 419 và 421. Tệp PNG, atlas, skel được sao chép nguyên bản, đuôi bytes cho TextAsset. Profile đang dùng vùng tĩnh trong atlas. Chưa phát timeline Spine. NEW được đánh dấu khi thu thập và xóa theo trang đang xem trong Unity.

RID 12363 gọi ClaimAlbumCard với albumCardId, RID 12735 bỏ qua 0. Cả 54 ID hiện tại đều là 0. Cùng RID 12363 dùng chuỗi 3, 2, 1 ở 0x44daaf8, 0x44dab00, 0x44dab08. Kit mở khi bộ 3 đạt 6 thẻ, Pick One cần đủ bộ 1–3, mỗi cửa sổ một ngày. Thay thế đồng hồ chung cho hai gói này. Với bản lưu cũ đủ điều kiện mà thiếu thời gian, đồng hồ bắt đầu khi nạp. Chưa tái hiện cờ từ xa, lịch popup và xác nhận mua hàng máy chủ.

Xem Audit068/AlbumGrantTests.log với ALBUM_REWARDS_OK và ALBUM_OFFER_WINDOWS_OK.

### Card Collection – khôi phục, popup, mùa và đồng bộ

- RID 12360 ghi hàng đợi thẻ khi rút, 12358/12359 đọc và lấy phần tử, 12388 xử lý thẻ trước gói. RID 12411/12412 kiểm tra việc trình bày thưởng trước khi xét bộ. FlowAlbumPacks và FlowCollectionUI giữ thẻ đơn đến khi xác nhận. Gói đã lấy ra được lưu riêng trong activePack cho đến cuối hiệu ứng. Đây là biện pháp bảo toàn hiển thị của Unity. Không thực hiện lại lượt rút lúc phát lại. Hàng đợi có thể được khôi phục ở Home hoặc bằng cách mở album.
- RID 13328 và 11941 kiểm tra LiveOps và đánh dấu lần đầu mở album. Unity hiển thị hướng dẫn sau hàng đợi, cho phép xem lại và chuyển tới bộ đủ điều kiện. Đây là nội dung hướng dẫn giản lược. Chưa đối chiếu đầy đủ thứ tự giữa các sự kiện ở Home.
- RID 12297, 12692, 12693. Dùng cửa sổ [start,end), từ chối cấu hình cũ hơn, giữ tiến trình khi hết hạn, khôi phục cùng mùa khi được gia hạn và tạo album mới khi tăng ID trong cửa sổ hợp lệ. Preview ngoài lịch chỉ chạy khi TestMode và showPreviewEvents cùng bật. Dữ liệu đóng gói không có cập nhật Remote Config hoặc giờ máy chủ.
- RID 12671/12672 và 1838. FlowAlbumStorage.cs có bản chụp riêng của Unity phiên bản 4, kiểm tra xung đột cục bộ và bản sao dự phòng trước khi nhập. Đây không phải định dạng truyền dữ liệu đã xác nhận với máy chủ gốc. Chưa có dịch vụ vận chuyển dữ liệu, xác thực tài khoản, xác nhận IAP hay giao dịch máy chủ. Chỉ nhập từ nguồn đã được backend của dự án xác thực. Bản chụp album không chứa ví tiền, booster, Offers hay dữ liệu sự kiện khác.
- Giao dịch nhận thưởng bộ và giải cuối có nhật ký PlayerPrefs với số dư trước và đích. Nếu khởi động lại khi ví đã nhận một phần, chỉ ghi bù phần còn thiếu. Khi số dư không khớp cả hai giá trị, giữ nhật ký để đối soát. Không ghi đè số dư khác.
- Audit068/AlbumQueueTests.log có ALBUM_RECOVERY_OK và FLOW_EVENT_CHECKS_OK. Kiểm thử dùng PlayerPrefs giả lập và nạp lại InitEvents, không phải thử tắt tiến trình trên Android hoặc giao dịch mạng.

### Minigun 0.68 – thay thế giả định tự bắn theo chuỗi thắng

- RID 10252–10254 của GunBooster dẫn tới RID 10983 PlayWinStreak. Đây là nơi gọi trực tiếp duy nhất tìm thấy trong index.csv. Chưa thấy cơ sở cho công thức chia chuỗi thắng cho 3, trần ba phát hoặc tự kích hoạt ở màn 11. Unity giữ bộ đếm thắng độc lập. Nút Blaster mở ở level 7 theo GunBoosterTutorialLevelCondition1 trong resources.assets (tên `"Gun Blaster"`, mô tả `"Blast a portion of the pixels"`, giá mua 1.700 xu cho 3 lượt theo sharedassets2 PathID 2049). Hướng dẫn ở level 7 gồm popup mở khóa → vùng focus nút Gun Blaster → bắn thử miễn phí không trừ kho → cộng `+2` lượt theo `RemoteConfigKey.unlockBoosterReward` (`0x1a`, giá trị `"2"` tại `resources.assets` offset `0x361d558`, RID 10869/10875); kiểm thử tự động qua `CANNON_TUTORIAL_OK`.
- RID 10994 và 9261 lọc allPixels và cratePixels, bỏ đối tượng hết giá trị hoặc đã được đặt chỗ. Nếu tập rỗng hoặc hệ số không dương thì không bắn. Nếu còn mục tiêu thì shots = max(1, RoundToEven(float(count * 0.05))). Mỗi lần dùng Random.Range(0,count), đếm số lần trúng đối tượng và thay vị trí đã hết lượt trúng bằng phần tử cuối (9263). Mỗi phát phá một đơn vị theo RID 9262. Unity dùng BigBoardBlock làm đại diện cho mục tiêu nhiều đơn vị và cập nhật mở khóa/ô ẩn trực tiếp theo từng phát bắn.
- RID 9262, 7911–7915, 7964–7974, 8126–8131, 10166–10176 và 9129 xác nhận thứ tự trừ đơn vị khi phá pixel: hàng đợi (chọn cột có trọng số rồi chọn hộp ngẫu nhiên, gồm cả hộp trong Pipe và giải phóng liên kết khi hết đơn vị) → khay chờ (ưu tiên từ trái sang phải theo `originCell.x`, RID 10176) → BoxCell (nếu có). Nếu pixel đóng băng bị vỡ hoàn toàn, thực hiện thêm một lượt trừ FireBox (gồm cả FireBox trong Pipe, RID 8127/8131) theo cùng thứ tự hàng đợi → khay chờ → BoxCell. `Audit068/cannon_dispatch.py` chạy trực tiếp nhánh ARM64 RID 9262 cho đủ 64 tổ hợp cờ và đối chiếu với Unity (`CANNON_DISPATCH_OK 64`). Trong 1.000 màn JSON hiện tại của flow1 không có BoxCell/FrozenTopBlockDef/IceMelterQueueBlockDef; toàn bộ 1.000 màn giữ cân bằng tổng màu (`CANNON_LEVELS 1000`).
- WinStreakConfig trong sharedassets2 (PathID 2053) cung cấp hệ số `0.05`, `delayAppear = 0.55 s`, `delayBetweenFire = 0.001 s`, `delayDisappear = 1.1 s`, `speed = 30`, đường cong tuyến tính và thông số rung (`0.075 s`, `0.02`, vibrato `25`). RID 10994 phát `sfx_Ingame_Streak_Gun_appear`, lặp `sfx_Ingame_Streak_Gun_shoot` trong lúc bắn rồi dừng âm lặp và phát `sfx_Ingame_Streak_Gun_disappear` khi kết thúc. Tài nguyên `GunAni.fbx` có `Spawn`, `Shoot`, `Dis`, texture `Gun_Diffuse_Cyan` và spritesheet nổ 3×3 `explosion_round_3x3.png` (từ `BulletFatExplosionBlue`, PoolObject `0x2a` trong RID 10979). Unity phát hiệu ứng xuất hiện, chớp nòng, vệt đạn định hướng, nổ 9 khung 3×3 tại điểm trúng và rung bảng theo cấu hình gốc; chưa so sánh trực tiếp video Android.
- Chạy `python ../Audit068/cannon_arm.py` và `python ../Audit068/cannon_dispatch.py` trước FlowEventChecks. Log `Audit068/CannonIceTests.log`, biên dịch sạch `Audit068/CannonFinalNormal.log`, ảnh chạy thực tế `Audit068/Cannon51.png`.

### Đối chiếu toàn bộ các sự kiện còn lại theo ARM64 bản 0.68

- **Daily Login 0.68 (`FlowGame.cs`, `FlowUI.cs`)**: Mở từ Level 20 (`RID 12780`), đúng 9 phần thưởng gốc (`sharedassets1.assets` / `Audit068/daily.csv`: 3× vô hạn tim 10/20/30 phút, 3× Speed 2× 4/8/12 phút, 3× xu 100/150/200), xáo trộn và lưu cố định theo ngày đến khi chọn 1 trong 9 giỏ quà (`RID 6707/6708/12783`), phát 4 clip Spine `EX_dailyreward` (`idle_close`, `idle_open`, `open_choosen`, `open_other`) qua `FlowSpinMesh.Clip(...)`. Kiểm thử `DAILY_LOGIN_OK`.
- **Monthly Leaderboard 0.68 (`FlowRank.cs`, `FlowEventRewards.cs`, `FlowEventsUI.cs`)**: Tính điểm từ Level 30 (`RID 1966`) theo công thức ARM64 `MonthlyLeaderboardScoring.GetExpectedScore` (`RID 2157`: Normal `2/1`, Hard `4/3/2`, Extreme `6/5/4/3` theo lượt thử `1..4+`), bảng thưởng 10 hạng `worldRewards` từ `sharedassets1.assets` pid `2695` (`#1`: 5.000 xu + 3× cả 4 booster; `#2`: 3.000 xu + 2× Slot/Pick/Blaster; `#3`: 2.000 xu + 1× Slot/Pick/Blaster; `#4–#10`: booster theo đúng bảng gốc), hỗ trợ nhận thưởng thuần booster ở hạng `#4–#10`, sửa lỗi chính tả `"Leaderboard"` và thêm `LeaderboardTutorial` lần đầu mở (`RID 14010/14038`). Danh sách đối thủ và bảng xếp hạng vận hành offline (không có máy chủ trực tuyến). Kiểm thử `LEADERBOARD_OK`.
- **Giai đoạn 9 — 5 gói ưu đãi 0.68 (`FlowEventRewards.cs`, `FlowCollectionUI.cs`)**: Đối chiếu trực tiếp từ `resources.assets` (`0x3618720..0x3618b20`) và `libil2cpp.so` (`0xc22200`):
  - **Starter Pack** (Lv 11, `$1.99`, 24h): 2.000 xu + 30 phút vô hạn tim + 30 phút Speed 2× (`EX_Starter_pack` Spine).
  - **No Ads / No Ads Pack** (`$7.99` / `$9.99`, 24h): cờ No Ads + 2.000 xu + 30 phút vô hạn tim + 2× cả 4 booster + 30 phút Speed 2× (`EX_Remove_ads` Spine).
  - **Speed Up Pack 1 & 2** (Lv 80, `DateTime.AddDays` `RID 6538`): 7 ngày Speed 2× (Pack 1) hoặc 30 ngày Speed 2× + 2.000 xu + 2× cả 4 booster (Pack 2) (`icon_SpeedUpPack` Spine).
  - **Thanksgiving Feast** (Lv 26, `RID 13472/14283`): Pack 1 (`$9.99`: Avatar 25 + 2.000 xu + 24h vô hạn tim + 60 phút Speed 2×), Pack 2 (`$14.99`: Frame 10 + 5× cả 4 booster), All Pack (`$19.99`: gộp cả hai và khóa lại các gói con) (`Icon_Popup_Offer_Thanksgiving` Spine).
  - **Player Survey** (Lv 50, `RID 13468/14275`): thưởng **1.000 xu** (`0xc22200`).
  - Tất cả vận hành trong TestMode preview (không giao dịch IAP thật hay gửi khảo sát ra máy chủ). Kiểm thử `OFFERS_068_OK`.
- **Food Streak 0.68 (`FlowFoodStreak.cs`, `FlowFoodStreakUI.cs`, `FlowUI.cs`)**: Giữ nguyên 25 mốc thưởng, hệ số độ khó `1/3/5`, chuỗi `×1/×5/×10/×25/×100`; bổ sung 3 bộ Spine gốc (`FoodStreak_AreYouSure` với `x5/x10/x25/x100` trong popup cảnh báo rời màn `RID 10625/10627`, `Food_Streak_rewards_flag` và `Food_Streak_rewards_fx` trong popup nhận thưởng) và `FoodStreakTutorial` lần đầu mở (`RID 13092/13398`). Kiểm thử `FOOD_STREAK_OK`.
- **Battle Pass / Food Pass 0.68 (`FlowBattlePass.cs`, `FlowGame.cs`)**: Đối chiếu `BattlePassManager..cctor` (`0xc68ba0`), `GPGameWinState.BattlePassKeyCollectTemp` (`RID 11038`) và `sharedassets1.assets` (`BattlePassData`, 31 mốc `S00..S30`): mở tại **Level 35**, chu kỳ **30 ngày** (`2.592.000 s`), chìa khóa theo độ khó **Normal `+1` / Hard `+3` / Extreme `+5`**, Bonus Bank **10 chìa khóa = 125 xu** (tối đa 5.000 xu), bổ sung `BattlePassTutorial` lần đầu mở (`RID 11737`) và icon Spine `EX_Battle_pass`. Kiểm thử `BATTLE_PASS_OK`.
- **Lucky Spin SplitMix64 RNG & Card Collection Spine (`FlowLuckySpin.cs`, `FlowProfile.cs`, `FlowEventFX.cs`, `FlowEvents.cs`)**: `Audit068/spin_rng_arm.py` chạy trực tiếp ARM64 `RID 4549` + `RID 12650` trên Unicorn (100/100 lượt khớp từng bit) và xuất 30 vector cho Unity đối chiếu `ARM_SPIN_RNG_OK 30`. Khung avatar 11 & 12 chạy Spine động `Frame_Avatar_14/15_Christmas` (`Frame11Anim`/`Frame12Anim`), mở gói thẻ chạy Spine `Collection_Christmas_OpenPackCard` + `fx` (`PackOpen1_appear_top`/`2_active_top`), lưu bền vững danh sách `ownedAlbumCardIds` xuyên mùa (`ALBUM_SPINE_OK`).
- **Thứ tự hàng đợi popup Home 0.68 (`FlowEventsUI.cs`)**: Đối chiếu đầy đủ 22 bước trong `HomeFlowOrder.Create` (`RID 13196`): `DailyLogin` → `LeaderboardReward` → `CardCollectionReward` → `FoodPassEnd` → `FoodRushResult` → `TreeClimbReward` → chuỗi tutorial (`FoodRush` → `FoodPass` → `FoodStreak` → `TreeClimb` → `CardCollection`) → `FoodRushReminder` → Deep Links (`christmas` → `foodrush`). Kiểm thử `HOME_QUEUE_OK`.
- **Nhật ký kiểm thử tổng hợp**: `Audit068/FullEventParityTests3.log` (`CHECKS_EXIT=0`, **42/42 mốc `*_OK`** và `FLOW_EVENT_CHECKS_OK`) và biên dịch bản chuẩn không có `Assets/csc.rsp` tại `Audit068/FullEventParityNormal3.log` (`NORMAL_EXIT=0`, `Tundra build success`).
- **Hoàn thiện chuyên sâu đợt cuối (`FlowEventServices.cs`, `FlowCollectionUI.cs`, `FlowCannon.cs`, `FlowRank.cs`, `FlowEventsUI.cs`, `FlowAudio.cs`, `FlowUI.cs`)**:
  - **Màn trưng bày Album Archive (`ownedAlbumCardIds`) & Review Card**: Thêm màn hình **Archive** xem toàn bộ thẻ sưu tầm xuyên mùa + chạm xem chi tiết từng thẻ kèm âm thanh gốc `ReviewCard.wav`, nhạc nền `CardCollection_Background.wav` / `FoodRush_Background.wav`, âm thanh `Card_Normal_Reward.wav` & `ui_reward.wav` (`EVENT_DEEP_ASSETS_OK`).
  - **Gun Blaster Tầng 3 `BoxCell`**: Bổ sung tầng trích xuất thứ 3 `BoxCell` (`PixelBoardActions.ExtractBoxCellValue`, `RID 9129` / `RID 9262`) cho cả đơn vị màu thường lẫn `FireBox` khi vỡ pixel đóng băng (`CANNON_BOXCELL_OK`).
  - **`PendingIapRewardStep` (`RID 13444`) & `FoodPassFlyContributor` (`RID 13196`)**: Triển khai nhật ký khôi phục giao dịch gián đoạn `FLow.Events.v1.iap.pending` đứng đúng bước #2 ngay sau `DailyLoginStep`, thêm hiệu ứng bay chìa khóa Battle Pass về nút Home gắn Spine `EX_Battle_pass` (`PENDING_IAP_OK`).
  - **Monthly Leaderboard nâng cao**: Thêm 2 tab **World / Country**, kiểm tra khung nghỉ 4 giờ đầu tháng (`seasonBreakHours = 4`), Spine `anim_LeaderBoard_SeasonHistoryMaster` (`RankMasterfx_bot`) ở màn lịch sử, và giao diện backend có thể cắm máy chủ thật `IMonthlyLeaderboardBackend`.
  - **Popup Offer Spine gốc & kiến trúc dịch vụ cắm sẵn**: Gắn các Spine popup gốc (`pack_SpeedUp`, `Popup_Offer_Thanksgiving_Feast`, `Christmas_ChristmasPack`, `Christmas_Pick_One_Offer`, `Collection_Christmas_GrandReward_chest`), cổng chặn quảng cáo xen kẽ `CanShowInterstitial` theo cờ `NoAds`, cùng bộ interface `IFlowRemoteConfigService` (hỗ trợ `ServerTimeOffsetSeconds` cho `EventNow`), `IFlowBillingService` và bảng SKU gốc 0.68 (`StoreProductId`).


## Các gói thương mại & Survey 0.68 (P2)

- Đối chiếu trực tiếp `resources.assets` (`0x3618160..0x361d558`), `libil2cpp.so` (ARM64 + `.rela.dyn`) và `global-metadata.dat` của `FoodHunt_068`:
  - **Đủ 39 SKU & giá gạch ngang (Fake Price)**: 6 Coin Packs (`CoinPack1..6`: 1.000 → 100.000 xu, `$1.99..$99.99`), 3 Shop Bundles (`MiniBundle` `$14.99/$18`, `ValueBundle` `$29.99/$45`, `MegaBundle` `$59.99/$127`), 5 Progressive Fail Offers (`CurrFailOffer` 0..4: `Special/Premium/Ultimate/Master/InfinityOffer` `$4.99..$99.99`, hiện trên màn Revive/Shop từ Lv 5 và tăng bậc mỗi khi mua), cùng toàn bộ SKU chính xác (`foodhunt.vgf.speed_up_1/2`, `foodhunt_kitpack_halloween`, `foodhunt_pickone_halloween_1..3`, `foodhunt_reward_avatar`, `foodhunt_reward_frame_avatar`).
  - **Hạn giờ & reset ngày mới chuẩn ARM64**: Starter Pack (`OpenHomeCount == 2`, Lv 11) & No Ads Pack (`!IsNoAdsCoinShown && IsInterShown && !IsRemoveAds`) đều dùng hạn **6 giờ** (`21.600s`) kèm kẹp chống chỉnh đồng hồ `21.600s` (RID 13442, 13465, 13580, 13581); `CheckOfferResetNewDay` (RID 13579) đặt lại trạng thái theo ngày mới; Thanksgiving Feast dùng hạn `2026-11-30` và ẩn ngay nút All khi mua Pack 1 hoặc Pack 2 (RID 13473, 13476, 6860, 14283).
  - **Speed Up Pack Activation & `UnlimitedSpeedUp`**: phân tích JSON Remote Config `speedUpPack` (`versionPack`, `levelShow: 80`, `startTime`, `endTime`, RID 14201–14213), tách riêng `UnlimitedSpeedUp` theo ngày cộng dồn (`DateTime.AddDays(7 / 30)`, RID 6537–6540) độc lập với phút `X2Speed` lẻ và mở khóa 2× miễn phí trong gameplay (`SpeedBuffButton`, RID 10534).
  - **Survey 0.68 (`SurveyStep` RID 13468–13469 & `SurveyOfferPopup` RID 14258–14275)**: kiểm tra `EnableSurvey` (mặc định `false`), `!IsOpenSurvey`, `Level >= 50`, `CountryCode == "US"`; đủ 16 URL `tally.so` gốc (8 Android + 8 iOS cho `KR/PT/RU/JP/DE/FR/ES/_`); mở URL, chờ `2.0s` (`WaitForSeconds`), ghi `SVRewardClaimed` và thưởng `+1.000 xu` (kèm khôi phục thưởng khi đóng app giữa 2s).
- Thanh toán thật (Google Play / App Store billing) và Remote Config live tiếp tục tách qua interface `IFlowBillingService` / `IFlowRemoteConfigService`; toàn bộ mua thử trong Editor/QA chạy trong `TestMode` + `QaSandbox` an toàn, không ảnh hưởng dữ liệu chơi thật.


## Monthly Leaderboard 0.68 — Hoàn thiện 100% client (Bước 1–7)

- **Chuẩn hóa quốc gia (`MonthlyLeaderboardCountryConfig`, RID 2135–2139)** trong `FlowMonthlyCloud.cs`: đủ 23 mã quốc gia hỗ trợ, 24 alias 3 ký tự & `UK→GB`, fallback bucket `"OTHER"`, tích hợp vào `RankSnapshot.NormalizeCountryCode`, `Bucket()` và `PendingLevelPass`.
- **Tính điểm nghiêm ngặt (`RID 2157`) & `listLimit = 1.000`**: `MonthlyLeaderboardScore` ném `ArgumentOutOfRangeException` khi `difficulty` ngoài `0..2` (`MonthlyLeaderboardScoringStrict` kiểm tra thêm `attemptCount >= 1`); `FlowRank.cs` giới hạn tối đa `1.000` hàng cho bảng Monthly (`10` cho Master).
- **Làm mới Snapshot chuẩn `900s` / `5s` (`RID 13998`) & lưu vị trí cuộn theo scope (`RID 14058`)**: `ShouldFetchRankSnapshot` áp dụng TTL 900 giây và chống gọi lại trong 5 giây; `rankScrollOffsets` lưu và khôi phục vị trí cuộn riêng cho từng cặp `(tab, scope, mùa)`.
- **`MonthlyLeaderboardCloudSave` (`RID 2129–2134`) & chỉ số Cúp**: triển khai `IsUsable`, `PreferCloud`, `HasClosedCups` (version 2), `Merge`, cùng hiển thị `TotalCups` & `HighestCups` với icon gốc.
- **Popup thưởng độc lập (`LeaderboardRewardPopup`, RID 13858–13891) & `LeaderboardIntroductionStep` (`RID 14019`)**: tách `ShowStandaloneRankRewardPopup` toàn màn hình độc lập khỏi `EventPage.History`, tích hợp `LeaderboardTutorial` vào `HomeFlowOrder`, lấy mẫu đủ 5 clip `anim_LeaderBoard_SeasonHistoryMaster` (`fx_bot`, `fx_flash`, `fx_top`, `leaves_L`, `leaves_R`) và nạp 16 sprite UI gốc của `FoodHunt_068`.


## Hoàn thiện P2 nâng cao — `PendingIAPHandler`, Shop Home/Gameplay & 17 Sprite + 2 Spine FX

- **`FlowPendingIap.cs` (`RID 7196–7225`, `RID 6942`)**: hàng đợi nhiều giao dịch pending (tương thích ngược bản lưu đơn cũ), sổ chống trả trùng `grantedTransactionIds` (`IsTransactionGranted` / `MarkTransactionGranted`), hoãn/khôi phục theo bối cảnh (`DeferPendingIapReward` / `ResumeDeferredPendingIapRewards`), 2 gói Play Games (`foodhunt_reward_avatar` → Avatar 24, `foodhunt_reward_frame_avatar` → Khung 9), và ghi nhận hồ sơ chi tiêu `IsIapPayer` / `IapPurchaseCount` (`UserProfile.AddIapProfile`).
- **Cổng Home Offer chuẩn ARM64 & tự đóng khi hết giờ**: `ResolveStrictHomeOfferStep`, `HomeMainPopup.CheckShowButton` (hiển thị đếm ngược gói đang hoạt động trên nút Home), và tự đóng popup Starter/NoAds/SpeedUp/Thanksgiving trong `TickLiveEvents()` ngay khi đồng hồ về 0.
- **`ShopHomePopup` & `ShopGameplay` (`OpenShopAt`, `RID 10763/10767/14198`)**: mở trực tiếp từ thanh Gold trên cả Home và Gameplay/Revive, ưu tiên StarterPack 6h trước FailOffer, hiển thị đủ 5 banner Fail Offer riêng (`05..09`), 3 Shop Bundles, 6 icon Coin Pack riêng (`01..06`), kèm Spine `FxMiniShop`.
- **Màn Revive (`GameOutOfTime.CheckActiveFailOffer`, `RID 10654`) & HUD `UnlimitedSpeedUp`**: hỗ trợ đầy đủ thứ tự FailOffer (0..4) → StarterPack → NoAds → BattlePass; nút tốc độ gameplay tự đổi sang `bt_speedup_pack_ON/OFF` kèm Spine `FxSpeedUp` khi đang có `UnlimitedSpeedUp`.


## Đối chiếu & hoàn thiện P3 — Battle Pass, Food Streak, Daily Login (100% client `0.68`)

- **Bảng dữ liệu nhị phân khớp 100% (`sharedassets1.assets`)**: Battle Pass **31/31 bậc** (`0x731b08`, 0 sai lệch), Food Streak **25/25 mốc** (`0x7338e0`, điểm cơ sở `1/3/5`, hệ số `1/5/10/25/100`), Daily Login **9/9 phần thưởng** (`0x732188`, Lv 20, `3×(10/20/30m ♥)`, `3×(4/8/12m 2×)`, `3×(100/150/200 xu)`).
- **Sửa lỗi P0 `FlowGame.Difficulty` phẳng `0` trên 1.000 màn JSON**: đọc dự phòng từ `RushDifficulty.bytes` (`LevelData.levelTag` gốc 0.68), khôi phục đúng điểm thưởng Hard/Extreme cho cả **Battle Pass (+1/+3/+5 chìa)**, **Food Streak (×1/×3/×5)** và **Monthly Leaderboard (2/4/6 điểm)**.
- **Battle Pass**: sửa nội dung hộp thoại hướng dẫn (`Normal +1 • Hard +3 • Extreme +5`), kích hoạt Premium tự mở ngay bậc 0 (`HeartLimit = 8`), gắn Spine `PassBonus` (`Idle → End`) + sprite `PassBonusBankSlot` & `PassActivateBanner`.
- **Food Streak**: bổ sung cờ bền vững `attemptActive` (`FoodStreakExecution.OnLevelStarted` RID 12886) để tự reset chuỗi khi tắt app giữa màn chơi, nạp 9 sprite UI gốc (`StreakBg`, `StreakCookie`, `StreakCookieBig`, `StreakTitle`, `StreakRewardsTitle`, `StreakPanelBar`, `StreakTimeSlot`, `StreakProgBg`, `StreakProgFill`).
- **Daily Login**: triển khai diễn hoạt mở giỏ 2 giai đoạn chuẩn `DailyLoginPopup` (`RID 12784 RevealSelectedBasket` phóng `1.08×` trong `0.28s` → `RID 12785 RevealOtherBaskets` mở 8 giỏ còn lại).


## Rà soát & hoàn thiện tổng thể 11 hạng mục (P0 → P3)

- **Mục 1 (`P0` — Toàn bộ source, vector ARM64 & cô lập QA Sandbox)**:
  - Đồng bộ và bắt buộc chạy đủ **14/14 tệp vector ARM64 / nhị phân** qua `RequireAuditVector` (chấm dứt hoàn toàn việc skip ngầm, kích hoạt chạy thật `TREE_CONTACT_ARM_OK 1006` và `CANNON_ORIGINAL_BOXES_OK 66`).
  - Bổ sung toàn bộ khóa `PlayerPrefs` còn thiếu vào `QaSandboxSnapshot` (gồm `FLow.Gun.Stats`, `FLow.BoosterConfirm`, `FLow.FoodRush.Notifications`, `FLow.Monthly.Install`, 11 khóa `FLow.Tutorial.Mechanic.*`, toàn bộ khóa `.mirror` và khóa động theo `OwnerUid`).
- **Mục 2 (`P0` — Thứ tự 23 bước `HomeFlowOrder.Create` `RID 13196` & điều phối đa popup)**:
  - Giải mã trực tiếp 23 slot TypeInfo của `RID 13196` từ `libil2cpp.so`, bổ sung **`FoodStreakProgressStep`** (`RID 13367–13380`) đúng vị trí **#6** (sau `FoodPassEndStep`, trước `FoodRushResultStep`) để khôi phục trình diễn điểm/mốc Food Streak chưa hiển thị khi về Home.
  - Chuẩn hóa phiên vào Home (`ResetHomeFlowEntry`, `homeFlowShownMask`, `AdvanceHomeFlowAfterDismiss`): `PrepareStarterOfferForEntry` (`OpenHomeCount++`, `RID 13460/13577`) chỉ chạy **đúng 1 lần mỗi lượt vào Home**, tự động nối sang popup kế tiếp khi đóng popup hiện tại và chống lặp vô hạn các popup đã bấm đóng trong cùng lượt.
  - Tự động kích hoạt cổng `ResolveStrictHomeOfferStep` ở chế độ vận hành thực (`!TestMode`) và kiểm tra đủ `FoodRushUseDeepLink && now < rushEnd` cho `FoodRushDeepLinkStep` (`RID 13356 / 3649`).
- **Mục 3 (`P0` — Remote Config gốc `0.68`, đồng hồ thời gian & sao lưu `.mirror`)**:
  - Hỗ trợ đọc trực tiếp các khóa `RemoteConfigKey` gốc từ `resources.assets` (`treeTopClimbEvent`, `foodStreakEvent`, `cardCollectionLiveOps`, `speedUpPack`, `EnableSurvey`, `unlockBoosterReward`, `monthlyLeaderboardEnabled`) song song với `flow_events_v1`, tôn trọng cổng `IFlowEventClockStatus.IsTimeReady`.
  - Mở rộng cơ chế ghi kép + tự phục hồi khi hỏng JSON từ bản `.mirror` sang cả **Food Streak**, **Battle Pass** và **Pending IAP / Granted Transactions / IAP Profile** (`P0_VECTORS_AND_MIRROR_OK`, `P0_REMOTE_CONFIG_068_OK`, `P0_HOME_FLOW_RUNNER_OK`).
