using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Dựng pop-up BOOSTER (Health / Invincible / Ammo) vào Canvas của scene Game và nối sẵn BoosterPopupUI.
/// Cùng phong cách với bảng Game Over (pixel UI pack + font Press Start 2P, Canvas 1920x1080).
/// Chạy lại được nhiều lần (xoá bản cũ rồi dựng lại).
/// Menu: Tools/UI/Build Booster Popup, Remove Booster Popup, Reset Booster Popup Seen
public static class BuildBoosterPopup
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string PackDir = "Assets/Sprites/ui_sprites_pixel/";
    private const string X4 = PackDir + "4x/";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular SDF.asset";
    private const string RootName = "BoosterPopup";

    private static readonly Color Cream = new Color32(0xFF, 0xF4, 0xE6, 255);
    private static readonly Color Muted = new Color32(0xB9, 0xA5, 0x8F, 255);
    private static readonly Color Yellow = new Color32(0xF5, 0xD9, 0x0A, 255);
    private static readonly Color BadgeText = new Color32(0x2A, 0x1D, 0x18, 255);
    private static readonly Color HealthRed = new Color32(0xE0, 0x56, 0x4A, 255);
    private static readonly Color ShieldBlue = new Color32(0x6C, 0xB4, 0xFF, 255);
    private static readonly Color GunGreen = new Color32(0x7D, 0xD8, 0x6A, 255);
    private static readonly Color AmmoGold = new Color32(0xE0, 0xA8, 0x38, 255);

    private static TMP_FontAsset _font;

    [MenuItem("Tools/UI/Build Booster Popup")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Booster Popup", "Hãy thoát Play Mode rồi chạy lại.", "OK");
            return;
        }

        if (!EnsureGameSceneOpen()) return;

        AssetDatabase.Refresh();

        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (_font == null)
        {
            EditorUtility.DisplayDialog("Booster Popup", "Không tìm thấy font: " + FontPath, "OK");
            return;
        }

        // Import đúng kiểu pixel art cho icon + 9-slice cho khung / nút
        foreach (string n in new[] { "icon_up_health", "icon_up_shield", "icon_up_ammo", "icon_up_multishot", "icon_up_damage" })
            FixImport(X4 + n + ".png");

        List<string> sliced = new List<string> { X4 + "ui_panel.png", X4 + "ui_row.png", X4 + "ui_badge_yellow.png" };
        foreach (string suffix in new[] { "", "_hover", "_pressed" })
            sliced.Add(X4 + "ui_btn_red" + suffix + ".png");
        foreach (string p in sliced)
        {
            FixImport(p);
            EnsureBorder(p, 8f);
        }

        List<string> missing = new List<string>();
        Sprite panelSprite = Load(X4 + "ui_panel.png", missing);
        Sprite rowSprite = Load(X4 + "ui_row.png", missing);
        Sprite badgeSprite = Load(X4 + "ui_badge_yellow.png", missing);
        Sprite iconHealth = Load(X4 + "icon_up_health.png", missing);
        Sprite iconShield = Load(X4 + "icon_up_shield.png", missing);
        Sprite iconAmmo = Load(X4 + "icon_up_ammo.png", missing);
        Sprite iconMulti = Load(X4 + "icon_up_multishot.png", missing);
        Sprite iconGun = Load(X4 + "icon_up_damage.png", missing);
        Sprite btnNormal = Load(X4 + "ui_btn_red.png", missing);
        Sprite btnHover = Load(X4 + "ui_btn_red_hover.png", missing);
        Sprite btnPressed = Load(X4 + "ui_btn_red_pressed.png", missing);

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Booster Popup",
                "Thiếu sprite, chưa dựng pop-up:\n" + string.Join("\n", missing), "OK");
            return;
        }

        Canvas canvas = FindGameCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Booster Popup", "Không tìm thấy object 'Canvas' trong scene Game.", "OK");
            return;
        }

        RemoveExisting(canvas);

        // ===== Root: luôn BẬT, chỉ giữ script (để Instance tồn tại) =====
        RectTransform root = NewRect(RootName, canvas.transform);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Booster Popup");
        Stretch(root, 0, 0, 0, 0);
        BoosterPopupUI ui = root.gameObject.AddComponent<BoosterPopupUI>();

        // ===== Overlay: nền tối chặn click xuống game =====
        RectTransform overlay = NewRect("Overlay", root);
        Stretch(overlay, 0, 0, 0, 0);
        CanvasGroup cg = overlay.gameObject.AddComponent<CanvasGroup>();
        Image dim = AddImage(overlay, null, new Color(0f, 0f, 0f, 0.7f), false);
        dim.raycastTarget = true;

        // ===== Window (phần được "pop") =====
        RectTransform window = NewRect("Window", overlay);
        Stretch(window, 0, 0, 0, 0);

        RectTransform panel = NewRect("Panel", window);
        PlaceC(panel, 0f, 0f, 800f, 640f);
        AddImage(panel, panelSprite, Color.white, true);

        // Thanh vàng NEW BOOSTER! nằm vắt lên mép trên khung
        RectTransform badge = NewRect("Badge", panel);
        PlaceC(badge, 0f, 320f, 480f, 72f);
        AddImage(badge, badgeSprite, Color.white, true);
        RectTransform badgeLabel = NewRect("Label", badge);
        Stretch(badgeLabel, 0, 0, 0, 0);
        AddText(badgeLabel, "NEW BOOSTER!", 20f, BadgeText, TextAlignmentOptions.Center);

        // Ô icon
        RectTransform slot = NewRect("IconSlot", panel);
        PlaceC(slot, 0f, 170f, 208f, 208f);
        AddImage(slot, rowSprite, Color.white, true);
        RectTransform icon = NewRect("Icon", slot);
        PlaceC(icon, 0f, 0f, 144f, 144f);   // icon 4x là 72px -> nhân đôi nguyên số, giữ nét pixel
        Image iconImg = AddImage(icon, iconHealth, Color.white, false);
        iconImg.preserveAspect = true;

        // Tên booster
        RectTransform title = NewRect("Title", panel);
        PlaceC(title, 0f, 30f, 720f, 56f);
        TMP_Text titleText = AddText(title, "HEALTH PACK", 36f, HealthRed, TextAlignmentOptions.Center);

        // Dòng hiệu ứng (giá trị)
        RectTransform effectRow = NewRect("EffectRow", panel);
        PlaceC(effectRow, 0f, -50f, 560f, 64f);
        AddImage(effectRow, rowSprite, Color.white, true);
        RectTransform effectLabel = NewRect("Label", effectRow);
        Stretch(effectLabel, 30, 0, 0, 0);
        AddText(effectLabel, "EFFECT", 16f, Muted, TextAlignmentOptions.MidlineLeft);
        RectTransform effectValue = NewRect("Value", effectRow);
        Stretch(effectValue, 0, 0, 34, 0);
        TMP_Text effectText = AddText(effectValue, "+10 HP", 24f, Yellow, TextAlignmentOptions.MidlineRight);

        // Mô tả (cho phép xuống dòng)
        RectTransform desc = NewRect("Description", panel);
        PlaceC(desc, 0f, -145f, 680f, 100f);
        TMP_Text descText = AddText(desc, "Description", 16f, Cream, TextAlignmentOptions.Center);
        descText.textWrappingMode = TextWrappingModes.Normal;
        descText.lineSpacing = 24f;

        // Nút GOT IT
        RectTransform btnRt = NewRect("ConfirmButton", panel);
        PlaceC(btnRt, 0f, -250f, 400f, 80f);
        Image btnImg = AddImage(btnRt, btnNormal, Color.white, true);
        btnImg.raycastTarget = true;
        Button confirm = btnRt.gameObject.AddComponent<Button>();
        confirm.targetGraphic = btnImg;
        confirm.transition = Selectable.Transition.SpriteSwap;
        confirm.spriteState = new SpriteState
        {
            highlightedSprite = btnHover,
            selectedSprite = btnHover,
            pressedSprite = btnPressed,
            disabledSprite = btnNormal
        };
        RectTransform btnLabel = NewRect("Label", btnRt);
        Stretch(btnLabel, 0, 0, 0, 0);
        AddText(btnLabel, "GOT IT", 32f, Color.white, TextAlignmentOptions.Center);

        // Gợi ý phím, nằm dưới khung
        RectTransform hint = NewRect("Hint", window);
        PlaceC(hint, 0f, -372f, 800f, 32f);
        AddText(hint, "PRESS ENTER OR CLICK TO CONTINUE", 12f, Muted, TextAlignmentOptions.Center);

        // ===== Nối tham chiếu =====
        SerializedObject so = new SerializedObject(ui);
        SetRef(so, "overlay", overlay.gameObject);
        SetRef(so, "canvasGroup", cg);
        SetRef(so, "window", window);
        SetRef(so, "iconImage", iconImg);
        SetRef(so, "titleText", titleText);
        SetRef(so, "effectText", effectText);
        SetRef(so, "descriptionText", descText);
        SetRef(so, "confirmButton", confirm);

        SerializedProperty list = so.FindProperty("boosters");
        list.arraySize = 5;
        FillInfo(list.GetArrayElementAtIndex(0), BoosterType.Health, "HEALTH PACK",
            "Restores your health. It will never go above your max HP.", iconHealth, HealthRed);
        FillInfo(list.GetArrayElementAtIndex(1), BoosterType.Invincibility, "INVINCIBLE",
            "You take no damage and move faster for a short time. Dive into the horde!", iconShield, ShieldBlue);
        FillInfo(list.GetArrayElementAtIndex(2), BoosterType.Ammo, "AMMO BOX",
            "Refills your ammo. Keep shooting, don't run dry!", iconAmmo, AmmoGold);
        FillInfo(list.GetArrayElementAtIndex(3), BoosterType.MultiShot, "MULTI-SHOT",
            "Each shot fires more bullets at once. Stronger firepower!", iconMulti, AmmoGold);
        FillInfo(list.GetArrayElementAtIndex(4), BoosterType.GunUpgrade, "GUN UPGRADE",
            "Raises the maximum number of bullets per shot. Collect more to grow it!", iconGun, GunGreen);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Crosshair luôn nằm trên cùng, pop-up nằm ngay dưới nó
        Transform crosshair = canvas.transform.Find("Crosshair");
        if (crosshair != null) root.SetSiblingIndex(crosshair.GetSiblingIndex());

        // Đang dựng: bật overlay để xem layout; BoosterPopupUI.Awake sẽ tự tắt khi Play
        overlay.gameObject.SetActive(true);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[BuildBoosterPopup] Đã dựng " + RootName + ". Nhấn Ctrl+S để lưu scene Game.");
        EditorUtility.DisplayDialog("Booster Popup",
            "Đã dựng BoosterPopup trong Canvas.\n\n" +
            "• Overlay đang bật để bạn xem layout (tắt/bật trong Hierarchy cũng được, Play sẽ tự tắt).\n" +
            "• Muốn test: bật 'Force Show Every Time' trên BoosterPopup, hoặc menu Tools/UI/Reset Booster Popup Seen.\n" +
            "• Ctrl+S để lưu scene.", "OK");
    }

    [MenuItem("Tools/UI/Remove Booster Popup")]
    public static void Remove()
    {
        if (!EnsureGameSceneOpen()) return;
        Canvas canvas = FindGameCanvas();
        if (canvas == null) return;
        RemoveExisting(canvas);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/UI/Reset Booster Popup Seen")]
    public static void ResetSeen()
    {
        BoosterPopupUI.ResetSeen();
        Debug.Log("[BuildBoosterPopup] Đã xoá trạng thái 'đã xem' của pop-up booster. Lần nhặt tới sẽ hiện lại.");
    }

    // ===== Scene =====
    private static bool EnsureGameSceneOpen()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path == GameScenePath) return true;

        if (!EditorUtility.DisplayDialog("Booster Popup",
                "Cần mở scene Game để dựng pop-up. Mở scene Game bây giờ?", "Mở", "Huỷ"))
            return false;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

        Scene opened = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        return opened.IsValid();
    }

    private static Canvas FindGameCanvas()
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.gameObject.scene == scene && c.name == "Canvas" && c.isRootCanvas)
                return c;
        }
        return null;
    }

    private static void RemoveExisting(Canvas canvas)
    {
        Transform old = canvas.transform.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    // ===== Sprite =====
    private static void FixImport(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }

        if (changed) imp.SaveAndReimport();
    }

    private static void EnsureBorder(string path, float border)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        if (provider == null)
        {
            Debug.LogWarning("[BuildBoosterPopup] Không đặt được border cho " + path + ", hãy đặt tay trong Sprite Editor (L=R=T=B=" + border + ").");
            return;
        }

        provider.InitSpriteEditorDataProvider();
        SpriteRect[] rects = provider.GetSpriteRects();
        Vector4 want = new Vector4(border, border, border, border);
        bool changed = false;
        foreach (SpriteRect r in rects)
        {
            if (r.border != want) { r.border = want; changed = true; }
        }
        if (!changed) return;

        provider.SetSpriteRects(rects);
        provider.Apply();
        imp.SaveAndReimport();
    }

    private static Sprite Load(string path, List<string> missing)
    {
        Sprite s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (s == null) missing.Add(path);
        return s;
    }

    // ===== Helpers =====
    private static void FillInfo(SerializedProperty p, BoosterType type, string title, string description, Sprite icon, Color accent)
    {
        p.FindPropertyRelative("type").enumValueIndex = (int)type;
        p.FindPropertyRelative("title").stringValue = title;
        p.FindPropertyRelative("description").stringValue = description;
        p.FindPropertyRelative("icon").objectReferenceValue = icon;
        p.FindPropertyRelative("accent").colorValue = accent;
    }

    private static void SetRef(SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogWarning("[BuildBoosterPopup] Không thấy field '" + field + "' trong BoosterPopupUI.");
            return;
        }
        p.objectReferenceValue = value;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform r, float left, float bottom, float right, float top)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
    }

    /// Đặt theo tâm parent: (x, y) với y hướng LÊN, kích thước w x h.
    private static void PlaceC(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
    }

    private static Image AddImage(RectTransform r, Sprite sprite, Color color, bool sliced)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.type = (sliced && sprite != null) ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    private static TextMeshProUGUI AddText(RectTransform r, string text, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = _font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}
