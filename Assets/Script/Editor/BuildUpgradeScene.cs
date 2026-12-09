using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Dựng scene "Upgrade" theo bộ sprite pixel (ui_sprites_pixel + upgrade_screen_pixel_sprites)
/// và layout trong UPGRADES_PIXEL_README.txt (canvas 1920x1080, 1 pixel art = 4 pixel canvas).
/// Chạy lại được nhiều lần (hỏi trước khi ghi đè).
/// Menu: Tools/UI/Build Upgrade Scene  và  Tools/UI/Remove Upgrade Scene (Revert)
public static class BuildUpgradeScene
{
    // ===== Hằng số =====
    private const string ScenePath = "Assets/Scenes/Upgrade.unity";
    private const string PackDir = "Assets/Sprites/ui_sprites_pixel/";
    private const string X1 = PackDir + "1x/";
    private const string X4 = PackDir + "4x/";
    private const string FontPath = "Assets/Fonts/PressStart2P-Regular SDF.asset";
    private const string SceneControllerPrefab = "Assets/Prefaps/Scene Controller.prefab";

    // Sprite 4x dùng trực tiếp (nhân 1). Sprite 1x phóng 4 lần => nhân 0.25 khi lát gạch.
    private const float ArtScale = 4f;
    private const float TileMultiplier = 0.25f;

    private static readonly Vector2 ReferenceResolution = new Vector2(1920, 1080);
    private const float MatchWidthOrHeight = 0.5f;

    private static readonly Color Cream = new Color32(0xFF, 0xF4, 0xE6, 255);
    private static readonly Color Muted = new Color32(0xB9, 0xA5, 0x8F, 255);
    private static readonly Color Yellow = new Color32(0xF5, 0xD9, 0x0A, 255);

    private const float SideMargin = 0.05f;      // 96px ở 1920
    private const float StripeHeight = 24f;
    private const float TopBarHeight = 140f;     // panel bắt đầu ở y = 140
    private const float BottomBarHeight = 180f;  // panel kết thúc ở y = 900

    private struct UpgradeSpec
    {
        public string id, name, desc, iconFile, format, unit;
        public int maxLevel, baseCost, costStep;
        public float baseValue, perLevel;
    }

    private static readonly UpgradeSpec[] Specs =
    {
        new UpgradeSpec { id = "max_health", name = "MAX HEALTH", desc = "More HP each run",
            iconFile = "icon_up_health.png", maxLevel = 5, baseCost = 50, costStep = 50,
            baseValue = 100f, perLevel = 10f, format = "0", unit = " HP" },
        new UpgradeSpec { id = "max_ammo", name = "MAX AMMO", desc = "Bigger ammo capacity",
            iconFile = "icon_up_ammo.png", maxLevel = 5, baseCost = 40, costStep = 40,
            baseValue = 80f, perLevel = 10f, format = "0", unit = "" },
        new UpgradeSpec { id = "move_speed", name = "MOVE SPEED", desc = "Run faster",
            iconFile = "icon_up_speed.png", maxLevel = 5, baseCost = 60, costStep = 60,
            baseValue = 4f, perLevel = 0.2f, format = "0.0", unit = "" },
        new UpgradeSpec { id = "damage", name = "DAMAGE", desc = "Bullets hit harder",
            iconFile = "icon_up_damage.png", maxLevel = 5, baseCost = 100, costStep = 80,
            baseValue = 10f, perLevel = 2f, format = "0", unit = "" },
        new UpgradeSpec { id = "fire_rate", name = "FIRE RATE", desc = "Shoot more often",
            iconFile = "icon_up_firerate.png", maxLevel = 5, baseCost = 100, costStep = 80,
            baseValue = 3.3f, perLevel = 0.3f, format = "0.0", unit = "/S" },
    };

    private static TMP_FontAsset _font;

    // ===== Menu =====
    [MenuItem("Tools/UI/Build Upgrade Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (System.IO.File.Exists(ScenePath))
        {
            if (!EditorUtility.DisplayDialog("Upgrade scene",
                    "Scene Upgrade đã tồn tại. Dựng lại sẽ ghi đè scene này.", "Dựng lại", "Hủy"))
                return;
        }

        AssetDatabase.Refresh();
        List<string> missing = new List<string>();
        PrepareSprites(missing);
        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Upgrade scene",
                "Thiếu file sprite, chưa dựng scene:\n" + string.Join("\n", missing), "OK");
            return;
        }

        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (_font == null)
        {
            EditorUtility.DisplayDialog("Upgrade scene", "Không tìm thấy font: " + FontPath, "OK");
            return;
        }

