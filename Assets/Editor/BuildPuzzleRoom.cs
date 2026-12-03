// IN309 Week 11 - one-click scene builder.
// Menu: IN309 > Build Week 11 Puzzle Room
// Requires: OpenXR + XR Interaction Toolkit installed, Starter Assets + XR Device Simulator samples imported,
// and the sounds (door_open, door_close, lever_move) somewhere under Assets.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

public static class BuildPuzzleRoom
{
    [MenuItem("IN309/Build Week 11 Puzzle Room")]
    public static void Build()
    {
        Type grabType = FindXRType("XRGrabInteractable");
        Type socketType = FindXRType("XRSocketInteractor");
        Type managerType = FindXRType("XRInteractionManager");
        Type iamType = FindXRType("InputActionManager");
        if (grabType == null || socketType == null)
        {
            EditorUtility.DisplayDialog("IN309", "XR Interaction Toolkit not found. Do Part 1 (install packages) first.", "OK");
            return;
        }

        // ---- 2.1 XR Origin ----
        GameObject rig = GameObject.Find("XR Origin (XR Rig)");
        // Delete the template's Main Camera, but never the camera inside the XR Origin.
        foreach (var cam in UnityEngine.Object.FindObjectsOfType<Camera>())
            if (cam.name == "Main Camera" && cam.transform.parent == null)
                UnityEngine.Object.DestroyImmediate(cam.gameObject);
        if (rig != null && rig.GetComponentInChildren<Camera>(true) == null)
        {
            UnityEngine.Object.DestroyImmediate(rig);
            rig = null;
        }
        if (rig == null)
        {
            var prefab = LoadAsset<GameObject>("\"XR Origin (XR Rig)\" t:Prefab", "XR Origin (XR Rig)");
            if (prefab == null) { EditorUtility.DisplayDialog("IN309", "XR Origin (XR Rig) prefab not found. Import the Starter Assets sample.", "OK"); return; }
            rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }
        rig.transform.position = new Vector3(0, 0, -1);

        if (managerType != null && UnityEngine.Object.FindObjectOfType(managerType) == null)
            new GameObject("XR Interaction Manager", managerType);

        // ---- 2.2 Input Action Manager ----
        if (iamType != null)
        {
            var iam = GetOrAdd(rig, iamType);
            var asset = LoadAsset<UnityEngine.Object>("\"XRI Default Input Actions\"", "XRI Default Input Actions");
            if (asset != null)
            {
                var so = new SerializedObject(iam);
                var list = so.FindProperty("m_ActionAssets");
                if (list != null)
                {
                    bool has = false;
                    for (int i = 0; i < list.arraySize; i++)
                        if (list.GetArrayElementAtIndex(i).objectReferenceValue == asset) has = true;
                    if (!has)
                    {
                        list.InsertArrayElementAtIndex(list.arraySize);
                        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = asset;
                    }
                    so.ApplyModifiedProperties();
                }
            }
        }

        // ---- Materials ----
        var red = MakeMat("WallRed", new Color(0.85f, 0.15f, 0.15f));
        var white = MakeMat("DoorWhite", Color.white);
        var grey = MakeMat("Grey", new Color(0.6f, 0.6f, 0.6f));
        var yellow = MakeMat("KeyYellow", new Color(1f, 0.85f, 0.1f));

        // ---- 2.3 Room ----
        var floor = Prim(PrimitiveType.Plane, "Floor", Vector3.zero, Vector3.one, null);
        Prim(PrimitiveType.Cube, "WallLeft", new Vector3(-2.6f, 1, 1), new Vector3(4, 2, 0.2f), red);
        Prim(PrimitiveType.Cube, "WallRight", new Vector3(2.6f, 1, 1), new Vector3(4, 2, 0.2f), red);

        // ---- 2.5 / 3.8 Door + DoorHinge ----
        var hinge = Find("DoorHinge") ?? new GameObject("DoorHinge");
        hinge.transform.position = new Vector3(0.6f, 1, 1);
        hinge.transform.rotation = Quaternion.identity;
        var door = Prim(PrimitiveType.Cube, "Door", new Vector3(0, 1, 1), new Vector3(1.2f, 2, 0.1f), white);
        door.transform.SetParent(hinge.transform, true);
        foreach (var a in door.GetComponents<AudioSource>()) UnityEngine.Object.DestroyImmediate(a);
        var doorAudio = GetOrAdd<AudioSource>(hinge);
        doorAudio.playOnAwake = false; doorAudio.loop = false; doorAudio.spatialBlend = 1f;

        // ---- 3.1 Lever ----
        var lever = Prim(PrimitiveType.Cylinder, "Lever", new Vector3(-1.5f, 1, 0.1f), new Vector3(0.1f, 0.5f, 0.1f), grey);
        lever.transform.rotation = Quaternion.Euler(0, 0, 90);

        // ---- 3.2 Rigidbody + Hinge Joint ----
        var rb = GetOrAdd<Rigidbody>(lever);
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Fix Guide 1.2: gravity off, Freeze Position none, Freeze Rotation X and Y.
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        var hj = GetOrAdd<HingeJoint>(lever);
        hj.anchor = new Vector3(0, 1, 0);
        hj.axis = new Vector3(0, 0, 1);
        hj.useLimits = true;
        hj.limits = new JointLimits { min = -45, max = 0, bounciness = 0, bounceMinVelocity = 0.2f, contactDistance = 0 };

        // ---- 3.3 Grab + lever sound ----
        var leverGrab = (Behaviour)GetOrAdd(lever, grabType);
        SetEnum(leverGrab, "movementType", "VelocityTracking");
        var leverAudio = GetOrAdd<AudioSource>(lever);
        leverAudio.playOnAwake = false; leverAudio.loop = true; leverAudio.spatialBlend = 1f;   // Fix Guide 5.1: Loop on
        leverAudio.clip = LoadAsset<AudioClip>("lever_move t:AudioClip", "lever_move");

        // ---- 3.7 LeverDoorTrigger ----
        var trig = GetOrAdd<LeverDoorTrigger>(lever);
        trig.leverHinge = hj;
        trig.leverAudioSource = leverAudio;
        trig.doorTransform = hinge.transform;
        trig.doorOpenClip = LoadAsset<AudioClip>("door_open t:AudioClip", "door_open");
        trig.doorCloseClip = LoadAsset<AudioClip>("door_close t:AudioClip", "door_close");

        // ---- 4.1 Key ----
        Prim(PrimitiveType.Cube, "KeyStand", new Vector3(0.8f, 0.4f, 0.3f), new Vector3(0.4f, 0.8f, 0.4f), grey);
        var key = Prim(PrimitiveType.Cube, "Key", new Vector3(0.8f, 0.85f, 0.3f), new Vector3(0.04f, 0.08f, 0.04f), yellow);
        var krb = GetOrAdd<Rigidbody>(key);
        krb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        GetOrAdd(key, grabType);

        // ---- 4.2 / 4.3 Socket ----
        var socket = Find("KeySocket") ?? new GameObject("KeySocket");
        socket.transform.position = new Vector3(0.8f, 1.2f, 0.8f);
        var sc = GetOrAdd<SphereCollider>(socket);
        sc.isTrigger = true; sc.radius = 0.1f;
        var sock = GetOrAdd(socket, socketType);
        if (socket.transform.Find("Sphere") == null)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = "Sphere";
            s.transform.SetParent(socket.transform, false);
            s.transform.localScale = Vector3.one * 0.1f;
            UnityEngine.Object.DestroyImmediate(s.GetComponent<SphereCollider>());
            s.GetComponent<Renderer>().sharedMaterial = yellow;
        }

