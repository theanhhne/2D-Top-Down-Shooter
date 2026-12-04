---
name: unity-top-down-shooter
description: Kiến trúc, quy ước và quy trình làm việc cho project Unity "2D Top Down Shooter" (Unity 6000.3, Input System, URP). Dùng skill này mỗi khi sửa hoặc thêm gameplay, cân bằng game, wave, enemy, boss, vật phẩm, đạn, máu, bất tử, HUD/UI, hoặc khi viết Editor script đổi giá trị trong scene/prefab của project này, kể cả khi người dùng chỉ nói "chỉnh game", "thêm enemy", "sửa boss", "cân bằng", "thêm UI".
---

# 2D Top Down Shooter - quy ước project

Project Unity 6000.3.2f1, dùng Input System, URP, TextMeshPro. Rigidbody2D dùng API Unity 6: `linearVelocity`, `linearDamping` (không dùng `velocity`, `drag`).

## Nguyên tắc số 1: tin code thật

Giá trị serialize trong `Assets/Scenes/Game.unity` và prefab có thể khác default trong code. Luôn đọc giá trị thật trước khi dựa vào con số nào. Ví dụ đã gặp: `normalEnemyGrowthPercent` mặc định 25 trong code nhưng scene đặt 10. Nếu tài liệu (kể cả file này) khác code thật, tin code thật và báo lại chỗ lệch.

## Cấu trúc

Code ở `Assets/Script`:

- `Game/`: PlayerMovement, PlayerShoot, Bullets, PlayerDamagedInvincibility, GameManager, MainMenu, MuzzleFlash
- `Health/`: HealthController, InvincibilityController, các collectable liên quan máu
- `Enemy/`: EnemyMovement, EnemyAttack, PlayerAwareness, EnemySpawner, EnemyWaveMember, EnemyDestroyController, EnemyDeathHitStop, EnemyHealthBar
- `Wave/`: WaveManager, WaveUI
- `Items/`: collectable (đạn, máu, multishot, nâng cấp súng, bất tử, tăng tốc), spawner và bảng drop
- `Score/`: ScoreController, ScoreUI
- `GameFeel/`: CameraFollow, ArenaBounds và các hiệu ứng (rung, vignette, popup sát thương)
- Ngoài thư mục con: SpriteFlash, EnemyDamagedFlash, PauseMenu

Prefab ở `Assets/Prefaps` (đúng chính tả này, không phải `Prefabs`). Boss và Strong Enemy là Prefab Variant của `Enemy.prefab`: giá trị override nằm trong file variant, và code có thể ghi đè lúc runtime. Ví dụ: `EnemySpawner` gọi `SetDamage` cho boss sau khi instantiate, nên `_damageAmount` trong `Boss.prefab` bị ghi đè bởi giá trị `WaveManager` tính ra.

## Cơ chế quan trọng cần nhớ

- **Sát thương lên người chơi:** `EnemyAttack` gây sát thương qua `OnCollisionStay2D`, chỉ bị giới hạn nhịp bởi thời gian bất tử của người chơi (`PlayerDamagedInvincibility`, nối vào `OnDamaged` của `HealthController`). Thời gian bất tử là chung cho cả người chơi, nên nhiều enemy chạm cùng lúc không tăng tốc độ mất máu.
- **Bất tử:** `InvincibilityController` quản lý cờ `IsInvincible`. Nhiều hiệu ứng bất tử có thể chồng nhau (sau đòn + vật phẩm), nên đặt cờ phải theo số hiệu ứng đang chạy, không theo từng coroutine.
- **Đếm enemy trong wave:** `WaveManager.aliveEnemies` chỉ đếm enemy đã spawn. Enemy chưa spawn nằm trong `_remainingToSpawn` của từng spawner. Muốn biết "còn bao nhiêu" thì cộng cả hai, và cộng boss nếu là wave boss mà boss chưa ra.
- **Wave boss:** boss chỉ spawn sau khi enemy thường đã chết hết. Máu và sát thương boss tính theo milestone trong `WaveManager`.
- **Đạn:** multishot không tốn thêm đạn (mỗi lần bắn trừ `_ammoPerShot`, không phụ thuộc số viên). Sát thương đạn hard-code trong `Bullets.cs`.
- **Hệ thống đạn:** có cơ chế cứu hộ khi hết đạn và tỉ lệ rơi đạn tăng khi đạn thấp (xem `CollectableSpawner`, `EnemyCollectableDrop`, và Editor script `SetupAmmoSystem`).

