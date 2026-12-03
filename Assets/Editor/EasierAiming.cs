// IN309 helper: makes aiming with the XR Device Simulator easier.
// 1) Tilts each controller's Ray Interactor down a bit so the ray shows as a line instead of a dot.
// 2) Enlarges the Key's grab collider (the visible key stays the same size).
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EasierAiming
{
    [MenuItem("IN309/Make Aiming Easier")]
    static void Apply()
    {
        int rays = 0;
        var rig = GameObject.Find("XR Origin (XR Rig)");
        if (rig != null)
        {
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Ray Interactor") continue;
                Undo.RecordObject(t, "Tilt ray");
                t.localRotation = Quaternion.Euler(20f, 0f, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                rays++;
            }
        }

        var key = GameObject.Find("Key");
        bool keyDone = false;
        if (key != null)
        {
            var box = key.GetComponent<BoxCollider>();
            if (box != null)
            {
                Undo.RecordObject(box, "Bigger key collider");
                box.size = new Vector3(3f, 2f, 3f);   // key scale is 0.04 x 0.08 x 0.04 -> collider about 12 x 16 x 12 cm
                keyDone = true;
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorUtility.DisplayDialog("IN309", "Rays tilted: " + rays + "\nKey collider enlarged: " + keyDone + "\nScene saved.", "OK");
    }
}
