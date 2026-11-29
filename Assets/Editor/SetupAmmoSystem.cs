using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class SetupAmmoSystem
{
    private const string BasePrefabPath = "Assets/Prefaps/Collectable.prefab";
    private const string AmmoPrefabPath = "Assets/Prefaps/Ammo Collectable.prefab";
    private const string SpritePath = "Assets/2D_sci-fi_weapon/Sprites/purple/ammo_purple.png";
    private const string ReloadAudioPath = "Assets/SFX/dragon-studio-gun-reload-511309.mp3";
    private const string ScenePath = "Assets/Scenes/Game.unity";

    [MenuItem("Tools/Setup Ammo System")]
    public static void ExecuteSetup()
    {
        Debug.Log("[SetupAmmoSystem] Bắt đầu thiết lập hệ thống đạn...");

        // 1. Đảm bảo đúng Scene Game.unity
        var currentScene = EditorSceneManager.GetActiveScene();
        if (currentScene.path != ScenePath)
        {
            if (File.Exists(ScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    currentScene = EditorSceneManager.OpenScene(ScenePath);
                }
                else
                {
                    Debug.LogWarning("[SetupAmmoSystem] Đã hủy mở scene Game.unity.");
                    return;
                }
            }
        }

        // 2. Tạo hoặc cập nhật Prefab Variant: Ammo Collectable.prefab
        GameObject ammoPrefab = SetupAmmoPrefab();
        if (ammoPrefab == null)
        {
            Debug.LogError("[SetupAmmoSystem] Không thể tạo/tải Ammo Collectable prefab!");
            return;
        }

        // 3. Cập nhật PlayerShoot trong Scene
        SetupPlayerShoot();

        // 4. Cập nhật Canvas và Ammo UI trong Scene
        SetupAmmoUI();

        // 5. Cập nhật CollectableSpawner trong Scene
        SetupCollectableSpawner(ammoPrefab);

        // 6. Lưu Scene và AssetDatabase
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("<color=green>[SetupAmmoSystem] Thiết lập hoàn tất thành công 100%! Hãy vào Play Mode để thử nghiệm.</color>");
    }

    private static GameObject SetupAmmoPrefab()
    {
        // Đảm bảo thư mục đích tồn tại
        string directory = Path.GetDirectoryName(AmmoPrefabPath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPrefabPath);
        if (existingPrefab != null)
        {
            Debug.Log($"[SetupAmmoSystem] Đã tìm thấy prefab có sẵn tại {AmmoPrefabPath}");
            return existingPrefab;
        }

        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
        if (basePrefab == null)
        {
            Debug.LogError($"[SetupAmmoSystem] Không tìm thấy Base Prefab tại {BasePrefabPath}");
            return null;
        }

        // Tạo instance Prefab Variant
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        instance.name = "Ammo Collectable";

        // Gắn AmmoCollectableBehaviour
        if (instance.GetComponent<AmmoCollectableBehaviour>() == null)
        {
            instance.AddComponent<AmmoCollectableBehaviour>();
        }

        // Cập nhật Sprite
        Sprite ammoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        Transform graphicTransform = instance.transform.Find("Graphic");
        if (graphicTransform != null && ammoSprite != null)
        {
            SpriteRenderer sr = graphicTransform.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = ammoSprite;
            }
        }
        else
        {
            Debug.LogWarning($"[SetupAmmoSystem] Không tìm thấy Graphic child hoặc Sprite tại {SpritePath}");
        }

        // Cập nhật Collider
        BoxCollider2D boxCol = instance.GetComponent<BoxCollider2D>();
        if (boxCol != null)
        {
            boxCol.size = new Vector2(0.6f, 0.4f);
            boxCol.offset = Vector2.zero;
            boxCol.isTrigger = true;
        }

        // Lưu lại thành Prefab Variant
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, AmmoPrefabPath);
        Object.DestroyImmediate(instance);

        Debug.Log($"[SetupAmmoSystem] Đã tạo thành công Prefab Variant: {AmmoPrefabPath}");
        return savedPrefab;
    }

    private static void SetupPlayerShoot()
    {
        PlayerShoot playerShoot = Object.FindObjectOfType<PlayerShoot>();
        if (playerShoot == null)
        {
            Debug.LogWarning("[SetupAmmoSystem] Không tìm thấy PlayerShoot trong Scene!");
            return;
        }

        AudioClip reloadClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ReloadAudioPath);
        SerializedObject so = new SerializedObject(playerShoot);

        SerializedProperty clipProp = so.FindProperty("reloadClip");
        if (clipProp != null && reloadClip != null)
        {
            clipProp.objectReferenceValue = reloadClip;
        }

        SerializedProperty volProp = so.FindProperty("reloadVolume");
        if (volProp != null)
        {
            volProp.floatValue = 0.7f;
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(playerShoot);
        Debug.Log("[SetupAmmoSystem] Đã gán reloadClip và reloadVolume cho PlayerShoot.");
    }

    private static void SetupAmmoUI()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[SetupAmmoSystem] Không tìm thấy Canvas trong Scene!");
            return;
        }

        Transform scoreTransform = canvas.transform.Find("Score");
        if (scoreTransform == null)
        {
            Debug.LogError("[SetupAmmoSystem] Không tìm thấy object 'Score' dưới Canvas để copy style!");
            return;
        }

        TextMeshProUGUI scoreTMP = scoreTransform.GetComponent<TextMeshProUGUI>();
        RectTransform scoreRect = scoreTransform.GetComponent<RectTransform>();

        // Kiểm tra idempotent: nếu object Ammo đã có thì dùng lại, chưa có thì tạo mới
        Transform ammoTransform = canvas.transform.Find("Ammo");
        GameObject ammoObj;
        if (ammoTransform != null)
        {
            ammoObj = ammoTransform.gameObject;
            Debug.Log("[SetupAmmoSystem] Đã tìm thấy object 'Ammo' sẵn có trong Canvas, tiến hành cập nhật.");
        }
        else
        {
            ammoObj = new GameObject("Ammo");
            ammoObj.transform.SetParent(canvas.transform, false);
            // Đặt ngay sau Score trong hierarchy
            ammoObj.transform.SetSiblingIndex(scoreTransform.GetSiblingIndex() + 1);
            Debug.Log("[SetupAmmoSystem] Đã tạo mới object 'Ammo' trong Canvas.");
        }

        // Cấu hình TextMeshProUGUI
        TextMeshProUGUI ammoTMP = ammoObj.GetComponent<TextMeshProUGUI>();
        if (ammoTMP == null)
        {
            ammoTMP = ammoObj.AddComponent<TextMeshProUGUI>();
        }

        if (scoreTMP != null)
        {
            ammoTMP.font = scoreTMP.font;
            ammoTMP.fontSharedMaterial = scoreTMP.fontSharedMaterial;
            ammoTMP.fontSize = 48f;
            ammoTMP.fontStyle = FontStyles.Bold;
            ammoTMP.alignment = TextAlignmentOptions.MidlineLeft;
            ammoTMP.color = Color.white;
        }

        ammoTMP.text = "Ammo: 80/80";
        // TẮT word wrap theo yêu cầu b để text không bị xuống dòng
        ammoTMP.enableWordWrapping = false;

        // Cấu hình RectTransform (Yêu cầu b)
        RectTransform ammoRect = ammoObj.GetComponent<RectTransform>();
        if (ammoRect != null && scoreRect != null)
        {
            ammoRect.anchorMin = scoreRect.anchorMin;
            ammoRect.anchorMax = scoreRect.anchorMax;
            ammoRect.pivot = scoreRect.pivot;

            // Chiều rộng 350, chiều cao 50 (bằng score)
            ammoRect.sizeDelta = new Vector2(350f, scoreRect.sizeDelta.y > 0 ? scoreRect.sizeDelta.y : 50f);

            // Mép trái thẳng hàng với Score:
            // scoreLeft = scoreRect.anchoredPosition.x - (scoreRect.pivot.x * scoreRect.sizeDelta.x)
            float scoreLeft = scoreRect.anchoredPosition.x - (scoreRect.pivot.x * scoreRect.sizeDelta.x);
            float ammoPosX = scoreLeft + (ammoRect.pivot.x * ammoRect.sizeDelta.x);

            // Đặt ngay dưới Score (khoảng cách 5px):
            float scoreBottom = scoreRect.anchoredPosition.y - (scoreRect.pivot.y * scoreRect.sizeDelta.y);
            float gap = 5f;
            float ammoPosY = scoreBottom - gap - ((1f - ammoRect.pivot.y) * ammoRect.sizeDelta.y);

            ammoRect.anchoredPosition = new Vector2(ammoPosX, ammoPosY);
            ammoRect.localScale = Vector3.one;
            ammoRect.localRotation = Quaternion.identity;
        }

        // Gắn component AmmoUI
        AmmoUI ammoUI = ammoObj.GetComponent<AmmoUI>();
        if (ammoUI == null)
        {
            ammoUI = ammoObj.AddComponent<AmmoUI>();
        }

        EditorUtility.SetDirty(ammoObj);
        Debug.Log("[SetupAmmoSystem] Đã thiết lập xong AmmoUI trên Canvas.");
    }

    private static void SetupCollectableSpawner(GameObject ammoPrefab)
    {
        CollectableSpawner spawner = Object.FindObjectOfType<CollectableSpawner>();
        if (spawner == null)
        {
            Debug.LogWarning("[SetupAmmoSystem] Không tìm thấy CollectableSpawner trong Scene!");
            return;
        }

        SerializedObject so = new SerializedObject(spawner);

        // Gán _ammoPrefab (Yêu cầu f)
        SerializedProperty ammoPrefabProp = so.FindProperty("_ammoPrefab");
        if (ammoPrefabProp != null)
        {
            ammoPrefabProp.objectReferenceValue = ammoPrefab;
        }

        // Cập nhật _emptyAmmoRescueDelay mặc định 3 (Yêu cầu d)
        SerializedProperty rescueDelayProp = so.FindProperty("_emptyAmmoRescueDelay");
        if (rescueDelayProp != null)
        {
            rescueDelayProp.floatValue = 3f;
        }

        // Thêm vào _collectablePrefabs và _weights (weight = 3f) nếu chưa có (Idempotent)
        SerializedProperty prefabsProp = so.FindProperty("_collectablePrefabs");
        SerializedProperty weightsProp = so.FindProperty("_weights");

        if (prefabsProp != null && weightsProp != null)
        {
            bool alreadyExists = false;
            for (int i = 0; i < prefabsProp.arraySize; i++)
            {
                if (prefabsProp.GetArrayElementAtIndex(i).objectReferenceValue == ammoPrefab)
                {
                    alreadyExists = true;
                    // Đảm bảo weight tương ứng là 3
                    if (i < weightsProp.arraySize)
                    {
                        weightsProp.GetArrayElementAtIndex(i).floatValue = 3f;
                    }
                    break;
                }
            }

            if (!alreadyExists)
            {
                int newIndex = prefabsProp.arraySize;
                prefabsProp.arraySize++;
                prefabsProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = ammoPrefab;

                if (weightsProp.arraySize <= newIndex)
                {
                    weightsProp.arraySize = newIndex + 1;
                }
                weightsProp.GetArrayElementAtIndex(newIndex).floatValue = 3f;
                Debug.Log($"[SetupAmmoSystem] Đã thêm Ammo Collectable vào Spawner tại vị trí {newIndex} với weight 3.");
            }
            else
            {
                Debug.Log("[SetupAmmoSystem] Ammo Collectable đã có sẵn trong Spawner, không thêm trùng.");
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(spawner);
        Debug.Log("[SetupAmmoSystem] Đã cấu hình CollectableSpawner.");
    }
}