## Quy tắc khi thay đổi

1. **Không sửa tay YAML** của scene/prefab, không tạo `.meta` tay. Đổi giá trị serialize bằng Editor script (`SerializedObject`, `PrefabUtility`, `EditorSceneManager`, `AssetDatabase`).
2. **Editor script** đặt trong `Assets/Editor`, phải **idempotent** (chạy lại không đổi thêm, không tạo trùng), có cặp menu Apply và Revert, bảng hằng số ở đầu file, và đọc lại asset để xác nhận trước khi báo thành công. Nếu scene đang mở và chưa lưu thì không ghi đè thay đổi của người dùng.
3. **Kiểm tra API Editor có thật trên Unity 6000.3** trước khi dùng. `dotnet build` trên Assembly-CSharp không kiểm tra được code trong `Assets/Editor`, nên đọc lại cẩn thận từng lời gọi.
4. **Bước nào không làm được hoặc không chắc** thì ghi vào danh sách "việc người dùng làm tay", không đoán.
5. **Không đổi phạm vi.** Phát sinh việc ngoài kế hoạch đã duyệt thì dừng và hỏi.
6. Giữ phong cách code hiện có: field `[SerializeField] private`, tiền tố `_` cho field private (một số file cũ không có), null check trước khi dùng tham chiếu UI, dọn coroutine trong `OnDisable`.

## Quy trình mặc định cho mỗi yêu cầu thay đổi

**Giai đoạn 0 - chỉ đọc, lập kế hoạch, chờ duyệt.** Không tạo, sửa, xoá gì. Đọc các file liên quan và giá trị thật trong `Game.unity`/prefab, rồi trả kế hoạch đúng 6 mục và dừng:

1. Checklist việc cần làm (đánh số; hành động, file bị ảnh hưởng, mức rủi ro)
2. Bảng "trước → sau" cho mọi giá trị đổi (giá trị hiện tại phải đọc từ file thật)
3. Các file sẽ tạo/sửa, và scene/prefab được đổi bằng Editor script nào
4. Điều kiện tiên quyết đã kiểm tra và kết quả
5. Việc người dùng phải làm tay trong Unity, và chỗ chưa chắc
6. Câu hỏi cần người dùng quyết, mỗi câu kèm đề xuất

Kết thúc bằng đúng câu: "Chờ bạn duyệt. Trả lời OK để mình bắt đầu, hoặc nêu phần cần chỉnh."

**Giai đoạn 1 - thực hiện sau khi được duyệt.** Làm đúng kế hoạch. Báo cáo cuối gồm: file đã tạo/sửa, bảng "trước → sau" cuối cùng, các bước người dùng phải làm tay, điểm chưa kiểm chứng được. Nếu không xem được Unity Console thì nói thẳng là chưa kiểm tra.

## Chỉ số gameplay (đã đọc từ project, cần kiểm tra lại trước khi dựa vào)

Các số này có thể đã đổi sau các lần cân bằng. Đọc lại từ scene/prefab trước khi dùng.

- Người chơi: 100 máu, tốc độ 4, bắn mỗi 0.3s, đạn tốc độ 12, sát thương đạn 10, đạn tối đa 80.
- Enemy thường: 20 máu, 15 sát thương, tốc độ 3.4 (biến thiên ±25%).
- Strong Enemy: 40 máu, 30 sát thương, tốc độ 2.2.
- Boss: 500 máu, tốc độ 3, knockback resistance 0.9, cứ 5 wave có một lần; máu tăng 500 và sát thương tăng thêm mỗi milestone.
- Wave: wave 1 có 15 enemy thường, tăng theo `normalEnemyGrowthPercent` của scene.

## Hạng mục đã biết nhưng chưa làm

Dùng làm gợi ý khi người dùng hỏi "làm gì tiếp": địch có hành vi mới (bắn xa, lao tới), kỹ năng lướt (dash) cho người chơi, vũ khí khác (asset `2D_sci-fi_weapon` đã có sẵn blaster, flamethrower, grenade, laser, missile...), nâng cấp sát thương/tốc độ bắn, lưu high score (hiện chưa có), cho quái còn sót lại tự truy đuổi để wave không bị kẹt.
