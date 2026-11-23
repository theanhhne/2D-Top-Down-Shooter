using System;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FixBackground
{
    public static string Fix()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Background")
            {
                sb.AppendLine($"Found root Background: active={root.activeSelf}");
                root.SetActive(false);
                EditorUtility.SetDirty(root);
                sb.AppendLine($"Root Background set to active=false");
            }
        }

        // Also check if Canvas HealthBar Background was deactivated by mistake
        var canvas = GameObject.Find("Canvas");
        if (canvas != null)
        {
            var hbBg = canvas.transform.Find("HealthBar/Background");
            if (hbBg != null)
            {
                sb.AppendLine($"Canvas HealthBar Background: active={hbBg.gameObject.activeSelf}");
                if (!hbBg.gameObject.activeSelf)
                {
                    hbBg.gameObject.SetActive(true);
                    EditorUtility.SetDirty(hbBg.gameObject);
                    sb.AppendLine($"Canvas HealthBar Background restored to active=true");
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return sb.ToString();
    }
}
