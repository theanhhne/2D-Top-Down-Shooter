using UnityEditor;
using UnityEngine;

/// Cửa sổ nhỏ để xem / đặt / xoá Best Score đã lưu (PlayerPrefs key "best_score").
/// Menu: Tools/Debug/Best Score
public class BestScoreEditor : EditorWindow
{
    private const string Key = "best_score"; // phải khớp BestScoreKey trong GameOverUI

    private int _value;

    [MenuItem("Tools/Debug/Best Score")]
    public static void Open()
    {
        GetWindow<BestScoreEditor>("Best Score");
    }

    private void OnEnable()
    {
        _value = PlayerPrefs.GetInt(Key, 0);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Best Score hiện tại", PlayerPrefs.GetInt(Key, 0).ToString());
        EditorGUILayout.Space();

        _value = Mathf.Max(0, EditorGUILayout.IntField("Giá trị mới", _value));

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Đặt"))
            {
                PlayerPrefs.SetInt(Key, _value);
                PlayerPrefs.Save();
            }

            if (GUILayout.Button("Reset về 0"))
            {
                PlayerPrefs.DeleteKey(Key);
                PlayerPrefs.Save();
                _value = 0;
            }
        }
    }
}
