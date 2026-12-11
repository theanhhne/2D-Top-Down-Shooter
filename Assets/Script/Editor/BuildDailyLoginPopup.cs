using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Dựng pop-up DAILY LOGIN (7 ngày) + nút DAILY (có chấm đỏ) vào scene "Main Menu".
/// Chạy lại được nhiều lần (xoá bản cũ rồi dựng lại, tự lưu scene).
/// Menu: Tools/UI/Build Daily Login Popup
///       Tools/UI/Daily Login/Next Day (giả lập sang ngày mới) | Reset
public static class BuildDailyLoginPopup
{
    private const string MenuScenePath = "Assets/Scenes/Main Menu.unity";
    private const string RootName = "DailyLoginPopup";
    private const string ButtonName = "Daily Button";

    [MenuItem("Tools/UI/Build Daily Login Popup")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Daily Login", "Hãy thoát Play Mode rồi chạy lại.", "OK");
            return;
        }

        Scene active = SceneManager.GetActiveScene();
        if (active.path != MenuScenePath)
        {
            if (!EditorUtility.DisplayDialog("Daily Login",
                    "Cần mở scene Main Menu để dựng pop-up. Mở bây giờ?", "Mở", "Huỷ")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.Refresh();

        if (!UIBuildKit.LoadFont())
        {
            EditorUtility.DisplayDialog("Daily Login", "Không tìm thấy font: " + UIBuildKit.FontPath, "OK");
            return;
        }

        string x4 = UIBuildKit.X4;
        foreach (string n in new[] { "icon_coin" }) UIBuildKit.FixImport(x4 + n + ".png");
        List<string> sliced = new List<string>
        {
            x4 + "ui_panel.png", x4 + "ui_row.png", x4 + "ui_badge_yellow.png"
        };
        foreach (string color in new[] { "ui_btn_red", "ui_btn_brown", "ui_btn_dark" })
            foreach (string suffix in new[] { "", "_hover", "_pressed" })
                sliced.Add(x4 + color + suffix + ".png");
        foreach (string p in sliced) { UIBuildKit.FixImport(p); UIBuildKit.EnsureBorder(p, 8f); }

        List<string> missing = new List<string>();
        Sprite panelS = UIBuildKit.Load(x4 + "ui_panel.png", missing);
        Sprite rowS = UIBuildKit.Load(x4 + "ui_row.png", missing);
        Sprite badgeS = UIBuildKit.Load(x4 + "ui_badge_yellow.png", missing);
        Sprite coinS = UIBuildKit.Load(x4 + "icon_coin.png", missing);
        Sprite redN = UIBuildKit.Load(x4 + "ui_btn_red.png", missing);
        Sprite redH = UIBuildKit.Load(x4 + "ui_btn_red_hover.png", missing);
        Sprite redP = UIBuildKit.Load(x4 + "ui_btn_red_pressed.png", missing);
        Sprite brownN = UIBuildKit.Load(x4 + "ui_btn_brown.png", missing);
        Sprite brownH = UIBuildKit.Load(x4 + "ui_btn_brown_hover.png", missing);
        Sprite brownP = UIBuildKit.Load(x4 + "ui_btn_brown_pressed.png", missing);
        Sprite darkN = UIBuildKit.Load(x4 + "ui_btn_dark.png", missing);

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Daily Login",
                "Thiếu sprite, chưa dựng pop-up:\n" + string.Join("\n", missing), "OK");
            return;
        }

