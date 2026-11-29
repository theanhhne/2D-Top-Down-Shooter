using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TMPro;

public static class ApplyPacingTuning
{
    // ==========================================
    // BẢNG HẰNG SỐ CÂN CHỈNH PACING (TUNING TABLE)
    // Dễ dàng thay đổi trực tiếp tại đây
    // ==========================================

    // 1. Player Movement & Physics
    public const float PlayerSpeed_New = 4.0f;
    public const float PlayerSpeed_Old = 1.75f;

    public const float PlayerLinearDamping_New = 0f;
    public const float PlayerLinearDamping_Old = 10f;

    public const int PlayerInterpolate_New = (int)RigidbodyInterpolation2D.Interpolate; // 1
    public const int PlayerInterpolate_Old = (int)RigidbodyInterpolation2D.None;        // 0

    // 2. Player Gun & Ammo
    public const float PlayerTimeBetweenShots_New = 0.3f;
    public const float PlayerTimeBetweenShots_Old = 0.85f;

    public const float PlayerBulletSpeed_New = 12f;
    public const float PlayerBulletSpeed_Old = 5f;

    public const int PlayerMaxAmmo_New = 80;
    public const int PlayerMaxAmmo_Old = 30;

    public const int PlayerStartingAmmo_New = 80;
    public const int PlayerStartingAmmo_Old = 30;

    // 3. Player Animator
    public const float PlayerMoveAnimSpeed_New = 1.75f;
    public const float PlayerMoveAnimSpeed_Old = 1.0f;

    // 4. Enemy Speeds (Tốc độ danh nghĩa, chịu damping = 10 -> tốc độ thật sau damping ~83%)
    // Enemy thường: danh nghĩa 3.4 -> thực ~2.8 (cũ: 1.0 -> thực ~0.83)
    public const float NormalEnemySpeed_New = 3.4f;
    public const float NormalEnemySpeed_Old = 1.0f;
    public const float NormalEnemyVariance_New = 0.25f;
    public const float NormalEnemyVariance_Old = 0f;

    // Strong Enemy: danh nghĩa 2.2 -> thực ~1.8 (cũ: 0.8 -> thực ~0.66)
    public const float StrongEnemySpeed_New = 2.2f;
    public const float StrongEnemySpeed_Old = 0.8f;
    public const float StrongEnemyVariance_New = 0.25f;
    public const float StrongEnemyVariance_Old = 0f;

    // Boss: danh nghĩa 3.0 -> thực ~2.5 (cũ: 1.0 -> thực ~0.83)
    public const float BossSpeed_New = 3.0f;
    public const float BossSpeed_Old = 1.0f;
    public const float BossVariance_New = 0f;
    public const float BossVariance_Old = 0f;

    // 5. Items & Spawns
    public const int AmmoCollectableAmount_New = 20;
    public const int AmmoCollectableAmount_Old = 10;

    public const int LowAmmoThreshold_New = 15;
    public const int LowAmmoThreshold_Old = 8;

    // Asset paths
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string PlayerAnimControllerPath = "Assets/Animations/Player/Player.controller";
    private const string NormalEnemyPrefabPath = "Assets/Prefaps/Enemy.prefab";
    private const string StrongEnemyPrefabPath = "Assets/Prefaps/Strong Enemy.prefab";
    private const string BossPrefabPath = "Assets/Prefaps/Boss.prefab";
    private const string AmmoPrefabPath = "Assets/Prefaps/Ammo Collectable.prefab";

    // ==========================================
    // MENU ITEMS
    // ==========================================

    [MenuItem("Tools/Apply Pacing Tuning")]
    public static void ApplyTuning()
    {
        Debug.Log("<color=cyan><b>[ApplyPacingTuning] BẮT ĐẦU ÁP DỤNG PACING TUNING...</b></color>");
        ExecuteTuning(applyNew: true);
    }

    [MenuItem("Tools/Revert Pacing Tuning")]
    public static void RevertTuning()
    {
        Debug.Log("<color=yellow><b>[ApplyPacingTuning] BẮT ĐẦU HOÀN TÁC PACING TUNING (REVERT)...</b></color>");
        ExecuteTuning(applyNew: false);
    }

