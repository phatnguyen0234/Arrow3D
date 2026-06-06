# Arrow3D

Arrow3D là prototype puzzle 3D xây bằng Unity, nơi người chơi quan sát các mũi tên chạy trên bề mặt khối voxel, xoay board để nhìn rõ hình khối và chạm đúng arrow để giải toàn bộ màn chơi. Dự án tập trung vào đọc hướng di chuyển trên mặt khối 3D, phát hiện va chạm, quản lý số tim và lưu lại phiên chơi đang dở.

## Tính năng

- Gameplay puzzle 3D theo bề mặt voxel: mũi tên di chuyển dọc các mặt ngoài của khối thay vì trên mặt phẳng 2D.
- Có thể xoay khối trực tiếp bằng kéo chuột và zoom camera bằng cuộn chuột để quan sát hướng đi trên nhiều mặt.
- Cơ chế click chọn arrow theo raycast vào hitbox runtime trên bề mặt model.
- Hệ thống va chạm và rollback: khi arrow đụng đường đã bị chiếm, game hiển thị lỗi, trừ tim và đưa arrow về trạng thái gốc.
- Hệ thống save/load runtime: lưu level đang chơi dở, số tim còn lại, tiến độ clear và trạng thái từng arrow.
- Home flow có `Play` / `Continue` theo trạng thái save hiện tại.
- Bộ dữ liệu level 3D tách riêng bằng `VoxelLevelConfig` và `VoxelLevelDatabase`.
- Có pipeline generator/validator cho level voxel để thử nghiệm sinh level và kiểm tra độ hợp lệ của đường đi.

## Công nghệ

- `Unity 2022.3.62f3`
- `C#`
- `ScriptableObject` cho `VoxelLevelConfig`, `VoxelLevelDatabase` và profile generation
- `Unity UI` + `TextMeshPro` cho Home / Gameplay HUD
- `Physics` + `Raycast` / `SphereCast` cho click chọn arrow và xử lý va chạm
- Runtime mesh generation cho outer shell của khối voxel
- `PlayerPrefs` cho save progress và run-state

## Kiến trúc

Dự án 3D hiện được chia thành các nhóm chính:

- `Voxel`: runtime chính của game 3D, gồm flow level, save/load, board rotation, arrow movement, occupancy và UI gameplay.
- `VoxelGeneration`: sinh level voxel, validate continuity/coverage và chấm dữ liệu cho prototype 3D.
- `Cube`: các kiểu dữ liệu và utility hỗ trợ biểu diễn mặt khối, hướng mặt và một số prototype/generator liên quan đến hình học cube.
- `Data/VoxelLevels`: database level 3D và các asset level để load trực tiếp trong scene.
- `Prefabs/Voxel`: prefab block dùng để dựng khối voxel khi cần.

Luồng chính của game:

- `VoxelLevelFlowController` điều phối Home, Gameplay, save/load và chuyển level tiếp theo.
- `VoxelLevelLoader` lấy level hiện tại từ `VoxelLevelDatabase`.
- `VoxelLevelBuilder` dựng hình khối voxel, outer shell và sinh toàn bộ arrow runtime của màn.
- `VoxelBoardRotator` cho phép người chơi xoay board 3D và zoom camera trong lúc quan sát.
- `VoxelArrowMovement` điều khiển từng arrow chạy trên bề mặt khối, kiểm tra va chạm và clear khi thoát khỏi shape hợp lệ.
- `VoxelArrowOccupancyManager` theo dõi ô bề mặt nào đang bị arrow chiếm.
- `VoxelGameManager` quản lý tổng số arrow cần clear và phát tín hiệu thắng/thua.
- `VoxelLifeSystem` giữ số tim hiện tại và xử lý `OutOfLives`.

## Giao diện game

Flow màn hình hiện tại gồm 2 trạng thái chính:

- `Home`: hiển thị tên game, level hiện tại và nút `Play` hoặc `Continue`.
- `Gameplay`: hiển thị level hiện tại, cụm tim, nút `Back`, `Restart` và shape 3D có thể xoay trực tiếp.

Thông tin người chơi nhìn thấy trong gameplay:

- `Level`: level đang chơi.
- `Hearts`: số lượt sai còn lại.
- `Arrow state`: mũi tên thường, mũi tên đang chạy và mũi tên lỗi khi va chạm.
- `3D board`: hình khối voxel cần xoay để đọc hết đường đi trên các mặt.

## Hình ảnh minh họa

Màn Home với trạng thái `Continue` ở level 1:

![Home Level 1 Continue](Docs/Screenshots/home-level-1-continue.png)

Level 1 ở góc nhìn phẳng, tập trung vào đường đi trên bề mặt đầu tiên:

![Gameplay Level 1 Flat](Docs/Screenshots/gameplay-level-1-flat.png)

Level 1 khi khối đã hiện outer shell rõ hơn:

![Gameplay Level 1 Shell](Docs/Screenshots/gameplay-level-1-shell.png)

Level 1 với board đã được xoay để đọc đường đi trên nhiều mặt:

![Gameplay Level 1 Rotated](Docs/Screenshots/gameplay-level-1-rotated.png)

Màn Home với trạng thái `Play` ở level 2:

![Home Level 2 Play](Docs/Screenshots/home-level-2-play.png)

Level 2 trong trạng thái va chạm và mất tim:

![Gameplay Level 2 Collision A](Docs/Screenshots/gameplay-level-2-collision-a.png)

Một góc va chạm khác ở level 2:

![Gameplay Level 2 Collision B](Docs/Screenshots/gameplay-level-2-collision-b.png)

Level 7 với shape dài và nhiều cụm đường đi nối tiếp:

![Gameplay Level 7](Docs/Screenshots/gameplay-level-7.png)

Level 7 khi một arrow lỗi được highlight:

![Gameplay Level 7 Collision](Docs/Screenshots/gameplay-level-7-collision.png)

Level 8 với shape phức tạp hơn và khoảng trống giữa các khối:

![Gameplay Level 8](Docs/Screenshots/gameplay-level-8.png)

Level 8 khi xảy ra va chạm ở cụm bên trái:

![Gameplay Level 8 Collision](Docs/Screenshots/gameplay-level-8-collision.png)

Màn Home với trạng thái `Continue` ở level 8:

![Home Level 8 Continue](Docs/Screenshots/home-level-8-continue.png)

Level 9:

![Gameplay Level 9](Docs/Screenshots/gameplay-level-9.png)

Level 10:

![Gameplay Level 10](Docs/Screenshots/gameplay-level-10.png)

## Chạy project

1. Mở project bằng `Unity 2022.3.62f3`.
2. Mở scene `Assets/_Project/Scenes/CubePrototype.unity`.
3. Nhấn `Play` trong Unity Editor.
