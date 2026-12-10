using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Thêm màn Settings vào scene "Main Menu":
///  - Nhân bản MusicSlider + SFXSlider (đã có VolumeSlider) cùng khung / nền / nút từ PausePanel trong scene Game.
///  - Thêm nút SETTINGS vào Menu Panel (nhân bản từ nút Upgrade) và nút BACK trong panel.
/// Chạy lại được nhiều lần (hỏi trước khi dựng lại).
/// Menu: Tools/UI/Add Settings To Main Menu
public static class BuildSettingsPanel
{
    private const string MenuScenePath = "Assets/Scenes/Main Menu.unity";
    private const string GameScenePath = "Assets/Scenes/Game.unity";

    private const string PanelName = "Settings Panel";
    private const string ButtonName = "Settings Button";

    [MenuItem("Tools/UI/Add Settings To Main Menu")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene menu = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        Scene game = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);

        try
        {
            BuildInto(menu, game);
        }
        finally
        {
            // Game chỉ để đọc, không sửa gì nên đóng không cần lưu
            EditorSceneManager.CloseScene(game, true);
            SceneManager.SetActiveScene(menu);
        }
    }

    private static void BuildInto(Scene menu, Scene game)
    {
        // ---------- Tìm nguồn trong scene Game ----------
        Transform gameCanvas = FindRoot(game, "Canvas");
        Transform pause = gameCanvas != null ? gameCanvas.Find("PausePanel") : null;

        Transform dimSrc    = Sub(pause, "BackGround");
        Transform frameSrc  = Sub(pause, "ActionPanel/BackGround");
        Transform titleSrc  = Sub(pause, "ActionPanel/Text (TMP)");
        Transform buttonSrc = Sub(pause, "ActionPanel/Resume");
        Transform musicSrc  = Sub(pause, "MusicSlider");
        Transform sfxSrc    = Sub(pause, "SFXSlider");

        if (dimSrc == null || frameSrc == null || titleSrc == null ||
            buttonSrc == null || musicSrc == null || sfxSrc == null)
        {
            EditorUtility.DisplayDialog("Settings",
                "Không tìm thấy đủ object trong Game > Canvas > PausePanel " +
                "(BackGround, ActionPanel/BackGround, ActionPanel/Text (TMP), ActionPanel/Resume, MusicSlider, SFXSlider).\n" +
                "Có thể bạn đã đổi tên chúng.", "OK");
            return;
        }

        // ---------- Tìm đích trong scene Main Menu ----------
        Transform canvas = FindRoot(menu, "Canvas");
        Transform menuPanel = canvas != null ? canvas.Find("Menu Panel") : null;
        Transform upgradeBtn = menuPanel != null ? menuPanel.Find("Upgrade Button") : null;
        Transform exitBtn = menuPanel != null ? menuPanel.Find("Exit Button") : null;

        if (canvas == null || menuPanel == null || upgradeBtn == null || exitBtn == null)
        {
            EditorUtility.DisplayDialog("Settings",
                "Không tìm thấy Canvas > Menu Panel > Upgrade Button / Exit Button trong scene Main Menu.", "OK");
            return;
        }

        // ---------- Dọn bản cũ nếu có ----------
        Transform oldPanel = canvas.Find(PanelName);
        Transform oldButton = menuPanel.Find(ButtonName);
        bool rebuilding = oldPanel != null || oldButton != null;

        if (rebuilding)
        {
            if (!EditorUtility.DisplayDialog("Settings",
                    "Settings đã có trong Main Menu. Dựng lại sẽ xoá và tạo mới.", "Dựng lại", "Hủy"))
                return;
        }

        Vector2 settingsBtnPos = Vector2.zero;
        bool haveOldBtnPos = false;
        if (oldButton != null)
        {
            settingsBtnPos = ((RectTransform)oldButton).anchoredPosition;
            haveOldBtnPos = true;
            Object.DestroyImmediate(oldButton.gameObject);
        }
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

        // ---------- Settings Panel ----------
        GameObject panelGo = new GameObject(PanelName, typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(panelGo, menu);
        panelGo.layer = canvas.gameObject.layer;
        RectTransform panelRt = (RectTransform)panelGo.transform;
        panelRt.SetParent(canvas, false);
        Stretch(panelRt);
        panelRt.SetAsLastSibling(); // vẽ trên cùng

        // Nền tối (chặn click xuống dưới)
        GameObject dim = Clone(dimSrc, panelRt, "Dim");
        Stretch((RectTransform)dim.transform);

        // Khung
        GameObject frame = Clone(frameSrc, panelRt, "Frame");
        Place(frame, new Vector2(0f, 0f), new Vector2(452.472f, 500f));

        // Tiêu đề
        GameObject title = Clone(titleSrc, panelRt, "Title");
        Place(title, new Vector2(-23f, 188f), new Vector2(380f, 50f));
        TMP_Text titleText = title.GetComponent<TMP_Text>();
        if (titleText != null) titleText.text = "SETTINGS";

        // Slider (nhân bản nguyên vẹn, gồm VolumeSlider + icon + preview sound)
        GameObject music = Clone(musicSrc, panelRt, "MusicSlider");
        GameObject sfx = Clone(sfxSrc, panelRt, "SFXSlider");
        MoveOnly(music, new Vector2(24.45f, 62f));
        MoveOnly(sfx, new Vector2(24.45f, -10.6f));

        // Nút Back (nhân bản từ nút Resume)
        GameObject back = Clone(buttonSrc, panelRt, "Back Button");
        Place(back, new Vector2(0f, -120f), new Vector2(370f, 70f));
        TMP_Text backText = back.GetComponentInChildren<TMP_Text>(true);
        if (backText != null) backText.text = "BACK";
        Button backButton = back.GetComponent<Button>();
        ClearOnClick(backButton);

        // ---------- Controller ----------
        SettingsMenu controller = canvas.GetComponent<SettingsMenu>();
        if (controller == null) controller = canvas.gameObject.AddComponent<SettingsMenu>();

        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("settingsPanel").objectReferenceValue = panelGo;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddVoidPersistentListener(backButton.onClick, controller.Close);

        // ---------- Nút SETTINGS trong Menu Panel ----------
        RectTransform upgradeRt = (RectTransform)upgradeBtn;
        RectTransform exitRt = (RectTransform)exitBtn;

        GameObject settingsBtn = Clone(upgradeBtn, menuPanel, ButtonName);
        RectTransform settingsRt = (RectTransform)settingsBtn.transform;

        if (haveOldBtnPos)
        {
            settingsRt.anchoredPosition = settingsBtnPos;
        }
        else
        {
            // Chèn giữa Upgrade và Exit: Settings vào chỗ của Exit, Exit dời xuống một nấc
            float step = exitRt.anchoredPosition.y - upgradeRt.anchoredPosition.y;
            settingsRt.anchoredPosition = exitRt.anchoredPosition;
            exitRt.anchoredPosition = exitRt.anchoredPosition + new Vector2(0f, step);
        }
        settingsRt.SetSiblingIndex(upgradeRt.GetSiblingIndex() + 1);

        TMP_Text settingsText = settingsBtn.GetComponentInChildren<TMP_Text>(true);
        if (settingsText != null)
        {
            settingsText.text = "SETTINGS";
            settingsText.gameObject.name = "SETTINGS";
        }

        Button settingsButton = settingsBtn.GetComponent<Button>();
        ClearOnClick(settingsButton); // bỏ liên kết cũ tới MainMenu.OpenUpgrade
        UnityEventTools.AddVoidPersistentListener(settingsButton.onClick, controller.Open);

        // Panel ẩn sẵn (SettingsMenu cũng tự ẩn ở Awake)
        panelGo.SetActive(false);

        // ---------- Lưu ----------
        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        Selection.activeGameObject = panelGo;

        Debug.Log("[BuildSettingsPanel] Đã thêm Settings vào Main Menu.");
    }

    // ===================== Helpers =====================

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go.transform;
        return null;
    }

    private static Transform Sub(Transform parent, string path)
    {
        return parent != null ? parent.Find(path) : null;
    }

    /// Nhân bản object (kể cả từ scene khác) rồi đặt vào parent của scene đích.
    private static GameObject Clone(Transform source, Transform parent, string name)
    {
        GameObject c = Object.Instantiate(source.gameObject);
        SceneManager.MoveGameObjectToScene(c, parent.gameObject.scene);
        c.name = name;
        c.transform.SetParent(parent, false);
        c.SetActive(true);
        return c;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void Place(GameObject go, Vector2 pos, Vector2 size)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }

    private static void MoveOnly(GameObject go, Vector2 pos)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.localScale = Vector3.one;
    }

    /// Xoá các OnClick có sẵn (bản nhân bản còn trỏ tới PauseMenu bên scene Game / MainMenu.OpenUpgrade).
    private static void ClearOnClick(Button button)
    {
        SerializedObject so = new SerializedObject(button);
        SerializedProperty calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
        if (calls != null) calls.ClearArray();
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}