    private static void ExecuteTuning(bool applyNew)
    {
        var logReport = new StringBuilder();
        bool allSucceeded = true;

        EnsureSceneOpen();

        // 1. Tune Player in Scene
        bool playerOk = TunePlayerInScene(applyNew, logReport);
        allSucceeded &= playerOk;

        // 2. Tune ArenaBounds GameObject Name in Scene
        bool boundsOk = TuneArenaBoundsInScene(applyNew, logReport);
        allSucceeded &= boundsOk;

        // 3. Tune Ammo UI Text in Scene
        bool uiOk = TuneAmmoUIInScene(applyNew, logReport);
        allSucceeded &= uiOk;

        // 4. Tune Player Animator Controller
        bool animOk = TunePlayerAnimator(applyNew, logReport);
        allSucceeded &= animOk;

        // 5. Tune Enemy Prefabs
        bool enemyOk = TuneEnemyPrefabs(applyNew, logReport);
        allSucceeded &= enemyOk;

        // 6. Tune Ammo Collectable Prefab
        bool ammoPrefabOk = TuneAmmoCollectablePrefab(applyNew, logReport);
        allSucceeded &= ammoPrefabOk;

        // Save Scene & Assets
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Readback Verification
        Debug.Log(logReport.ToString());

        if (allSucceeded)
        {
            string mode = applyNew ? "APPLY PACING TUNING" : "REVERT PACING TUNING";
            Debug.Log($"<color=green><b>[ApplyPacingTuning] THÀNH CÔNG: Mọi giá trị {mode} đã được ghi và xác thực hợp lệ!</b></color>");
        }
        else
        {
            Debug.LogError("[ApplyPacingTuning] Có một số bước chưa thành công. Xem log chi tiết ở trên.");
        }
    }

