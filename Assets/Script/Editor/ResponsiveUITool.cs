// Đặt file này trong Assets/Editor/
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ResponsiveUITool
{
    [MenuItem("Tools/Responsive UI/1. Sửa Canvas Scaler (scene đang mở)")]
    static void FixCanvasScalers()
    {
        int count = 0;
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);

            Undo.RecordObject(scaler, "Fix Canvas Scaler");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Save(scaler);
            count++;
            Debug.Log($"Đã sửa Canvas: {canvas.name}", canvas);
        }
        Debug.Log($"Xong: {count} Canvas.");
    }

    [MenuItem("Tools/Responsive UI/2. Neo anchor cho object đang chọn")]
    static void AnchorSelected()
    {
        Canvas.ForceUpdateCanvases();
        foreach (var go in Selection.gameObjects)
        {
            var rt = go.transform as RectTransform;
            var parent = go.transform.parent as RectTransform;
            if (rt == null || parent == null) continue;

            // Bỏ qua object đang stretch (nền tối, panel full màn hình)
            if (rt.anchorMin != rt.anchorMax)
            {
                Debug.Log($"Bỏ qua (đang stretch): {go.name}", go);
                continue;
            }
            // Bỏ qua object do Layout Group điều khiển
            if (parent.GetComponent<LayoutGroup>() != null)
            {
                Debug.Log($"Bỏ qua (nằm trong Layout Group): {go.name}", go);
                continue;
            }

            Vector2 center = parent.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
            var anchor = new Vector2(
                Pick((center.x - parent.rect.xMin) / parent.rect.width),
                Pick((center.y - parent.rect.yMin) / parent.rect.height));

            Vector3 position = rt.position;
            Vector2 size = rt.rect.size;

            Undo.RecordObject(rt, "Auto Anchor");
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.position = position;

            Save(rt);
            Debug.Log($"{go.name}: anchor = {anchor}", go);
        }
    }

    // Chia màn hình làm 3 phần: trái/dưới, giữa, phải/trên
    static float Pick(float t) => t < 0.33f ? 0f : t > 0.67f ? 1f : 0.5f;

    static void Save(Component c)
    {
        PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
    }
}
