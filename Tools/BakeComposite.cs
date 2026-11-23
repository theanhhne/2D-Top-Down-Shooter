using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BakeComposite
{
    public static string Bake()
    {
        var walls = GameObject.Find("Grid/Walls");
        if (walls != null)
        {
            var cc = walls.GetComponent<CompositeCollider2D>();
            var tc = walls.GetComponent<TilemapCollider2D>();
            if (cc != null && tc != null)
            {
                cc.GenerateGeometry();
                EditorUtility.SetDirty(walls);
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                return $"Bake result: pathCount={cc.pathCount}, pointCount={cc.pointCount}, bounds={cc.bounds}";
            }
        }
        return "Walls or CompositeCollider2D not found";
    }
}