        // ---- 4.4 Key unlocks lever ----
        leverGrab.enabled = false;
        var setEnabled = (UnityAction<bool>)Delegate.CreateDelegate(typeof(UnityAction<bool>), leverGrab,
            typeof(Behaviour).GetProperty("enabled").GetSetMethod());
        WireBool(sock, "selectEntered", setEnabled, true);
        WireBool(sock, "selectExited", setEnabled, false);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        string missing = "";
        if (trig.doorOpenClip == null) missing += " door_open";
        if (trig.doorCloseClip == null) missing += " door_close";
        if (leverAudio.clip == null) missing += " lever_move";
        EditorUtility.DisplayDialog("IN309", "Puzzle room built and scene saved." +
            (missing.Length > 0 ? "\n\nMissing sounds:" + missing + "\nPut them in Assets/Sounds and run the menu again." : ""), "OK");
    }

    // ---------- helpers ----------
    static Type FindXRType(string name) =>
        AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } })
            .FirstOrDefault(t => t.Name == name && t.Namespace != null && t.Namespace.StartsWith("UnityEngine.XR.Interaction.Toolkit"));

    static T LoadAsset<T>(string filter, string exactName) where T : UnityEngine.Object
    {
        foreach (var guid in AssetDatabase.FindAssets(filter))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != exactName) continue;
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
        }
        return null;
    }

    static GameObject Find(string n) => GameObject.Find(n);

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static Component GetOrAdd(GameObject go, Type t)
    {
        var c = go.GetComponent(t);
        return c != null ? c : go.AddComponent(t);
    }

    static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m)
    {
        var go = Find(name) ?? GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (m) go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static Material MakeMat(string name, Color c)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void SetEnum(object target, string prop, string value)
    {
        var p = target.GetType().GetProperty(prop, BindingFlags.Public | BindingFlags.Instance);
        if (p != null && p.PropertyType.IsEnum) p.SetValue(target, Enum.Parse(p.PropertyType, value));
    }

    static void WireBool(Component socket, string evtName, UnityAction<bool> call, bool value)
    {
        var p = socket.GetType().GetProperty(evtName, BindingFlags.Public | BindingFlags.Instance);
        var evt = p?.GetValue(socket) as UnityEventBase;
        if (evt == null) { Debug.LogWarning("IN309: could not find event " + evtName); return; }
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            if (evt.GetPersistentMethodName(i) == "set_enabled") UnityEventTools.RemovePersistentListener(evt, i);
        UnityEventTools.AddBoolPersistentListener(evt, call, value);
        EditorUtility.SetDirty(socket);
    }
}
