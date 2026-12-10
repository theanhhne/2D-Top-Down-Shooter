using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Dựng bảng GAME OVER (theo preview_game_over_pixel.png) vào Canvas của scene Game,
/// rồi nối sẵn GameOverUI + GameManager. Canvas 1920x1080, 1 pixel art = 4 pixel canvas.
/// Chạy lại được nhiều lần (xoá panel cũ rồi dựng lại).
/// Menu: Tools/UI/Build Game Over Panel  và  Tools/UI/Remove Game Over Panel
public static class BuildGameOverPanel
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string PackDir = "Assets/Sprites/ui_sprites_pixel/";
    private const string X1 = PackDir + "1x/";
    private const string X4 = PackDir + "4x/";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular SDF.asset";
    private const string PanelName = "GameOverPanel";
    private const float TileMultiplier = 0.25f;
    private const float StripeHeight = 24f;

    private static readonly Color Cream = new Color32(0xFF, 0xF4, 0xE6, 255);
    private static readonly Color White = Color.white;
    private static readonly Color Muted = new Color32(0xB9, 0xA5, 0x8F, 255);
    private static readonly Color Yellow = new Color32(0xF5, 0xD9, 0x0A, 255);
    private static readonly Color TitleRed = new Color32(0xE0, 0x56, 0x4A, 255);
    private static readonly Color TitleMid = new Color32(0x7A, 0x17, 0x17, 255);
    private static readonly Color BgRed = new Color32(0x46, 0x18, 0x14, 255);
    private static readonly Color BadgeText = new Color32(0x2A, 0x1D, 0x18, 255);

    // Các object HUD (con trực tiếp của Canvas) sẽ bị ẩn khi hiện Game Over
    private static readonly string[] HudNames =
        { "HealthBar", "Score", "Ammo", "WaveText", "EnemiesText", "OpenMenuButton", "BossWarning", "DamageVignette" };

    private static TMP_FontAsset _font;

    [MenuItem("Tools/UI/Build Game Over Panel")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Game Over", "Hãy thoát Play Mode rồi chạy lại.", "OK");
            return;
        }

        if (!EnsureGameSceneOpen()) return;

        AssetDatabase.Refresh();

        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (_font == null)
        {
            EditorUtility.DisplayDialog("Game Over", "Không tìm thấy font: " + FontPath, "OK");
            return;
        }

        List<string> missing = new List<string>();
        PrepareSprites(missing);

        Sprite panelSprite = Load(X4 + "ui_panel.png", missing);
        Sprite rowSprite = Load(X4 + "ui_row.png", missing);
        Sprite badgeSprite = Load(X4 + "ui_badge_yellow.png", missing);
        Sprite skullSprite = Load(X4 + "icon_skull.png", missing);
        Sprite starSprite = Load(X4 + "icon_star.png", missing);
        Sprite coinIcon = Load(X1 + "icon_coin.png", missing);
        Sprite dirt = Load(X1 + "dirt_tile.png", missing);
        Sprite stripe = Load(X1 + "hazard_stripe.png", missing);
        ButtonSkin red = Skin("ui_btn_red", missing);
        ButtonSkin brown = Skin("ui_btn_brown", missing);
        ButtonSkin dark = Skin("ui_btn_dark", missing);

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Game Over",
                "Thiếu sprite, chưa dựng panel:\n" + string.Join("\n", missing) +
                "\n\nHãy chép icon_skull.png, icon_star.png, ui_badge_yellow.png vào thư mục 1x/ và 4x/ của ui_sprites_pixel.", "OK");
            return;
        }

        Canvas canvas = FindGameCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Game Over", "Không tìm thấy object 'Canvas' trong scene Game.", "OK");
            return;
        }

        RemoveExisting(canvas);

        // ===== Root =====
        RectTransform root = NewRect(PanelName, canvas.transform);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Game Over Panel");
        Stretch(root, 0, 0, 0, 0);
        CanvasGroup cg = root.gameObject.AddComponent<CanvasGroup>();
        GameOverUI ui = root.gameObject.AddComponent<GameOverUI>();

        // Nền: đỏ sẫm đặc + lớp đất mờ (chặn click xuống game)
        RectTransform bg = NewRect("Background", root);
        Stretch(bg, 0, 0, 0, 0);
        Image bgImg = AddImage(bg, null, BgRed, false);
        bgImg.raycastTarget = true;

        RectTransform dirtRt = NewRect("Dirt", root);
        Stretch(dirtRt, 0, 0, 0, 0);
        Image dirtImg = AddImage(dirtRt, dirt, new Color(1f, 1f, 1f, 0.18f), false);
        dirtImg.type = Image.Type.Tiled;
        dirtImg.pixelsPerUnitMultiplier = TileMultiplier;

        MakeStripe("HazardTop", root, stripe, true);
        MakeStripe("HazardBottom", root, stripe, false);

        // ===== Window (phần được "pop") =====
        RectTransform window = NewRect("Window", root);
        Stretch(window, 0, 0, 0, 0);

        // Tiêu đề: 3 lớp (đen, đỏ sẫm, đỏ) để ra bóng đổ như mockup
        MakeTitle(window, "TitleShadow", 8f, Color.black);
        MakeTitle(window, "TitleMid", 4f, TitleMid);
        MakeTitle(window, "Title", 0f, TitleRed);

        MakeSprite(window, "SkullLeft", skullSprite, 456f, 174f, 960f, 540f);
        MakeSprite(window, "SkullRight", skullSprite, 1464f, 174f, 960f, 540f);

        // Khung chính
        const float panelCy = 640f;
        RectTransform panel = NewRect("Panel", window);
        Place(panel, 960f, panelCy, 960f, 720f, 960f, 540f);
        AddImage(panel, panelSprite, Color.white, true);

        TMP_Text scoreValue = MakeStatRow(panel, "ScoreRow", "SCORE", 368f, White, rowSprite, null, panelCy);
        TMP_Text waveValue = MakeStatRow(panel, "WaveRow", "WAVE", 448f, White, rowSprite, null, panelCy);
        TMP_Text bestValue = MakeStatRow(panel, "BestRow", "BEST", 528f, Yellow, rowSprite, null, panelCy);

        // Badge NEW BEST!
        RectTransform badge = NewRect("NewBestBadge", panel);
        Place(badge, 960f, 604f, 640f, 64f, 960f, panelCy);
        AddImage(badge, badgeSprite, Color.white, true);
        RectTransform badgeLabel = NewRect("Label", badge);
        Stretch(badgeLabel, 0, 0, 0, 0);
        AddText(badgeLabel, "NEW BEST!", 16f, BadgeText, TextAlignmentOptions.Center);
        MakeSprite(badge, "StarLeft", starSprite, 690f, 604f, 960f, 604f);
        MakeSprite(badge, "StarRight", starSprite, 1230f, 604f, 960f, 604f);

        TMP_Text coinsValue = MakeStatRow(panel, "CoinsRow", "COINS", 680f, Yellow, rowSprite, coinIcon, panelCy);

        // Nút
        Button retry = MakeButton(panel, "RetryButton", red, "RETRY", 32f);
        Place((RectTransform)retry.transform, 960f, 784f, 800f, 80f, 960f, panelCy);
        Button upgrades = MakeButton(panel, "UpgradesButton", brown, "UPGRADES", 24f);
        Place((RectTransform)upgrades.transform, 752f, 888f, 384f, 80f, 960f, panelCy);
        Button menu = MakeButton(panel, "MenuButton", dark, "MAIN MENU", 24f);
        Place((RectTransform)menu.transform, 1168f, 888f, 384f, 80f, 960f, panelCy);

        // ===== Nối tham chiếu =====
        SerializedObject so = new SerializedObject(ui);
        SetRef(so, "canvasGroup", cg);
        SetRef(so, "window", window);
        SetRef(so, "scoreText", scoreValue);
        SetRef(so, "waveText", waveValue);
        SetRef(so, "bestText", bestValue);
        SetRef(so, "coinsText", coinsValue);
        SetRef(so, "newBestBadge", badge.gameObject);
        SetRef(so, "retryButton", retry);
        SetRef(so, "upgradesButton", upgrades);
        SetRef(so, "menuButton", menu);
        SetRef(so, "sceneController", Object.FindFirstObjectByType<SceneController>());
        SetRef(so, "scoreController", Object.FindFirstObjectByType<ScoreController>());
        SetRef(so, "waveManager", Object.FindFirstObjectByType<WaveManager>());

        List<Object> hide = new List<Object>();
        foreach (string n in HudNames)
        {
            Transform t = canvas.transform.Find(n);
            if (t != null) hide.Add(t.gameObject);
            else Debug.LogWarning("[BuildGameOverPanel] Không thấy '" + n + "' trong Canvas, bỏ qua (không ẩn khi Game Over).");
        }
        SerializedProperty hideProp = so.FindProperty("hideOnShow");
        if (hideProp != null)
        {
            hideProp.arraySize = hide.Count;
            for (int i = 0; i < hide.Count; i++)
                hideProp.GetArrayElementAtIndex(i).objectReferenceValue = hide[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            SerializedObject gmSo = new SerializedObject(gm);
            SetRef(gmSo, "_gameOverUI", ui);
            gmSo.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[BuildGameOverPanel] Không thấy GameManager trong scene, hãy tự kéo GameOverPanel vào ô 'Game Over UI'.");
        }

        // Crosshair luôn nằm trên cùng, panel nằm ngay dưới nó
        Transform crosshair = canvas.transform.Find("Crosshair");
        if (crosshair != null) root.SetSiblingIndex(crosshair.GetSiblingIndex());

        // GameOverUI.Show() sẽ tự bật panel
        root.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[BuildGameOverPanel] Đã dựng " + PanelName + ". Nhấn Ctrl+S để lưu scene Game.");
        EditorUtility.DisplayDialog("Game Over",
            "Đã dựng GameOverPanel và nối GameManager.\n\nBật panel lên trong Hierarchy để xem layout, tắt lại trước khi Play, rồi Ctrl+S để lưu scene.", "OK");
    }

    [MenuItem("Tools/UI/Remove Game Over Panel")]
    public static void Remove()
    {
        if (!EnsureGameSceneOpen()) return;
        Canvas canvas = FindGameCanvas();
        if (canvas == null) return;
        RemoveExisting(canvas);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // ===== Scene =====
    private static bool EnsureGameSceneOpen()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path == GameScenePath) return true;

        if (!EditorUtility.DisplayDialog("Game Over",
                "Cần mở scene Game để dựng panel. Mở scene Game bây giờ?", "Mở", "Huỷ"))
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
        Transform old = canvas.transform.Find(PanelName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    // ===== Dựng phần tử =====
    private static void MakeTitle(RectTransform parent, string name, float offset, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Place(rt, 960f + offset, 174f + offset, 1100f, 120f, 960f, 540f);
        AddText(rt, "GAME OVER", 96f, color, TextAlignmentOptions.Center);
    }

    /// Một dòng thống kê: nhãn nhỏ bên trái, số lớn bên phải. Có coinIcon thì xếp icon + số ở bên phải.
    private static TMP_Text MakeStatRow(RectTransform panel, string name, string label, float cy, Color valueColor,
                                        Sprite rowSprite, Sprite coinIcon, float panelCy)
    {
        RectTransform row = NewRect(name, panel);
        Place(row, 960f, cy, 800f, 64f, 960f, panelCy);
        AddImage(row, rowSprite, Color.white, true);

        RectTransform lr = NewRect("Label", row);
        Stretch(lr, 30, 0, 0, 0);
        AddText(lr, label, 16f, Muted, TextAlignmentOptions.MidlineLeft);

        if (coinIcon == null)
        {
            RectTransform vr = NewRect("Value", row);
            Stretch(vr, 0, 0, 34, 0);
            return AddText(vr, "0", 24f, valueColor, TextAlignmentOptions.MidlineRight);
        }

        RectTransform box = NewRect("Value", row);
        Stretch(box, 0, 0, 34, 0);
        HorizontalLayoutGroup h = box.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleRight;
        h.spacing = 12f;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        RectTransform icon = NewRect("CoinIcon", box);
        AddImage(icon, coinIcon, Color.white, false);
        LayoutElement le = icon.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 36f;
        le.preferredHeight = 36f;

        RectTransform tr = NewRect("Text", box);
        return AddText(tr, "+0", 24f, valueColor, TextAlignmentOptions.MidlineRight);
    }

    private static void MakeSprite(RectTransform parent, string name, Sprite sprite,
                                   float cx, float cy, float parentCx, float parentCy)
    {
        RectTransform rt = NewRect(name, parent);
        Vector2 size = sprite.rect.size;   // sprite 4x: dùng đúng kích thước pixel
        Place(rt, cx, cy, size.x, size.y, parentCx, parentCy);
        AddImage(rt, sprite, Color.white, false);
    }

    private static void MakeStripe(string name, RectTransform parent, Sprite stripe, bool atTop)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = new Vector2(0, atTop ? 1 : 0);
        rt.anchorMax = new Vector2(1, atTop ? 1 : 0);
        rt.pivot = new Vector2(0.5f, atTop ? 1 : 0);
        rt.sizeDelta = new Vector2(0, StripeHeight);
        rt.anchoredPosition = Vector2.zero;
        Image img = AddImage(rt, stripe, Color.white, false);
        img.type = Image.Type.Tiled;
        img.pixelsPerUnitMultiplier = TileMultiplier;
    }

    private static Button MakeButton(Transform parent, string name, ButtonSkin skin, string label, float fontSize)
    {
        RectTransform rt = NewRect(name, parent);
        Image img = AddImage(rt, skin.normal, Color.white, true);
        img.raycastTarget = true;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = skin.hover != null ? skin.hover : skin.normal,
            selectedSprite = skin.hover != null ? skin.hover : skin.normal,
            pressedSprite = skin.pressed != null ? skin.pressed : skin.normal,
            disabledSprite = skin.normal
        };

        RectTransform lr = NewRect("Label", rt);
        Stretch(lr, 0, 0, 0, 0);
        AddText(lr, label, fontSize, White, TextAlignmentOptions.Center);
        return b;
    }

    // ===== Sprite =====
    private static void PrepareSprites(List<string> missing)
    {
        foreach (string f in new[] { "icon_coin" })
            FixImport(X1 + f + ".png", false);
        FixImport(X1 + "dirt_tile.png", true);
        FixImport(X1 + "hazard_stripe.png", true);

        // Sprite không cần 9-slice
        FixImport(X4 + "icon_skull.png", false);
        FixImport(X4 + "icon_star.png", false);

        // 9-slice: border 8 texel ở 4x (= 2 texel ở 1x)
        List<string> sliced = new List<string> { X4 + "ui_panel.png", X4 + "ui_row.png", X4 + "ui_badge_yellow.png" };
        foreach (string n in new[] { "ui_btn_red", "ui_btn_brown", "ui_btn_dark" })
            foreach (string suffix in new[] { "", "_hover", "_pressed" })
                sliced.Add(X4 + n + suffix + ".png");

        foreach (string p in sliced)
        {
            FixImport(p, false);
            EnsureBorder(p, 8f);
        }
    }

    private static void FixImport(string path, bool fullRect)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;   // thiếu file thì Load() sẽ báo

        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }

        if (fullRect)
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(settings);
                changed = true;
            }
        }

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
            Debug.LogWarning("[BuildGameOverPanel] Không đặt được border cho " + path + ", hãy đặt tay trong Sprite Editor (L=R=T=B=" + border + ").");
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

    private static ButtonSkin Skin(string name, List<string> missing)
    {
        return new ButtonSkin
        {
            normal = Load(X4 + name + ".png", missing),
            hover = Load(X4 + name + "_hover.png", missing),
            pressed = Load(X4 + name + "_pressed.png", missing)
        };
    }

    // ===== Helpers =====
    private static void SetRef(SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogWarning("[BuildGameOverPanel] Không thấy field '" + field + "' (script GameOverUI/GameManager đã được cập nhật chưa?).");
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

    /// Đặt theo toạ độ mockup (gốc trên-trái, y hướng xuống): tâm (cx, cy) của phần tử,
    /// so với tâm (parentCx, parentCy) của parent.
    private static void Place(RectTransform r, float cx, float cy, float w, float h, float parentCx, float parentCy)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(cx - parentCx, parentCy - cy);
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
