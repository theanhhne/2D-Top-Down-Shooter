using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class CheckTilemapCollider
{
    public static string Save()
    {
        var walls = GameObject.Find("Grid/Walls");
        var tc = walls.GetComponent<TilemapCollider2D>();
        tc.ProcessTilemapChanges();
        EditorUtility.SetDirty(walls);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return "Saved successfully with baked composite collider!";
    }
}
