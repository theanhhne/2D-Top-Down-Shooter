using UnityEditor;
using UnityEngine;

public static class FixEnemyClipPath
{
    [MenuItem("Tools/Fix Enemy Clip Path (to Graphics)")]
    private static void Fix()
    {
        foreach (AnimationClip clip in Selection.GetFiltered<AnimationClip>(SelectionMode.Assets))
        {
            foreach (EditorCurveBinding b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                if (b.propertyName != "m_Sprite" || b.path == "Graphics") continue;

                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, b);
                AnimationUtility.SetObjectReferenceCurve(clip, b, null);

                EditorCurveBinding fixedBinding = b;
                fixedBinding.path = "Graphics";
                AnimationUtility.SetObjectReferenceCurve(clip, fixedBinding, keys);
                EditorUtility.SetDirty(clip);
            }
        }
        AssetDatabase.SaveAssets();
    }
}