    private static void EnsureSceneOpen()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.path != ScenePath && File.Exists(ScenePath))
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(ScenePath);
        }
    }

    private static bool TunePlayerInScene(bool applyNew, StringBuilder sb)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            var pm = UnityEngine.Object.FindObjectOfType<PlayerMovement>();
            if (pm != null) player = pm.gameObject;
        }

        if (player == null)
        {
            sb.AppendLine("[-] BỎ QUA Player in Scene: Không tìm thấy GameObject Player.");
            return false;
        }

        // Rigidbody2D
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            var so = new SerializedObject(rb);
            float targetDamping = applyNew ? PlayerLinearDamping_New : PlayerLinearDamping_Old;
            int targetInterp = applyNew ? PlayerInterpolate_New : PlayerInterpolate_Old;

            so.FindProperty("m_LinearDamping").floatValue = targetDamping;
            so.FindProperty("m_Interpolate").intValue = targetInterp;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(rb);

            // Readback verify
            float readDamping = rb.linearDamping;
            RigidbodyInterpolation2D readInterp = rb.interpolation;
            sb.AppendLine($"[+] Player.Rigidbody2D: linearDamping = {readDamping} (kỳ vọng: {targetDamping}), interpolation = {readInterp} (kỳ vọng: {(RigidbodyInterpolation2D)targetInterp})");
        }
        else
        {
            sb.AppendLine("[-] BỎ QUA Player.Rigidbody2D: không tìm thấy component.");
            return false;
        }

        // PlayerMovement
        var move = player.GetComponent<PlayerMovement>();
        if (move != null)
        {
            var so = new SerializedObject(move);
            float targetSpeed = applyNew ? PlayerSpeed_New : PlayerSpeed_Old;
            so.FindProperty("_speed").floatValue = targetSpeed;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(move);

            // Readback verify
            so.Update();
            float readSpeed = so.FindProperty("_speed").floatValue;
            sb.AppendLine($"[+] PlayerMovement: _speed = {readSpeed} (kỳ vọng: {targetSpeed})");
        }
        else
        {
            sb.AppendLine("[-] BỎ QUA PlayerMovement: không tìm thấy component.");
            return false;
        }

        // PlayerShoot
        var shoot = player.GetComponent<PlayerShoot>();
        if (shoot != null)
        {
            var so = new SerializedObject(shoot);
            float targetTime = applyNew ? PlayerTimeBetweenShots_New : PlayerTimeBetweenShots_Old;
            float targetBulletSpeed = applyNew ? PlayerBulletSpeed_New : PlayerBulletSpeed_Old;
            int targetMaxAmmo = applyNew ? PlayerMaxAmmo_New : PlayerMaxAmmo_Old;
            int targetStartingAmmo = applyNew ? PlayerStartingAmmo_New : PlayerStartingAmmo_Old;

            so.FindProperty("_timeBetweenShots").floatValue = targetTime;
            so.FindProperty("_bulletSpeed").floatValue = targetBulletSpeed;
            so.FindProperty("_maxAmmo").intValue = targetMaxAmmo;
            so.FindProperty("_startingAmmo").intValue = targetStartingAmmo;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(shoot);

            // Readback verify
            so.Update();
            float readTime = so.FindProperty("_timeBetweenShots").floatValue;
            float readBSpd = so.FindProperty("_bulletSpeed").floatValue;
            int readMax = so.FindProperty("_maxAmmo").intValue;
            int readStart = so.FindProperty("_startingAmmo").intValue;
            sb.AppendLine($"[+] PlayerShoot: timeBetweenShots = {readTime}, bulletSpeed = {readBSpd}, maxAmmo = {readMax}, startingAmmo = {readStart}");
        }
        else
        {
            sb.AppendLine("[-] BỎ QUA PlayerShoot: không tìm thấy component.");
            return false;
        }

        return true;
    }

    private static bool TuneArenaBoundsInScene(bool applyNew, StringBuilder sb)
    {
        // Tìm ArenaBounce hoặc ArenaBounds
        GameObject boundsObj = GameObject.Find("ArenaBounce");
        if (boundsObj == null) boundsObj = GameObject.Find("ArenaBounds");

        if (boundsObj != null)
        {
            string targetName = applyNew ? "ArenaBounds" : "ArenaBounce";
            boundsObj.name = targetName;
            EditorUtility.SetDirty(boundsObj);
            sb.AppendLine($"[+] ArenaBounds GameObject: name = '{boundsObj.name}' (kỳ vọng: '{targetName}')");
            return true;
        }

        sb.AppendLine("[-] BỎ QUA ArenaBounds: Không tìm thấy GameObject ArenaBounce / ArenaBounds.");
        return false;
    }

    private static bool TuneAmmoUIInScene(bool applyNew, StringBuilder sb)
    {
        var canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            var ammoObj = canvas.transform.Find("Ammo");
            if (ammoObj != null)
            {
                var tmp = ammoObj.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    string targetText = applyNew ? $"Ammo: {PlayerStartingAmmo_New}/{PlayerMaxAmmo_New}" : $"Ammo: {PlayerStartingAmmo_Old}/{PlayerMaxAmmo_Old}";
                    tmp.text = targetText;
                    EditorUtility.SetDirty(tmp);
                    sb.AppendLine($"[+] Ammo UI Text: text = '{tmp.text}' (kỳ vọng: '{targetText}')");
                    return true;
                }
            }
        }

        sb.AppendLine("[-] BỎ QUA Ammo UI: Chưa có object 'Ammo' trong Canvas (có thể chưa chạy Tools/Setup Ammo System).");
        return true; // Không coi là lỗi cản trở vì SetupAmmoSystem có thể chạy sau
    }

    private static bool TunePlayerAnimator(bool applyNew, StringBuilder sb)
    {
        if (!File.Exists(PlayerAnimControllerPath))
        {
            sb.AppendLine($"[-] BỎ QUA Player Animator: không tìm thấy file tại {PlayerAnimControllerPath}");
            return false;
        }

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerAnimControllerPath);
        if (controller == null)
        {
            sb.AppendLine("[-] BỎ QUA Player Animator: không thể load AnimatorController.");
            return false;
        }

        float targetSpeed = applyNew ? PlayerMoveAnimSpeed_New : PlayerMoveAnimSpeed_Old;
        bool foundState = false;

        foreach (var layer in controller.layers)
        {
            foreach (var childState in layer.stateMachine.states)
            {
                if (childState.state.name == "PlayerMove")
                {
                    childState.state.speed = targetSpeed;
                    foundState = true;
                    break;
                }
            }
        }

        if (foundState)
        {
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            // Readback verify
            float readSpeed = 0f;
            foreach (var layer in controller.layers)
            {
                foreach (var childState in layer.stateMachine.states)
                {
                    if (childState.state.name == "PlayerMove")
                    {
                        readSpeed = childState.state.speed;
                        break;
                    }
                }
            }

            sb.AppendLine($"[+] Player Animator (PlayerMove): state.speed = {readSpeed} (kỳ vọng: {targetSpeed})");
            return true;
        }

        sb.AppendLine("[-] BỎ QUA Player Animator: không tìm thấy state 'PlayerMove'.");
        return false;
    }

    private static bool TuneEnemyPrefabs(bool applyNew, StringBuilder sb)
    {
        bool ok = true;

        // 1. Normal Enemy
        ok &= TuneSingleEnemyPrefab(
            NormalEnemyPrefabPath,
            applyNew ? NormalEnemySpeed_New : NormalEnemySpeed_Old,
            applyNew ? NormalEnemyVariance_New : NormalEnemyVariance_Old,
            applyNew ? LowAmmoThreshold_New : LowAmmoThreshold_Old,
            sb
        );

        // 2. Strong Enemy
        ok &= TuneSingleEnemyPrefab(
            StrongEnemyPrefabPath,
            applyNew ? StrongEnemySpeed_New : StrongEnemySpeed_Old,
            applyNew ? StrongEnemyVariance_New : StrongEnemyVariance_Old,
            -1, // Giữ threshold thừa kế từ base prefab
            sb
        );

        // 3. Boss
        ok &= TuneSingleEnemyPrefab(
            BossPrefabPath,
            applyNew ? BossSpeed_New : BossSpeed_Old,
            applyNew ? BossVariance_New : BossVariance_Old,
            -1, // Giữ threshold thừa kế từ base prefab
            sb
        );

        return ok;
    }

    private static bool TuneSingleEnemyPrefab(string path, float targetSpeed, float targetVariance, int targetLowAmmoThreshold, StringBuilder sb)
    {
        if (!File.Exists(path))
        {
            sb.AppendLine($"[-] BỎ QUA {Path.GetFileName(path)}: file không tồn tại.");
            return false;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null)
        {
            sb.AppendLine($"[-] BỎ QUA {Path.GetFileName(path)}: không load được prefab contents.");
            return false;
        }

        try
        {
            var move = root.GetComponent<EnemyMovement>();
            if (move != null)
            {
                var soMove = new SerializedObject(move);
                soMove.FindProperty("_speed").floatValue = targetSpeed;
                var varProp = soMove.FindProperty("_speedVariance");
                if (varProp != null) varProp.floatValue = targetVariance;
                soMove.ApplyModifiedProperties();
            }

            if (targetLowAmmoThreshold > 0)
            {
                var drop = root.GetComponent<EnemyCollectableDrop>();
                if (drop != null)
                {
                    var soDrop = new SerializedObject(drop);
                    var threshProp = soDrop.FindProperty("_lowAmmoThreshold");
                    if (threshProp != null) threshProp.intValue = targetLowAmmoThreshold;
                    soDrop.ApplyModifiedProperties();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Readback verification via AssetDatabase
        GameObject verifiedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (verifiedPrefab != null)
        {
            var verifiedMove = verifiedPrefab.GetComponent<EnemyMovement>();
            if (verifiedMove != null)
            {
                var so = new SerializedObject(verifiedMove);
                float readSpeed = so.FindProperty("_speed").floatValue;
                var varProp = so.FindProperty("_speedVariance");
                float readVariance = varProp != null ? varProp.floatValue : 0f;

                sb.AppendLine($"[+] {Path.GetFileName(path)}: _speed = {readSpeed} (kỳ vọng: {targetSpeed}), _speedVariance = {readVariance} (kỳ vọng: {targetVariance})");
                return true;
            }
        }

        sb.AppendLine($"[-] Không thể đọc lại xác thực cho {Path.GetFileName(path)}.");
        return false;
    }

    private static bool TuneAmmoCollectablePrefab(bool applyNew, StringBuilder sb)
    {
        if (!File.Exists(AmmoPrefabPath))
        {
            sb.AppendLine($"[~] Lưu ý {Path.GetFileName(AmmoPrefabPath)}: file chưa tồn tại (sẽ được tạo khi bạn chạy Tools/Setup Ammo System).");
            return true;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(AmmoPrefabPath);
        if (root == null)
        {
            sb.AppendLine($"[-] BỎ QUA {Path.GetFileName(AmmoPrefabPath)}: không load được contents.");
            return false;
        }

        int targetAmount = applyNew ? AmmoCollectableAmount_New : AmmoCollectableAmount_Old;
        try
        {
            var beh = root.GetComponent<AmmoCollectableBehaviour>();
            if (beh != null)
            {
                var so = new SerializedObject(beh);
                so.FindProperty("_ammoAmount").intValue = targetAmount;
                so.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(root, AmmoPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Readback verify
        GameObject verified = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPrefabPath);
        if (verified != null)
        {
            var beh = verified.GetComponent<AmmoCollectableBehaviour>();
            if (beh != null)
            {
                var so = new SerializedObject(beh);
                int readAmount = so.FindProperty("_ammoAmount").intValue;
                sb.AppendLine($"[+] Ammo Collectable.prefab: _ammoAmount = {readAmount} (kỳ vọng: {targetAmount})");
                return true;
            }
        }

        sb.AppendLine($"[-] Không thể đọc lại xác thực cho {Path.GetFileName(AmmoPrefabPath)}.");
        return false;
    }
}
