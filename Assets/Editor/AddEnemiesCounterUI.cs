using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AddEnemiesCounterUI
{
    // ============================================================
    // BẢNG HẰNG SỐ ENEMIES COUNTER UI (CONSTANTS TABLE)
    // Tools > Add Enemies Counter UI / Tools > Revert Enemies Counter UI
    // ============================================================
    public const string ScenePath = "Assets/Scenes/Game.unity";
    public const string WaveTextObjectName = "WaveText";
    public const string EnemiesTextObjectName = "EnemiesText";
    public const string DefaultEnemiesText = "ENEMIES: 0";

    public const float EnemiesFontSize = 30f;
    public const float EnemiesWidth = 320f;
    public const float EnemiesHeight = 50f;
    public const float EnemiesPosX = 103f;
    public const float EnemiesPosY = -106f;
    public const TextAlignmentOptions EnemiesAlignment = TextAlignmentOptions.TopLeft;
    public const TextWrappingModes EnemiesWrappingMode = TextWrappingModes.NoWrap;

    [MenuItem("Tools/Add Enemies Counter UI")]
    public static void Apply()
    {
        Execute(apply: true);
    }

    [MenuItem("Tools/Revert Enemies Counter UI")]
    public static void Revert()
    {
        Execute(apply: false);
    }

    private static void Execute(bool apply)
    {
        string modeLabel = apply ? "ADD ENEMIES COUNTER UI" : "REVERT ENEMIES COUNTER UI";

        if (Application.isPlaying)
        {
            Debug.LogError($"[AddEnemiesCounterUI] BỎ QUA {modeLabel}: Không thể chạy khi đang ở Play Mode.");
            return;
        }

        if (!File.Exists(ScenePath) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogError($"[AddEnemiesCounterUI] BỎ QUA {modeLabel}: Không tìm thấy scene tại '{ScenePath}'.");
            return;
        }

        if (!TryPrepareTargetScene(out Scene targetScene, out string abortReason))
        {
            Debug.LogError($"[AddEnemiesCounterUI] ĐÃ HỦY {modeLabel}: {abortReason}");
            return;
        }

        var report = new StringBuilder();
        report.AppendLine($"[AddEnemiesCounterUI] Kết quả {modeLabel}:");

        bool modified;
        bool ok = apply
            ? ApplyToScene(targetScene, report, out modified)
            : RevertFromScene(targetScene, report, out modified);

        if (!ok)
        {
            Debug.LogError(report.ToString());
            Debug.LogError($"[AddEnemiesCounterUI] THẤT BẠI {modeLabel}: Chưa lưu scene.");
            return;
        }

        if (modified)
        {
            EditorSceneManager.MarkSceneDirty(targetScene);
            bool sceneSaved = EditorSceneManager.SaveScene(targetScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!sceneSaved || targetScene.isDirty)
            {
                Debug.LogError(report.ToString());
                Debug.LogError($"[AddEnemiesCounterUI] THẤT BẠI {modeLabel}: SaveScene không hoàn tất hoặc scene vẫn còn dirty (isDirty={targetScene.isDirty}).");
                return;
            }
        }
        else
        {
            report.AppendLine("[=] Không có thay đổi nào cần ghi thêm (idempotent).");
        }

        // Mở lại scene từ đĩa để đọc lại và xác nhận giá trị đã lưu thật sự.
        Scene reloadedScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!reloadedScene.IsValid() || !reloadedScene.isLoaded)
        {
            Debug.LogError($"[AddEnemiesCounterUI] XÁC THỰC THẤT BẠI ({modeLabel}): Không mở lại được scene '{ScenePath}'.\n{report}");
            return;
        }

        bool verified = apply
            ? VerifyAppliedScene(reloadedScene, report)
            : VerifyRevertedScene(reloadedScene, report);

        if (verified)
        {
            Debug.Log($"<color=green><b>[AddEnemiesCounterUI] THÀNH CÔNG ({modeLabel}): Đã lưu và đọc lại scene xác nhận hợp lệ!</b></color>\n{report}");
        }
        else
        {
            Debug.LogError($"[AddEnemiesCounterUI] XÁC THỰC THẤT BẠI ({modeLabel}):\n{report}");
        }
    }

    private static bool TryPrepareTargetScene(out Scene targetScene, out string abortReason)
    {
        targetScene = SceneManager.GetSceneByPath(ScenePath);
        bool targetWasLoaded = targetScene.IsValid() && targetScene.isLoaded;

        // Không bao giờ ghi đè hoặc bỏ qua thay đổi chưa lưu trong Game.unity hay scene đang mở khác.
        if (HasAnyDirtyLoadedScene(out string dirtySceneList))
        {
            abortReason = $"Scene đang mở có thay đổi chưa lưu ({dirtySceneList}). Vui lòng lưu hoặc hoàn tác thay đổi trước khi chạy để không bị ghi đè.";
            return false;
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

    private static bool ApplyToScene(Scene scene, StringBuilder report, out bool modified)
    {
        modified = false;

        if (!TryLocateWaveUIAndText(scene, out WaveUI waveUI, out TMP_Text waveTMP, out RectTransform waveRect, report))
        {
            return false;
        }

        Transform parentTransform = waveTMP.transform.parent;
        if (parentTransform == null)
        {
            report.AppendLine("[-] THẤT BẠI: WaveText không có parent Canvas.");
            return false;
        }

        Transform existing = parentTransform.Find(EnemiesTextObjectName);
        GameObject enemiesObj;
        if (existing != null)
        {
            enemiesObj = existing.gameObject;
            report.AppendLine($"[=] Đã tìm thấy '{EnemiesTextObjectName}' sẵn có, tiến hành đồng bộ.");
        }
        else
        {
            enemiesObj = new GameObject(EnemiesTextObjectName, typeof(RectTransform));
            enemiesObj.transform.SetParent(parentTransform, false);
            modified = true;
            report.AppendLine($"[+] Đã tạo mới '{EnemiesTextObjectName}' dưới '{parentTransform.name}'.");
        }

        if (enemiesObj.layer != waveTMP.gameObject.layer)
        {
            enemiesObj.layer = waveTMP.gameObject.layer;
            modified = true;
        }

        if (!enemiesObj.activeSelf)
        {
            enemiesObj.SetActive(true);
            modified = true;
        }

        int waveIndex = waveRect.GetSiblingIndex();
        int currentIndex = enemiesObj.transform.GetSiblingIndex();
        int desiredIndex = currentIndex < waveIndex ? waveIndex : waveIndex + 1;
        if (currentIndex != desiredIndex)
        {
            enemiesObj.transform.SetSiblingIndex(desiredIndex);
            modified = true;
        }

        TextMeshProUGUI enemiesTMP = enemiesObj.GetComponent<TextMeshProUGUI>();
        if (enemiesTMP == null)
        {
            enemiesTMP = enemiesObj.AddComponent<TextMeshProUGUI>();
            modified = true;
        }

        if (SyncTMPStyle(enemiesTMP, waveTMP))
        {
            modified = true;
        }

        RectTransform enemiesRect = enemiesObj.GetComponent<RectTransform>();
        if (enemiesRect == null)
        {
            enemiesRect = enemiesObj.AddComponent<RectTransform>();
            modified = true;
        }

        if (SyncRectTransform(enemiesRect, waveRect))
        {
            modified = true;
        }

        var soWaveUI = new SerializedObject(waveUI);
        SerializedProperty enemiesProp = soWaveUI.FindProperty("enemiesText");
        if (enemiesProp == null)
        {
            report.AppendLine("[-] THẤT BẠI: Không tìm thấy serialized property 'enemiesText' trên WaveUI (hãy kiểm tra WaveUI.cs đã compile không lỗi).");
            return false;
        }

        if (enemiesProp.objectReferenceValue != enemiesTMP)
        {
            enemiesProp.objectReferenceValue = enemiesTMP;
            soWaveUI.ApplyModifiedProperties();
            EditorUtility.SetDirty(waveUI);
            modified = true;
            report.AppendLine($"[+] Đã gán WaveUI.enemiesText -> {EnemiesTextObjectName}.");
        }

        if (modified)
        {
            EditorUtility.SetDirty(enemiesObj);
        }

        return true;
    }

    private static bool SyncTMPStyle(TextMeshProUGUI target, TMP_Text source)
    {
        bool changed = false;

        if (target.font != source.font)
        {
            target.font = source.font;
            changed = true;
        }

        if (target.fontSharedMaterial != source.fontSharedMaterial)
        {
            target.fontSharedMaterial = source.fontSharedMaterial;
            changed = true;
        }

        if (target.fontStyle != source.fontStyle)
        {
            target.fontStyle = source.fontStyle;
            changed = true;
        }

        if (target.color != source.color)
        {
            target.color = source.color;
            changed = true;
        }

        if (target.raycastTarget != source.raycastTarget)
        {
            target.raycastTarget = source.raycastTarget;
            changed = true;
        }

        if (target.margin != source.margin)
        {
            target.margin = source.margin;
            changed = true;
        }

        if (!Mathf.Approximately(target.fontSize, EnemiesFontSize))
        {
            target.fontSize = EnemiesFontSize;
            changed = true;
        }

        if (target.alignment != EnemiesAlignment)
        {
            target.alignment = EnemiesAlignment;
            changed = true;
        }

        if (target.textWrappingMode != EnemiesWrappingMode)
        {
            target.textWrappingMode = EnemiesWrappingMode;
            changed = true;
        }

        if (target.text != DefaultEnemiesText)
        {
            target.text = DefaultEnemiesText;
            changed = true;
        }

        return changed;
    }

    private static bool SyncRectTransform(RectTransform target, RectTransform source)
    {
        bool changed = false;
        var targetSize = new Vector2(EnemiesWidth, EnemiesHeight);
        var targetPos = new Vector2(EnemiesPosX, EnemiesPosY);

        if (target.anchorMin != source.anchorMin)
        {
            target.anchorMin = source.anchorMin;
            changed = true;
        }

        if (target.anchorMax != source.anchorMax)
        {
            target.anchorMax = source.anchorMax;
            changed = true;
        }

        if (target.pivot != source.pivot)
        {
            target.pivot = source.pivot;
            changed = true;
        }

        if (target.sizeDelta != targetSize)
        {
            target.sizeDelta = targetSize;
            changed = true;
        }

        if (target.anchoredPosition != targetPos)
        {
            target.anchoredPosition = targetPos;
            changed = true;
        }

        if (target.localScale != Vector3.one)
        {
            target.localScale = Vector3.one;
            changed = true;
        }

        if (target.localRotation != Quaternion.identity)
        {
            target.localRotation = Quaternion.identity;
            changed = true;
        }

        return changed;
    }

    private static bool RevertFromScene(Scene scene, StringBuilder report, out bool modified)
    {
        modified = false;

        WaveUI waveUI = FindComponentInScene<WaveUI>(scene);
        if (waveUI == null)
        {
            report.AppendLine("[-] THẤT BẠI: Không tìm thấy WaveUI trong scene.");
            return false;
        }

        var soWaveUI = new SerializedObject(waveUI);
        SerializedProperty enemiesProp = soWaveUI.FindProperty("enemiesText");
        if (enemiesProp != null && enemiesProp.objectReferenceValue != null)
        {
            enemiesProp.objectReferenceValue = null;
            soWaveUI.ApplyModifiedProperties();
            EditorUtility.SetDirty(waveUI);
            modified = true;
            report.AppendLine("[+] Đã gỡ tham chiếu WaveUI.enemiesText.");
        }

        GameObject enemiesObj = FindEnemiesTextObject(scene, waveUI);
        if (enemiesObj != null)
        {
            UnityEngine.Object.DestroyImmediate(enemiesObj);
            modified = true;
            report.AppendLine($"[+] Đã xóa GameObject '{EnemiesTextObjectName}'.");
        }

        return true;
    }

    private static bool VerifyAppliedScene(Scene scene, StringBuilder report)
    {
        if (!TryLocateWaveUIAndText(scene, out WaveUI waveUI, out TMP_Text waveTMP, out RectTransform waveRect, report))
        {
            return false;
        }

        Transform parentTransform = waveTMP.transform.parent;
        Transform enemiesTransform = parentTransform != null ? parentTransform.Find(EnemiesTextObjectName) : null;
        if (enemiesTransform == null)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: Không tìm thấy '{EnemiesTextObjectName}' sau khi đọc lại scene.");
            return false;
        }

        TextMeshProUGUI enemiesTMP = enemiesTransform.GetComponent<TextMeshProUGUI>();
        RectTransform enemiesRect = enemiesTransform.GetComponent<RectTransform>();
        if (enemiesTMP == null || enemiesRect == null)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: '{EnemiesTextObjectName}' thiếu TextMeshProUGUI hoặc RectTransform.");
            return false;
        }

        bool ok = true;

        int expectedSiblingIndex = waveRect.GetSiblingIndex() + 1;
        if (enemiesTransform.GetSiblingIndex() != expectedSiblingIndex)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI SiblingIndex: đọc được {enemiesTransform.GetSiblingIndex()}, kỳ vọng {expectedSiblingIndex}.");
            ok = false;
        }

        if (enemiesTMP.font != waveTMP.font || enemiesTMP.fontSharedMaterial != waveTMP.fontSharedMaterial)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI Font/Material: không khớp WaveText.");
            ok = false;
        }

        if (!Mathf.Approximately(enemiesTMP.fontSize, EnemiesFontSize))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI fontSize: đọc được {enemiesTMP.fontSize}, kỳ vọng {EnemiesFontSize}.");
            ok = false;
        }

        if (enemiesTMP.fontStyle != waveTMP.fontStyle || enemiesTMP.color != waveTMP.color)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI fontStyle/color: không khớp WaveText.");
            ok = false;
        }

        if (enemiesTMP.alignment != EnemiesAlignment || enemiesTMP.textWrappingMode != EnemiesWrappingMode)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI alignment/wrapping: đọc được ({enemiesTMP.alignment}, {enemiesTMP.textWrappingMode}).");
            ok = false;
        }

        if (enemiesTMP.text != DefaultEnemiesText)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI text: đọc được '{enemiesTMP.text}', kỳ vọng '{DefaultEnemiesText}'.");
            ok = false;
        }

        if (enemiesRect.anchorMin != waveRect.anchorMin ||
            enemiesRect.anchorMax != waveRect.anchorMax ||
            enemiesRect.pivot != waveRect.pivot)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI anchor/pivot: không khớp WaveText.");
            ok = false;
        }

        if (!Mathf.Approximately(enemiesRect.sizeDelta.x, EnemiesWidth) ||
            !Mathf.Approximately(enemiesRect.sizeDelta.y, EnemiesHeight) ||
            !Mathf.Approximately(enemiesRect.anchoredPosition.x, EnemiesPosX) ||
            !Mathf.Approximately(enemiesRect.anchoredPosition.y, EnemiesPosY))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI RectTransform: sizeDelta={enemiesRect.sizeDelta}, anchoredPosition={enemiesRect.anchoredPosition}.");
            ok = false;
        }

        var soWaveUI = new SerializedObject(waveUI);
        soWaveUI.Update();
        SerializedProperty enemiesProp = soWaveUI.FindProperty("enemiesText");
        if (enemiesProp == null || enemiesProp.objectReferenceValue != enemiesTMP)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI WaveUI.enemiesText: chưa được gán đúng tới EnemiesText.");
            ok = false;
        }

        if (!File.ReadAllText(ScenePath).Contains($"m_Name: {EnemiesTextObjectName}"))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI trên đĩa: File '{ScenePath}' chưa chứa '{EnemiesTextObjectName}'.");
            ok = false;
        }

        if (ok)
        {
            report.AppendLine($"[✓] Đọc lại '{EnemiesTextObjectName}': pos={enemiesRect.anchoredPosition}, size={enemiesRect.sizeDelta}, font={enemiesTMP.font?.name}, fontSize={enemiesTMP.fontSize}, alignment={enemiesTMP.alignment}, wrap={enemiesTMP.textWrappingMode}, text='{enemiesTMP.text}', WaveUI.enemiesText đã gán.");
        }

        return ok;
    }

    private static bool VerifyRevertedScene(Scene scene, StringBuilder report)
    {
        WaveUI waveUI = FindComponentInScene<WaveUI>(scene);
        if (waveUI == null)
        {
            report.AppendLine("[-] XÁC THỰC REVERT THẤT BẠI: Không tìm thấy WaveUI.");
            return false;
        }

        bool ok = true;

        var soWaveUI = new SerializedObject(waveUI);
        soWaveUI.Update();
        SerializedProperty enemiesProp = soWaveUI.FindProperty("enemiesText");
        if (enemiesProp != null && enemiesProp.objectReferenceValue != null)
        {
            report.AppendLine("[-] XÁC THỰC REVERT THẤT BẠI: WaveUI.enemiesText vẫn còn khác null.");
            ok = false;
        }

        if (FindEnemiesTextObject(scene, waveUI) != null)
        {
            report.AppendLine($"[-] XÁC THỰC REVERT THẤT BẠI: GameObject '{EnemiesTextObjectName}' vẫn tồn tại.");
            ok = false;
        }

        if (File.ReadAllText(ScenePath).Contains($"m_Name: {EnemiesTextObjectName}"))
        {
            report.AppendLine($"[-] XÁC THỰC REVERT THẤT BẠI trên đĩa: File '{ScenePath}' vẫn còn '{EnemiesTextObjectName}'.");
            ok = false;
        }

        if (ok)
        {
            report.AppendLine($"[✓] Đọc lại sau Revert: '{EnemiesTextObjectName}' đã bị xóa và WaveUI.enemiesText = null.");
        }

        return ok;
    }

    private static bool TryLocateWaveUIAndText(
        Scene scene,
        out WaveUI waveUI,
        out TMP_Text waveTMP,
        out RectTransform waveRect,
        StringBuilder report)
    {
        waveUI = FindComponentInScene<WaveUI>(scene);
        waveTMP = null;
        waveRect = null;

        if (waveUI == null)
        {
            report.AppendLine("[-] THẤT BẠI: Không tìm thấy component WaveUI trong Game.unity.");
            return false;
        }

        var soWaveUI = new SerializedObject(waveUI);
        SerializedProperty waveTextProp = soWaveUI.FindProperty("waveText");
        if (waveTextProp != null)
        {
            waveTMP = waveTextProp.objectReferenceValue as TMP_Text;
        }

        if (waveTMP == null)
        {
            Canvas canvas = FindComponentInScene<Canvas>(scene);
            if (canvas != null)
            {
                Transform waveTransform = canvas.transform.Find(WaveTextObjectName);
                if (waveTransform != null)
                {
                    waveTMP = waveTransform.GetComponent<TMP_Text>();
                }
            }
        }

        if (waveTMP == null)
        {
            report.AppendLine($"[-] THẤT BẠI: Không tìm thấy '{WaveTextObjectName}' từ WaveUI.waveText hoặc dưới Canvas.");
            return false;
        }

        waveRect = waveTMP.GetComponent<RectTransform>();
        if (waveRect == null)
        {
            report.AppendLine($"[-] THẤT BẠI: '{WaveTextObjectName}' không có RectTransform.");
            return false;
        }

        return true;
    }

    private static GameObject FindEnemiesTextObject(Scene scene, WaveUI waveUI)
    {
        if (waveUI != null)
        {
            Transform direct = waveUI.transform.Find(EnemiesTextObjectName);
            if (direct != null)
            {
                return direct.gameObject;
            }
        }

        Canvas canvas = FindComponentInScene<Canvas>(scene);
        if (canvas != null)
        {
            Transform underCanvas = canvas.transform.Find(EnemiesTextObjectName);
            if (underCanvas != null)
            {
                return underCanvas.gameObject;
            }
        }

        return null;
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