        Sprite Load(string path)
        {
            Sprite s = LoadSprite(path);
            if (s == null) missing.Add(path);
            return s;
        }
        ButtonSkin Skin(string name) => new ButtonSkin
        {
            normal = Load(X4 + name + ".png"),
            hover = Load(X4 + name + "_hover.png"),
            pressed = Load(X4 + name + "_pressed.png")
        };

        Sprite panel = Load(X4 + "ui_panel.png");
        Sprite rowSprite = Load(X4 + "ui_row.png");
        Sprite dirt = Load(X1 + "dirt_tile.png");
        Sprite stripe = Load(X1 + "hazard_stripe.png");
        Sprite coinIcon = Load(X1 + "icon_coin.png");
        Sprite pipOn = Load(X1 + "ui_pip_on.png");
        Sprite pipOff = Load(X1 + "ui_pip_off.png");
        ButtonSkin red = Skin("ui_btn_red");
        ButtonSkin brown = Skin("ui_btn_brown");
        ButtonSkin dark = Skin("ui_btn_dark");
        Sprite[] icons = Specs.Select(s => Load(X1 + s.iconFile)).ToArray();

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Upgrade scene",
                "Không load được sprite, chưa dựng scene:\n" + string.Join("\n", missing), "OK");
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x55, 0x35, 0x2C, 255);
        cam.orthographic = true;

        // EventSystem (Input System, giống Main Menu)
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        InputSystemUIInputModule uiModule = es.AddComponent<InputSystemUIInputModule>();
        System.Reflection.MethodInfo assign = typeof(InputSystemUIInputModule).GetMethod("AssignDefaultActions");
        if (assign != null) assign.Invoke(uiModule, null);
        else Debug.LogWarning("[BuildUpgradeScene] Không gán được action mặc định cho EventSystem, hãy dùng 'Replace with InputSystemUIInputModule'.");

        // Canvas
        GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = MatchWidthOrHeight;
        canvasGo.AddComponent<GraphicRaycaster>();
        RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

        // Nền đất lát gạch + lớp tối (alpha ~0.47)
        RectTransform bg = NewRect("Background", canvasRect);
        Stretch(bg, 0, 0, 0, 0);
        Image bgImg = AddImage(bg, dirt, Color.white, false);
        bgImg.type = Image.Type.Tiled;
        bgImg.pixelsPerUnitMultiplier = TileMultiplier;

        RectTransform dim = NewRect("Dim", canvasRect);
        Stretch(dim, 0, 0, 0, 0);
        AddImage(dim, null, new Color(0, 0, 0, 0.47f), false);

        // Dải hazard vàng-đen trên và dưới (giống main menu)
        MakeStripe("HazardTop", canvasRect, stripe, true);
        MakeStripe("HazardBottom", canvasRect, stripe, false);

        // SafeArea root
        RectTransform safe = NewRect("SafeArea", canvasRect);
        Stretch(safe, 0, 0, 0, 0);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        // ---- Top bar ----
        RectTransform top = NewRect("TopBar", safe);
        top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1);
        top.pivot = new Vector2(0.5f, 1);
        top.sizeDelta = new Vector2(0, TopBarHeight - StripeHeight);
        top.anchoredPosition = new Vector2(0, -StripeHeight);

        RectTransform title = NewRect("Title", top);
        title.anchorMin = new Vector2(SideMargin, 0); title.anchorMax = new Vector2(0.55f, 1);
        title.offsetMin = Vector2.zero; title.offsetMax = Vector2.zero;
        AddText(title, "UPGRADES", 64, Cream, TextAlignmentOptions.MidlineLeft);

        RectTransform coinBox = NewRect("CoinBox", top);
        coinBox.anchorMin = coinBox.anchorMax = new Vector2(1 - SideMargin, 0.5f);
        coinBox.pivot = new Vector2(1, 0.5f);
        coinBox.sizeDelta = new Vector2(356, 64);
        coinBox.anchoredPosition = Vector2.zero;
        AddImage(coinBox, dark.normal, Color.white, true);

        RectTransform coinIconRt = NewRect("CoinIcon", coinBox);
        coinIconRt.anchorMin = coinIconRt.anchorMax = new Vector2(0, 0.5f);
        coinIconRt.pivot = new Vector2(0.5f, 0.5f);
        coinIconRt.sizeDelta = new Vector2(coinIcon.rect.width * ArtScale, coinIcon.rect.height * ArtScale);
        coinIconRt.anchoredPosition = new Vector2(48, 0);
        AddImage(coinIconRt, coinIcon, Color.white, false);

        RectTransform coinTextRt = NewRect("CoinText", coinBox);
        coinTextRt.anchorMin = Vector2.zero; coinTextRt.anchorMax = Vector2.one;
        coinTextRt.offsetMin = new Vector2(88, 0); coinTextRt.offsetMax = new Vector2(-24, 0);
        TextMeshProUGUI coinText = AddText(coinTextRt, "0", 32, Cream, TextAlignmentOptions.MidlineRight);

        // Debug buttons (136x48)
        RectTransform debug = NewRect("DebugButtons", top);
        debug.anchorMin = debug.anchorMax = new Vector2(1 - SideMargin, 0.5f);
        debug.pivot = new Vector2(1, 0.5f);
        debug.sizeDelta = new Vector2(280, 48);
        debug.anchoredPosition = new Vector2(-380, 0);
        HorizontalLayoutGroup dh = debug.gameObject.AddComponent<HorizontalLayoutGroup>();
        dh.spacing = 8; dh.childControlWidth = true; dh.childControlHeight = true;
        dh.childForceExpandWidth = true; dh.childForceExpandHeight = true;
        Button debugAdd = MakeButton(debug, "Debug_AddCoins", brown, "+100", 16);
        Button debugReset = MakeButton(debug, "Debug_Reset", brown, "RESET", 16);

        // ---- Main panel + scroll ----
        RectTransform main = NewRect("MainPanel", safe);
        main.anchorMin = new Vector2(SideMargin, 0); main.anchorMax = new Vector2(1 - SideMargin, 1);
        main.offsetMin = new Vector2(0, BottomBarHeight); main.offsetMax = new Vector2(0, -TopBarHeight);
        AddImage(main, panel, Color.white, true);

        RectTransform scrollRt = NewRect("ScrollView", main);
        Stretch(scrollRt, 24, 24, 24, 24);
        ScrollRect scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        RectTransform viewport = NewRect("Viewport", scrollRt);
        Stretch(viewport, 0, 0, 0, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        AddImage(viewport, null, new Color(0, 0, 0, 0), false).raycastTarget = true;

        RectTransform content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 16; vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = content;

        UpgradeRow rowTemplate = CreateRowTemplate(content, rowSprite, coinIcon, red, pipOn, pipOff);

        // ---- Bottom bar ----
        RectTransform bottom = NewRect("BottomBar", safe);
        bottom.anchorMin = new Vector2(0, 0); bottom.anchorMax = new Vector2(1, 0);
        bottom.pivot = new Vector2(0.5f, 0); bottom.sizeDelta = new Vector2(0, BottomBarHeight);
        bottom.anchoredPosition = Vector2.zero;

        Button back = MakeButton(bottom, "BackButton", dark, "BACK", 32);
        SetAnchoredBox(back.GetComponent<RectTransform>(), new Vector2(SideMargin, 0.5f), new Vector2(0, 0.5f), new Vector2(288, 80));
        Button play = MakeButton(bottom, "PlayButton", red, "PLAY", 32);
        SetAnchoredBox(play.GetComponent<RectTransform>(), new Vector2(1 - SideMargin, 0.5f), new Vector2(1, 0.5f), new Vector2(288, 80));

        RectTransform toast = NewRect("Toast", bottom);
        toast.anchorMin = new Vector2(0.28f, 0.1f); toast.anchorMax = new Vector2(0.72f, 0.9f);
        toast.offsetMin = Vector2.zero; toast.offsetMax = Vector2.zero;
        TextMeshProUGUI toastText = AddText(toast, "", 16, Yellow, TextAlignmentOptions.Center);
        toastText.textWrappingMode = TextWrappingModes.Normal;

        // ---- Scene Controller (fade giữa các scene) ----
        SceneController sceneController = null;
        GameObject scPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SceneControllerPrefab);
        if (scPrefab != null)
        {
            GameObject scInstance = (GameObject)PrefabUtility.InstantiatePrefab(scPrefab);
            sceneController = scInstance.GetComponentInChildren<SceneController>(true);
        }
        else
        {
            Debug.LogWarning("[BuildUpgradeScene] Không thấy " + SceneControllerPrefab + ", Back/Play sẽ không chuyển scene.");
        }

        // ---- UpgradeScreen ----
        GameObject screenGo = new GameObject("UpgradeScreen");
        UpgradeScreen screen = screenGo.AddComponent<UpgradeScreen>();
        SerializedObject so = new SerializedObject(screen);

        SerializedProperty list = so.FindProperty("_upgrades");
        list.ClearArray();
        list.arraySize = Specs.Length;
        for (int i = 0; i < Specs.Length; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            UpgradeSpec s = Specs[i];
            e.FindPropertyRelative("id").stringValue = s.id;
            e.FindPropertyRelative("displayName").stringValue = s.name;
            e.FindPropertyRelative("description").stringValue = s.desc;
            e.FindPropertyRelative("icon").objectReferenceValue = icons[i];
            e.FindPropertyRelative("maxLevel").intValue = s.maxLevel;
            e.FindPropertyRelative("baseCost").intValue = s.baseCost;
            e.FindPropertyRelative("costStep").intValue = s.costStep;
            e.FindPropertyRelative("baseValue").floatValue = s.baseValue;
            e.FindPropertyRelative("bonusPerLevel").floatValue = s.perLevel;
            e.FindPropertyRelative("valueFormat").stringValue = s.format;
            e.FindPropertyRelative("unit").stringValue = s.unit;
        }

        so.FindProperty("_sceneController").objectReferenceValue = sceneController;
        so.FindProperty("_listContent").objectReferenceValue = content;
        so.FindProperty("_rowTemplate").objectReferenceValue = rowTemplate;
        so.FindProperty("_coinText").objectReferenceValue = coinText;
        so.FindProperty("_coinBox").objectReferenceValue = coinBox;
        so.FindProperty("_toastText").objectReferenceValue = toastText;
        so.FindProperty("_backButton").objectReferenceValue = back;
        so.FindProperty("_playButton").objectReferenceValue = play;
        so.FindProperty("_debugRoot").objectReferenceValue = debug.gameObject;
        so.FindProperty("_debugAddCoinsButton").objectReferenceValue = debugAdd;
        so.FindProperty("_debugResetButton").objectReferenceValue = debugReset;
        SetSkin(so.FindProperty("_skinAvailable"), red);      // đủ tiền: đỏ
        SetSkin(so.FindProperty("_skinUnaffordable"), dark);  // thiếu tiền: tối
        SetSkin(so.FindProperty("_skinMaxed"), brown);        // đã max: nâu
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---- Xác nhận trước khi lưu ----
        SerializedObject check = new SerializedObject(screen);
        List<string> problems = new List<string>();
        if (check.FindProperty("_upgrades").arraySize != Specs.Length) problems.Add("danh sách upgrade");
        for (int i = 0; i < Specs.Length; i++)
            if (check.FindProperty("_upgrades").GetArrayElementAtIndex(i).FindPropertyRelative("icon").objectReferenceValue == null)
                problems.Add("icon " + Specs[i].id);
        foreach (string f in new[] { "_listContent", "_rowTemplate", "_coinText", "_toastText", "_backButton", "_playButton" })
            if (check.FindProperty(f).objectReferenceValue == null) problems.Add(f);
        if (check.FindProperty("_sceneController").objectReferenceValue == null) problems.Add("_sceneController (chỉ cảnh báo)");

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);

        bool saved = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        if (!saved)
        {
            EditorUtility.DisplayDialog("Upgrade scene", "Lưu scene thất bại, xem Console.", "OK");
            return;
        }

        string report = "Đã dựng " + ScenePath + " và thêm vào Build Settings.";
        if (problems.Count > 0) report += "\nCần kiểm tra: " + string.Join(", ", problems);
        Debug.Log("[BuildUpgradeScene] " + report);
        EditorUtility.DisplayDialog("Upgrade scene", report, "OK");
    }

    [MenuItem("Tools/UI/Remove Upgrade Scene (Revert)")]
    public static void Remove()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Upgrade scene", "Không có scene Upgrade để xóa.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Upgrade scene", "Xóa " + ScenePath + " và gỡ khỏi Build Settings?", "Xóa", "Hủy"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (SceneManager.GetActiveScene().path == ScenePath)
        {
            string mainMenu = "Assets/Scenes/Main Menu.unity";
            if (System.IO.File.Exists(mainMenu)) EditorSceneManager.OpenScene(mainMenu);
            else EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        }

        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToArray();
        AssetDatabase.DeleteAsset(ScenePath);
        Debug.Log("[BuildUpgradeScene] Đã xóa " + ScenePath);
    }

    // ===== Row template (hàng 1680x144) =====
    private static UpgradeRow CreateRowTemplate(RectTransform parent, Sprite rowSprite, Sprite coinIcon,
                                                ButtonSkin buySkin, Sprite pipOn, Sprite pipOff)
    {
        RectTransform row = NewRect("RowTemplate", parent);
        AddImage(row, rowSprite, Color.white, true);
        LayoutElement rowLe = row.gameObject.AddComponent<LayoutElement>();
        rowLe.minHeight = 144; rowLe.preferredHeight = 144;
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(32, 24, 12, 12);
        h.spacing = 32;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;

        // Icon 18x18 -> 72x72
        RectTransform iconBox = NewRect("IconBox", row);
        SetLayout(iconBox.gameObject, prefW: 72, prefH: 72);
        RectTransform iconRt = NewRect("Icon", iconBox);
        iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(72, 72);
        iconRt.anchoredPosition = Vector2.zero;
        Image icon = AddImage(iconRt, null, Color.white, false);

        // Khối chữ: tên 32, mô tả 16, pip
        RectTransform textBlock = NewRect("TextBlock", row);
        VerticalLayoutGroup v = textBlock.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 8; v.childAlignment = TextAnchor.MiddleLeft;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        SetLayout(textBlock.gameObject, minW: 240, flexW: 1);

        RectTransform nameRt = NewRect("Name", textBlock);
        TextMeshProUGUI nameText = AddText(nameRt, "NAME", 32, Cream, TextAlignmentOptions.MidlineLeft);
        SetLayout(nameRt.gameObject, prefH: 32);

        RectTransform descRt = NewRect("Desc", textBlock);
        TextMeshProUGUI descText = AddText(descRt, "Description", 16, Muted, TextAlignmentOptions.MidlineLeft);
        descText.overflowMode = TextOverflowModes.Ellipsis;
        SetLayout(descRt.gameObject, prefH: 16);

        RectTransform pipsRt = NewRect("Pips", textBlock);
        HorizontalLayoutGroup ph = pipsRt.gameObject.AddComponent<HorizontalLayoutGroup>();
        ph.spacing = 4; ph.childAlignment = TextAnchor.MiddleLeft;
        ph.childControlWidth = true; ph.childControlHeight = true;
        ph.childForceExpandWidth = false; ph.childForceExpandHeight = false;
        SetLayout(pipsRt.gameObject, prefH: pipOff.rect.height * ArtScale);
        Image[] pips = new Image[5];
        for (int i = 0; i < pips.Length; i++)
        {
            RectTransform pipRt = NewRect("Pip" + (i + 1), pipsRt);
            pips[i] = AddImage(pipRt, pipOff, Color.white, false);
            SetLayout(pipRt.gameObject, prefW: pipOff.rect.width * ArtScale, prefH: pipOff.rect.height * ArtScale);
        }

        // Chỉ số trước > sau (24, 2 dòng)
        RectTransform statRt = NewRect("Stat", row);
        TextMeshProUGUI statText = AddText(statRt, "0\n> 0", 24, Cream, TextAlignmentOptions.Center);
        statText.textWrappingMode = TextWrappingModes.Normal;
        statText.lineSpacing = 16;
        SetLayout(statRt.gameObject, prefW: 240);

        // Nút mua 264x80
        RectTransform buyRt = NewRect("BuyButton", row);
        Image buyImg = AddImage(buyRt, buySkin.normal, Color.white, true);
        buyImg.raycastTarget = true;
        Button buy = buyRt.gameObject.AddComponent<Button>();
        buy.targetGraphic = buyImg;
        buy.transition = Selectable.Transition.SpriteSwap;
        SetLayout(buyRt.gameObject, prefW: 264, prefH: 80);

        RectTransform buyContent = NewRect("Content", buyRt);
        Stretch(buyContent, 0, 0, 0, 0);
        HorizontalLayoutGroup bh = buyContent.gameObject.AddComponent<HorizontalLayoutGroup>();
        bh.spacing = 16; bh.childAlignment = TextAnchor.MiddleCenter;
        bh.childControlWidth = true; bh.childControlHeight = true;
        bh.childForceExpandWidth = false; bh.childForceExpandHeight = false;

        RectTransform coinRt = NewRect("CoinIcon", buyContent);
        AddImage(coinRt, coinIcon, Color.white, false);
        SetLayout(coinRt.gameObject, prefW: coinIcon.rect.width * ArtScale, prefH: coinIcon.rect.height * ArtScale);

        RectTransform costRt = NewRect("CostText", buyContent);
        TextMeshProUGUI costText = AddText(costRt, "50", 32, Cream, TextAlignmentOptions.Center);
        SetLayout(costRt.gameObject, prefH: 40);

        // Gắn UpgradeRow và nối tham chiếu
        UpgradeRow comp = row.gameObject.AddComponent<UpgradeRow>();
        SerializedObject so = new SerializedObject(comp);
        so.FindProperty("_icon").objectReferenceValue = icon;
        so.FindProperty("_nameText").objectReferenceValue = nameText;
        so.FindProperty("_descText").objectReferenceValue = descText;
        so.FindProperty("_statText").objectReferenceValue = statText;
        SetObjectArray(so.FindProperty("_pips"), pips, false);
        so.FindProperty("_buyButton").objectReferenceValue = buy;
        so.FindProperty("_buyImage").objectReferenceValue = buyImg;
        so.FindProperty("_costText").objectReferenceValue = costText;
        so.FindProperty("_coinIcon").objectReferenceValue = coinRt.gameObject;
        so.FindProperty("_iconScale").floatValue = ArtScale;
        so.FindProperty("_pipOnSprite").objectReferenceValue = pipOn;
        so.FindProperty("_pipOffSprite").objectReferenceValue = pipOff;
        so.ApplyModifiedPropertiesWithoutUndo();

        row.gameObject.SetActive(false); // template, UpgradeScreen sẽ nhân bản lúc chạy
        return comp;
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

    // ===== Chuẩn bị sprite =====
    // Không đổi Sprite Mode (pack đang để Multiple, 1 sprite/ảnh) để không làm hỏng tham chiếu cũ.
    private static void PrepareSprites(List<string> missing)
    {
        foreach (string f in new[] { "icon_coin", "ui_pip_on", "ui_pip_off", "icon_up_health", "icon_up_ammo",
                                     "icon_up_speed", "icon_up_damage", "icon_up_firerate" })
            FixImport(X1 + f + ".png", false, missing);

        FixImport(X1 + "dirt_tile.png", true, missing);     // lát gạch cần Full Rect
        FixImport(X1 + "hazard_stripe.png", true, missing);

        // 9-slice: border 8 texel ở 4x (= 2 texel ở 1x)
        List<string> sliced = new List<string> { X4 + "ui_panel.png", X4 + "ui_row.png" };
        foreach (string n in new[] { "ui_btn_red", "ui_btn_brown", "ui_btn_dark" })
            foreach (string suffix in new[] { "", "_hover", "_pressed" })
                sliced.Add(X4 + n + suffix + ".png");

        foreach (string p in sliced)
        {
            FixImport(p, false, missing);
            EnsureBorder(p, 8f, missing);
        }
    }

    private static void FixImport(string path, bool fullRect, List<string> missing)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { missing.Add(path); return; }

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

    private static void EnsureBorder(string path, float border, List<string> missing)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { missing.Add(path); return; }

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        if (provider == null)
        {
            Debug.LogWarning("[BuildUpgradeScene] Không đặt được border cho " + path + ", hãy đặt tay trong Sprite Editor (L=R=T=B=" + border + ").");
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

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }

    // ===== Helpers =====
    private static void AddToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    /// Kéo giãn kín parent, với lề (trái, dưới, phải, trên).
    private static void Stretch(RectTransform r, float left, float bottom, float right, float top)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
    }

    private static void SetAnchoredBox(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor; r.pivot = pivot;
        r.sizeDelta = size; r.anchoredPosition = Vector2.zero;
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

    private static void SetLayout(GameObject go, float minW = -1, float prefW = -1, float flexW = -1, float prefH = -1)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (minW >= 0) le.minWidth = minW;
        if (prefW >= 0) le.preferredWidth = prefW;
        if (flexW >= 0) le.flexibleWidth = flexW;
        if (prefH >= 0) le.preferredHeight = prefH;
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
        AddText(lr, label, fontSize, Cream, TextAlignmentOptions.Center);
        return b;
    }

    private static void SetSkin(SerializedProperty p, ButtonSkin skin)
    {
        p.FindPropertyRelative("normal").objectReferenceValue = skin.normal;
        p.FindPropertyRelative("hover").objectReferenceValue = skin.hover;
        p.FindPropertyRelative("pressed").objectReferenceValue = skin.pressed;
    }

    private static void SetObjectArray(SerializedProperty p, Object[] items, bool applyToOwner)
    {
        p.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        if (applyToOwner) p.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }
}