        Canvas canvas = FindMenuCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Daily Login", "Không tìm thấy object 'Canvas' trong scene Main Menu.", "OK");
            return;
        }

        RemoveExisting(canvas);

        // ===== Nút DAILY (góc trên phải) + chấm đỏ =====
        RectTransform openRt = UIBuildKit.NewRect(ButtonName, canvas.transform);
        openRt.anchorMin = openRt.anchorMax = new Vector2(1f, 1f);
        openRt.pivot = new Vector2(1f, 1f);
        openRt.sizeDelta = new Vector2(300f, 90f);
        openRt.anchoredPosition = new Vector2(-60f, -60f);
        Image openImg; TMP_Text openLabel;
        Button openBtn = UIBuildKit.MakeButton(openRt, brownN, brownH, brownP, "DAILY", 28f, Color.white, out openImg, out openLabel);

        RectTransform dot = UIBuildKit.NewRect("NotifyDot", openRt);
        dot.anchorMin = dot.anchorMax = new Vector2(1f, 1f);
        dot.pivot = new Vector2(0.5f, 0.5f);
        dot.sizeDelta = new Vector2(44f, 44f);
        dot.anchoredPosition = new Vector2(-6f, -6f);
        UIBuildKit.AddImage(dot, redN, Color.white, true);
        RectTransform dotLabel = UIBuildKit.NewRect("Label", dot);
        UIBuildKit.Stretch(dotLabel, 0, 0, 0, 0);
        UIBuildKit.AddText(dotLabel, "!", 20f, Color.white, TextAlignmentOptions.Center);

        // ===== Root (luôn BẬT) =====
        RectTransform root = UIBuildKit.NewRect(RootName, canvas.transform);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Daily Login Popup");
        UIBuildKit.Stretch(root, 0, 0, 0, 0);
        DailyLoginPopupUI ui = root.gameObject.AddComponent<DailyLoginPopupUI>();

        RectTransform overlay = UIBuildKit.NewRect("Overlay", root);
        UIBuildKit.Stretch(overlay, 0, 0, 0, 0);
        CanvasGroup cg = overlay.gameObject.AddComponent<CanvasGroup>();
        Image dim = UIBuildKit.AddImage(overlay, null, new Color(0f, 0f, 0f, 0.75f), false);
        dim.raycastTarget = true;

        // ===== Khung =====
        RectTransform panel = UIBuildKit.NewRect("Panel", overlay);
        UIBuildKit.PlaceC(panel, 0f, 0f, 1000f, 780f);
        UIBuildKit.AddImage(panel, panelS, Color.white, true);

        RectTransform badge = UIBuildKit.NewRect("Badge", panel);
        UIBuildKit.PlaceC(badge, 0f, 390f, 600f, 80f);
        UIBuildKit.AddImage(badge, badgeS, Color.white, true);
        RectTransform badgeLabel = UIBuildKit.NewRect("Label", badge);
        UIBuildKit.Stretch(badgeLabel, 0, 0, 0, 0);
        UIBuildKit.AddText(badgeLabel, "DAILY LOGIN", 28f, UIBuildKit.DarkText, TextAlignmentOptions.Center);

        RectTransform subtitle = UIBuildKit.NewRect("Subtitle", panel);
        UIBuildKit.PlaceC(subtitle, 0f, 300f, 900f, 36f);
        TMP_Text subtitleText = UIBuildKit.AddText(subtitle, "DAY 1 OF 7 - CLAIM YOUR REWARD!", 16f, UIBuildKit.Cream, TextAlignmentOptions.Center);

        // ===== 7 ô ngày: hàng 1 = ngày 1-4, hàng 2 = ngày 5-6 + ô ngày 7 (rộng gấp đôi) =====
        const float cardW = 200f, cardH = 200f, gap = 24f;
        float[] colX = { -336f, -112f, 112f, 336f };
        float row1Y = 140f, row2Y = -90f;

        float[] xs = { colX[0], colX[1], colX[2], colX[3], colX[0], colX[1], 224f };
        float[] ys = { row1Y, row1Y, row1Y, row1Y, row2Y, row2Y, row2Y };
        float[] ws = { cardW, cardW, cardW, cardW, cardW, cardW, cardW * 2f + gap };

        DailyLoginPopupUI.DayCard[] cardData = new DailyLoginPopupUI.DayCard[7];
        for (int i = 0; i < 7; i++)
        {
            RectTransform card = UIBuildKit.NewRect("Day " + (i + 1), panel);
            UIBuildKit.PlaceC(card, xs[i], ys[i], ws[i], cardH);
            Image bg = UIBuildKit.AddImage(card, rowS, Color.white, true);

            RectTransform dayRt = UIBuildKit.NewRect("DayText", card);
            UIBuildKit.PlaceC(dayRt, 0f, 78f, ws[i] - 16f, 30f);
            TMP_Text dayText = UIBuildKit.AddText(dayRt, i == 6 ? "DAY 7 BONUS" : "DAY " + (i + 1), 16f, UIBuildKit.Cream, TextAlignmentOptions.Center);

            RectTransform iconRt = UIBuildKit.NewRect("Icon", card);
            UIBuildKit.PlaceC(iconRt, 0f, 12f, 96f, 96f);   // icon 4x là 48px -> nhân đôi nguyên số
            Image icon = UIBuildKit.AddImage(iconRt, coinS, Color.white, false);
            icon.preserveAspect = true;

            RectTransform amountRt = UIBuildKit.NewRect("Amount", card);
            UIBuildKit.PlaceC(amountRt, 0f, -54f, ws[i] - 16f, 30f);
            TMP_Text amountText = UIBuildKit.AddText(amountRt, "+50", 20f, UIBuildKit.Yellow, TextAlignmentOptions.Center);

            RectTransform statusRt = UIBuildKit.NewRect("Status", card);
            UIBuildKit.PlaceC(statusRt, 0f, -82f, ws[i] - 16f, 24f);
            TMP_Text statusText = UIBuildKit.AddText(statusRt, "", 12f, UIBuildKit.Muted, TextAlignmentOptions.Center);

            cardData[i] = new DailyLoginPopupUI.DayCard
            {
                root = card, background = bg, dayText = dayText, icon = icon,
                amountText = amountText, statusText = statusText
            };
        }

        // ===== Hàng dưới: ô coin | CLAIM | CLOSE =====
        RectTransform coinBox = UIBuildKit.NewRect("CoinBox", panel);
        UIBuildKit.PlaceC(coinBox, -340f, -290f, 280f, 64f);
        UIBuildKit.AddImage(coinBox, rowS, Color.white, true);
        RectTransform coinIcon = UIBuildKit.NewRect("Icon", coinBox);
        UIBuildKit.PlaceC(coinIcon, -100f, 0f, 48f, 48f);
        UIBuildKit.AddImage(coinIcon, coinS, Color.white, false).preserveAspect = true;
        RectTransform coinValue = UIBuildKit.NewRect("Value", coinBox);
        UIBuildKit.Stretch(coinValue, 80, 0, 24, 0);
        TMP_Text coinText = UIBuildKit.AddText(coinValue, "0", 24f, UIBuildKit.Yellow, TextAlignmentOptions.MidlineRight);

        RectTransform claimRt = UIBuildKit.NewRect("ClaimButton", panel);
        UIBuildKit.PlaceC(claimRt, 0f, -290f, 300f, 80f);
        Image claimImg; TMP_Text claimLabel;
        Button claimBtn = UIBuildKit.MakeButton(claimRt, redN, redH, redP, "CLAIM", 28f, Color.white, out claimImg, out claimLabel);

        RectTransform closeRt = UIBuildKit.NewRect("CloseButton", panel);
        UIBuildKit.PlaceC(closeRt, 340f, -290f, 220f, 64f);
        Image closeImg; TMP_Text closeLabel;
        Button closeBtn = UIBuildKit.MakeButton(closeRt, brownN, brownH, brownP, "CLOSE", 20f, Color.white, out closeImg, out closeLabel);

        // Chữ "+N" bay lên khi nhận (ẩn sẵn)
        RectTransform floatRt = UIBuildKit.NewRect("RewardFloat", panel);
        UIBuildKit.PlaceC(floatRt, 0f, 0f, 300f, 50f);
        TMP_Text floatText = UIBuildKit.AddText(floatRt, "+50", 36f, UIBuildKit.Yellow, TextAlignmentOptions.Center);
        floatRt.gameObject.SetActive(false);

        // ===== Nối tham chiếu =====
        SerializedObject so = new SerializedObject(ui);
        UIBuildKit.SetRef(so, "overlay", overlay.gameObject);
        UIBuildKit.SetRef(so, "canvasGroup", cg);
        UIBuildKit.SetRef(so, "window", panel);
        UIBuildKit.SetRef(so, "subtitleText", subtitleText);
        UIBuildKit.SetRef(so, "coinText", coinText);
        UIBuildKit.SetRef(so, "coinBox", coinBox);
        UIBuildKit.SetRef(so, "rewardFloatText", floatText);
        UIBuildKit.SetRef(so, "claimButton", claimBtn);
        UIBuildKit.SetRef(so, "claimImage", claimImg);
        UIBuildKit.SetRef(so, "claimLabel", claimLabel);
        UIBuildKit.SetRef(so, "closeButton", closeBtn);
        UIBuildKit.SetRef(so, "openButton", openBtn);
        UIBuildKit.SetRef(so, "notifyDot", dot.gameObject);
        UIBuildKit.SetRef(so, "cardNormal", rowS);
        UIBuildKit.SetRef(so, "cardToday", badgeS);
        UIBuildKit.SetRef(so, "claimNormal", redN);
        UIBuildKit.SetRef(so, "claimHover", redH);
        UIBuildKit.SetRef(so, "claimPressed", redP);
        UIBuildKit.SetRef(so, "doneNormal", darkN);

        SerializedProperty cardsProp = so.FindProperty("cards");
        cardsProp.arraySize = 7;
        for (int i = 0; i < 7; i++)
        {
            SerializedProperty e = cardsProp.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("root").objectReferenceValue = cardData[i].root;
            e.FindPropertyRelative("background").objectReferenceValue = cardData[i].background;
            e.FindPropertyRelative("dayText").objectReferenceValue = cardData[i].dayText;
            e.FindPropertyRelative("icon").objectReferenceValue = cardData[i].icon;
            e.FindPropertyRelative("amountText").objectReferenceValue = cardData[i].amountText;
            e.FindPropertyRelative("statusText").objectReferenceValue = cardData[i].statusText;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        // Popup nằm trên cùng; Settings Panel (nếu có) vẫn do thứ tự sibling quyết định
        root.SetAsLastSibling();

        // Overlay bật để xem layout trong Editor; Awake sẽ tự tắt khi Play
        overlay.gameObject.SetActive(true);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[BuildDailyLoginPopup] Đã dựng " + RootName + " + " + ButtonName + " trong Main Menu và lưu scene.");
    }

    [MenuItem("Tools/UI/Daily Login/Next Day (giả lập sang ngày mới)")]
    public static void NextDay()
    {
        DailyLogin.DebugNextDay();
        Debug.Log("[DailyLogin] Đã giả lập sang ngày mới. Hôm nay (giả lập): " + DailyLogin.Today.ToString("yyyy-MM-dd") +
                  " | CanClaim = " + DailyLogin.CanClaim);
    }

    [MenuItem("Tools/UI/Daily Login/Reset")]
    public static void ResetDaily()
    {
        DailyLogin.DebugReset();
        Debug.Log("[DailyLogin] Đã reset điểm danh (chưa nhận ngày nào).");
    }

    private static Canvas FindMenuCanvas()
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == "Canvas")
            {
                Canvas c = go.GetComponent<Canvas>();
                if (c != null) return c;
            }
        }
        return null;
    }

    private static void RemoveExisting(Canvas canvas)
    {
        foreach (string n in new[] { RootName, ButtonName })
        {
            Transform old = canvas.transform.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }
    }
}
