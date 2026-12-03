// IN309 helper: adds a decorative door handle (front and back) that turns with the door.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AddDoorHandle
{
    [MenuItem("IN309/Add Door Handle")]
    static void Add()
    {
        var hinge = GameObject.Find("DoorHinge");
        var door = GameObject.Find("Door");
        if (hinge == null || door == null) { EditorUtility.DisplayDialog("IN309", "DoorHinge / Door not found.", "OK"); return; }

        var old = hinge.transform.Find("DoorHandle");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var mat = MakeMat("HandleMetal", new Color(0.25f, 0.25f, 0.28f));

        // Root sits at the door's centre plane, on the side away from the hinge
        var root = new GameObject("DoorHandle");
        Undo.RegisterCreatedObjectUndo(root, "Add Door Handle");
        root.transform.SetParent(hinge.transform, false);
        Vector3 doorCenter = door.transform.position;
        float halfWidth = door.transform.lossyScale.x * 0.5f;
        float halfThick = door.transform.lossyScale.z * 0.5f;
        // hinge is on the +X edge, so the handle goes near the -X edge
        root.transform.position = new Vector3(doorCenter.x - halfWidth + 0.15f, doorCenter.y - 0.05f, doorCenter.z);
        root.transform.rotation = door.transform.rotation;

        foreach (float side in new[] { -1f, 1f })   // -1 = front (player side), +1 = back
        {
            string label = side < 0 ? "Front" : "Back";

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = label + "Stem";
            Object.DestroyImmediate(stem.GetComponent<Collider>());
            stem.transform.SetParent(root.transform, false);
            stem.transform.localRotation = Quaternion.Euler(90, 0, 0);
            stem.transform.localPosition = new Vector3(0, 0, side * (halfThick + 0.03f));
            stem.transform.localScale = new Vector3(0.03f, 0.03f, 0.03f);
            stem.GetComponent<Renderer>().sharedMaterial = mat;

            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = label + "Bar";
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0.06f, 0, side * (halfThick + 0.065f));
            bar.transform.localScale = new Vector3(0.16f, 0.025f, 0.025f);
            bar.GetComponent<Renderer>().sharedMaterial = mat;

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = label + "Plate";
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0, -0.03f, side * (halfThick + 0.005f));
            plate.transform.localScale = new Vector3(0.05f, 0.16f, 0.01f);
            plate.GetComponent<Renderer>().sharedMaterial = mat;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("IN309", "Door handle added under DoorHinge and scene saved.", "OK");
    }

    static Material MakeMat(string name, Color c)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.8f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }
}
