using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ApplyCombatBalance
{
    // ============================================================
    // BẢNG HẰNG SỐ CÂN BẰNG CHIẾN ĐẤU (COMBAT BALANCE TABLE)
    // Chỉnh nhanh các giá trị cân bằng tại đây rồi chạy:
    // Tools > Apply Combat Balance (hoặc Revert Combat Balance)
    // ============================================================

    // 1. WaveManager (Assets/Scenes/Game.unity)
    public const float BossBaseDamage_New = 30f;
    public const float BossBaseDamage_Old = 10f; // 10 + (milestone - 1) * 10 == milestone * 10

    // 2. PlayerDamagedInvincibility (Assets/Scenes/Game.unity)
    public const float PlayerInvincibilityDuration_New = 0.6f;
    public const float PlayerInvincibilityDuration_Old = 2.0f;

    public const int PlayerNumberOfFlashes_New = 3;
    public const int PlayerNumberOfFlashes_Old = 8;

    // 3. Đối chiếu prefab Boss (Assets/Prefaps/Boss.prefab - chỉ đọc xác thực)
    public const float ExpectedBossPrefabDamage = 30f;

    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string BossPrefabPath = "Assets/Prefaps/Boss.prefab";

    [MenuItem("Tools/Apply Combat Balance")]
    public static void ApplyBalance()
    {
        ExecuteBalance(applyNew: true);
    }

    [MenuItem("Tools/Revert Combat Balance")]
    public static void RevertBalance()
    {
        ExecuteBalance(applyNew: false);
    }

    private static void ExecuteBalance(bool applyNew)
    {
        string modeLabel = applyNew ? "APPLY COMBAT BALANCE" : "REVERT COMBAT BALANCE";

        if (Application.isPlaying)
        {
            Debug.LogError($"[ApplyCombatBalance] BỎ QUA {modeLabel}: Không thể chạy khi đang ở Play Mode.");
            return;
        }

        if (!File.Exists(ScenePath) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogError($"[ApplyCombatBalance] BỎ QUA {modeLabel}: Không tìm thấy scene tại '{ScenePath}'.");
            return;
        }

        if (!TryPrepareTargetScene(out Scene targetScene, out string abortReason))
        {
            Debug.LogWarning($"[ApplyCombatBalance] ĐÃ HỦY {modeLabel}: {abortReason}");
            return;
        }

        float targetBossBaseDamage = applyNew ? BossBaseDamage_New : BossBaseDamage_Old;
        float targetInvincibilityDuration = applyNew ? PlayerInvincibilityDuration_New : PlayerInvincibilityDuration_Old;
        int targetNumberOfFlashes = applyNew ? PlayerNumberOfFlashes_New : PlayerNumberOfFlashes_Old;

        var report = new StringBuilder();
        report.AppendLine($"[ApplyCombatBalance] Kết quả {modeLabel}:");

        bool waveOk = ApplyWaveManagerSettings(targetScene, targetBossBaseDamage, report);
        bool playerOk = ApplyPlayerInvincibilitySettings(targetScene, targetInvincibilityDuration, targetNumberOfFlashes, report);

        if (!waveOk && !playerOk)
        {
            Debug.LogError(report.ToString());
            Debug.LogError($"[ApplyCombatBalance] THẤT BẠI {modeLabel}: Không có bước nào ghi được vào scene. Chưa lưu scene.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(targetScene);
        bool sceneSaved = EditorSceneManager.SaveScene(targetScene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (!sceneSaved || targetScene.isDirty)
        {
            Debug.LogError(report.ToString());
            Debug.LogError($"[ApplyCombatBalance] THẤT BẠI {modeLabel}: SaveScene không hoàn tất hoặc scene vẫn còn trạng thái chưa lưu (isDirty={targetScene.isDirty}).");
            return;
        }

        // Đọc lại từ scene/asset đã lưu để xác thực
        bool verified = VerifySavedAssets(
            targetScene,
            targetBossBaseDamage,
            targetInvincibilityDuration,
            targetNumberOfFlashes,
            report);

        if (waveOk && playerOk && verified)
        {
            Debug.Log($"<color=green><b>[ApplyCombatBalance] THÀNH CÔNG ({modeLabel}): Toàn bộ giá trị đã được lưu và đọc lại xác thực hợp lệ!</b></color>\n{report}");
        }
        else
        {
            Debug.LogError($"[ApplyCombatBalance] CHƯA HOÀN TẤT ({modeLabel}): Có bước bị bỏ qua hoặc đọc lại không khớp.\n{report}");
        }
    }

    private static bool TryPrepareTargetScene(out Scene targetScene, out string abortReason)
    {
        targetScene = SceneManager.GetSceneByPath(ScenePath);
        bool targetWasLoaded = targetScene.IsValid() && targetScene.isLoaded;
        bool hasDirtyOpenScene = HasAnyDirtyLoadedScene(out string dirtySceneList);

        if (hasDirtyOpenScene)
        {
            // Hỏi lưu thay đổi chưa lưu theo đúng luồng Unity (Save / Don't Save / Cancel).
            bool continueAfterPrompt = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            if (!continueAfterPrompt)
            {
                abortReason = $"Có thay đổi chưa lưu ({dirtySceneList}) và người dùng đã chọn Cancel.";
                return false;
            }

            // Nếu Game.unity đang mở nhưng vẫn dirty (người dùng chọn Don't Save),
            // tải lại bản sạch từ đĩa để không vô tình lưu nhầm các chỉnh sửa chưa lưu đó.
            if (targetWasLoaded)
            {
                targetScene = SceneManager.GetSceneByPath(ScenePath);
                if (targetScene.isDirty)
                {
                    targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                }
            }
        }

        if (!targetWasLoaded)
        {
            targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        if (!targetScene.IsValid() || !targetScene.isLoaded)
        {
            abortReason = $"Không thể mở scene '{ScenePath}'.";
            return false;
        }

        if (SceneManager.GetActiveScene() != targetScene)
        {
            SceneManager.SetActiveScene(targetScene);
        }

        abortReason = string.Empty;
        return true;
    }

    private static bool HasAnyDirtyLoadedScene(out string dirtySceneNames)
    {
        var sb = new StringBuilder();
        bool anyDirty = false;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
            {
                if (anyDirty) sb.Append(", ");
                sb.Append(string.IsNullOrEmpty(scene.path) ? scene.name : scene.path);
                anyDirty = true;
            }
        }

        dirtySceneNames = sb.ToString();
        return anyDirty;
    }

    private static bool ApplyWaveManagerSettings(Scene scene, float targetBossBaseDamage, StringBuilder report)
    {
        WaveManager waveManager = FindComponentInScene<WaveManager>(scene);
        if (waveManager == null)
        {
            report.AppendLine("[-] BỎ QUA WaveManager: Không tìm thấy component WaveManager trong Game.unity.");
            return false;
        }

        var so = new SerializedObject(waveManager);
        SerializedProperty bossBaseDamageProp = so.FindProperty("bossBaseDamage");
        if (bossBaseDamageProp == null)
        {
            report.AppendLine("[-] BỎ QUA WaveManager.bossBaseDamage: Không tìm thấy serialized property 'bossBaseDamage' (hãy kiểm tra WaveManager.cs đã compile không lỗi).");
            return false;
        }

        bossBaseDamageProp.floatValue = targetBossBaseDamage;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(waveManager);
        report.AppendLine($"[+] Đã ghi WaveManager.bossBaseDamage = {targetBossBaseDamage}");
        return true;
    }

    private static bool ApplyPlayerInvincibilitySettings(
        Scene scene,
        float targetDuration,
        int targetFlashes,
        StringBuilder report)
    {
        PlayerDamagedInvincibility playerInvincibility = FindPlayerInvincibilityInScene(scene);
        if (playerInvincibility == null)
        {
            report.AppendLine("[-] BỎ QUA PlayerDamagedInvincibility: Không tìm thấy trên Player trong Game.unity.");
            return false;
        }

        var so = new SerializedObject(playerInvincibility);
        SerializedProperty durationProp = so.FindProperty("_invincibilityDuration");
        SerializedProperty flashesProp = so.FindProperty("_numberOfFlashes");

        if (durationProp == null || flashesProp == null)
        {
            report.AppendLine("[-] BỎ QUA PlayerDamagedInvincibility: Thiếu serialized property '_invincibilityDuration' hoặc '_numberOfFlashes'.");
            return false;
        }

        durationProp.floatValue = targetDuration;
        flashesProp.intValue = targetFlashes;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(playerInvincibility);
        report.AppendLine($"[+] Đã ghi {playerInvincibility.gameObject.name}.PlayerDamagedInvincibility: _invincibilityDuration = {targetDuration}, _numberOfFlashes = {targetFlashes}");
        return true;
    }

    private static bool VerifySavedAssets(
        Scene scene,
        float expectedBossBaseDamage,
        float expectedDuration,
        int expectedFlashes,
        StringBuilder report)
    {
        bool ok = true;

        WaveManager waveManager = FindComponentInScene<WaveManager>(scene);
        if (waveManager == null)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI: Không tìm thấy WaveManager sau khi lưu.");
            ok = false;
        }
        else
        {
            var soWave = new SerializedObject(waveManager);
            soWave.Update();
            SerializedProperty prop = soWave.FindProperty("bossBaseDamage");
            if (prop == null || !Mathf.Approximately(prop.floatValue, expectedBossBaseDamage))
            {
                float actual = prop != null ? prop.floatValue : float.NaN;
                report.AppendLine($"[-] XÁC THỰC THẤT BẠI WaveManager.bossBaseDamage: đọc được {actual}, kỳ vọng {expectedBossBaseDamage}.");
                ok = false;
            }
            else
            {
                report.AppendLine($"[✓] Đọc lại WaveManager.bossBaseDamage = {prop.floatValue} (khớp {expectedBossBaseDamage})");
            }
        }

        PlayerDamagedInvincibility playerInvincibility = FindPlayerInvincibilityInScene(scene);
        if (playerInvincibility == null)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI: Không tìm thấy PlayerDamagedInvincibility sau khi lưu.");
            ok = false;
        }
        else
        {
            var soInv = new SerializedObject(playerInvincibility);
            soInv.Update();
            SerializedProperty durProp = soInv.FindProperty("_invincibilityDuration");
            SerializedProperty flashProp = soInv.FindProperty("_numberOfFlashes");

            bool durOk = durProp != null && Mathf.Approximately(durProp.floatValue, expectedDuration);
            bool flashOk = flashProp != null && flashProp.intValue == expectedFlashes;

            if (!durOk || !flashOk)
            {
                float actualDur = durProp != null ? durProp.floatValue : float.NaN;
                int actualFlashes = flashProp != null ? flashProp.intValue : -1;
                report.AppendLine($"[-] XÁC THỰC THẤT BẠI PlayerDamagedInvincibility: đọc được ({actualDur}, {actualFlashes}), kỳ vọng ({expectedDuration}, {expectedFlashes}).");
                ok = false;
            }
            else
            {
                report.AppendLine($"[✓] Đọc lại PlayerDamagedInvincibility: _invincibilityDuration = {durProp.floatValue} (khớp {expectedDuration}), _numberOfFlashes = {flashProp.intValue} (khớp {expectedFlashes})");
            }
        }

        // Đối chiếu Boss.prefab trên đĩa
        GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (bossPrefab == null)
        {
            report.AppendLine($"[-] BỎ QUA đối chiếu Boss.prefab: Không tải được '{BossPrefabPath}'.");
        }
        else
        {
            EnemyAttack bossAttack = bossPrefab.GetComponent<EnemyAttack>();
            if (bossAttack == null)
            {
                report.AppendLine("[-] BỎ QUA đối chiếu Boss.prefab: Không tìm thấy component EnemyAttack.");
            }
            else
            {
                var soBoss = new SerializedObject(bossAttack);
                soBoss.Update();
                SerializedProperty dmgProp = soBoss.FindProperty("_damageAmount");
                if (dmgProp == null)
                {
                    report.AppendLine("[-] BỎ QUA đối chiếu Boss.prefab: Không tìm thấy property '_damageAmount'.");
                }
                else if (Mathf.Approximately(dmgProp.floatValue, ExpectedBossPrefabDamage))
                {
                    report.AppendLine($"[✓] Đối chiếu Boss.prefab EnemyAttack._damageAmount = {dmgProp.floatValue}");
                }
                else
                {
                    report.AppendLine($"[!] CẢNH BÁO Boss.prefab EnemyAttack._damageAmount = {dmgProp.floatValue} (khác kỳ vọng {ExpectedBossPrefabDamage})");
                }
            }
        }

        return ok;
    }

    private static PlayerDamagedInvincibility FindPlayerInvincibilityInScene(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PlayerDamagedInvincibility candidate in root.GetComponentsInChildren<PlayerDamagedInvincibility>(includeInactive: true))
            {
                if (candidate.gameObject.CompareTag("Player"))
                {
                    return candidate;
                }
            }
        }

        return FindComponentInScene<PlayerDamagedInvincibility>(scene);
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T found = root.GetComponentInChildren<T>(includeInactive: true);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
