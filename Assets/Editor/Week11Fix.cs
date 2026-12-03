// IN309 Week 11 Fix Guide - applies the guide's settings to the puzzle scene.
// Menu: IN309 > Apply Week 11 Fix Guide   (also runnable from the command line with -executeMethod Week11Fix.Run)
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class Week11Fix
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("IN309/Apply Week 11 Fix Guide")]
    public static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);

        var lever = GameObject.Find("Lever");
        var doorHinge = GameObject.Find("DoorHinge");
        var door = GameObject.Find("Door");
        var floor = GameObject.Find("Floor");

        // 5.1 / Other problems: lever must not live on the door. Move it out of DoorHinge.
        lever.transform.SetParent(null, true);

        // 1.2 step 1 + 2.2: Rotation 0,0,90, tutorial scale, beside the door with a 0.3 m+ gap.
        lever.transform.rotation = Quaternion.Euler(0, 0, 90);
        lever.transform.localScale = new Vector3(0.1f, 0.5f, 0.1f);
        lever.transform.position = new Vector3(-1.5f, 1f, 0.1f);

        // 1.2 step 2 + 5.1 step 1: Hinge Joint axis 0,0,1, limits -45/0, Connected Body = None.
        var hj = lever.GetComponent<HingeJoint>();
        hj.connectedBody = null;
        hj.anchor = new Vector3(0, 1, 0);
        hj.axis = new Vector3(0, 0, 1);
        hj.autoConfigureConnectedAnchor = true;
        hj.useLimits = true;
        hj.limits = new JointLimits { min = -45, max = 0, bounciness = 0, bounceMinVelocity = 0.2f, contactDistance = 0 };
        hj.useMotor = false;

        // 1.2 step 3 + 5.1 step 2: gravity off, Freeze Position none, Freeze Rotation X and Y.
        var rb = lever.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;

        // 1.2 step 4: XR Grab Interactable Movement Type = Velocity Tracking (keep it disabled until the key is in).
        var grab = lever.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "XRGrabInteractable");
        var gso = new SerializedObject(grab);
        var mt = gso.FindProperty("m_MovementType");
        mt.enumValueIndex = System.Array.IndexOf(mt.enumNames, "VelocityTracking");
        gso.ApplyModifiedPropertiesWithoutUndo();

        // 4.1 + 5.1 step 3: lever sound = lever_move, Loop on, Play On Awake off, 3D.
        var leverAudio = lever.GetComponent<AudioSource>();
        leverAudio.loop = true;
        leverAudio.playOnAwake = false;
        leverAudio.spatialBlend = 1f;
        if (leverAudio.clip == null)
            leverAudio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/lever_move.wav");

        // 3.2: DoorHinge on the door's edge, rotation 0, scale 1 (already right - enforce anyway).
        doorHinge.transform.rotation = Quaternion.identity;
        doorHinge.transform.localScale = Vector3.one;

        // 4.1: DoorHinge audio - Loop off, Play On Awake off, clip None, 3D. No Audio Source on Door.
        var doorAudio = doorHinge.GetComponent<AudioSource>();
        if (doorAudio == null) doorAudio = doorHinge.AddComponent<AudioSource>();
        doorAudio.loop = false;
        doorAudio.playOnAwake = false;
        doorAudio.clip = null;
        doorAudio.spatialBlend = 1f;
        var stray = door.GetComponent<AudioSource>();
        if (stray != null) Object.DestroyImmediate(stray);

        // DoorHinge only needed a Rigidbody for the lever-on-door joint; remove it.
        var hingeRb = doorHinge.GetComponent<Rigidbody>();
        if (hingeRb != null) Object.DestroyImmediate(hingeRb);

        // 3.2 step 5: Door Transform = DoorHinge.
        var trig = lever.GetComponent<LeverDoorTrigger>();
        trig.leverHinge = hj;
        trig.doorTransform = doorHinge.transform;
        trig.leverAudioSource = leverAudio;

        // 2.2 step 3: floor flat.
        floor.transform.rotation = Quaternion.identity;

        // Materials are URP/Lit: make sure URP is the active pipeline so nothing renders pink.
        if (GraphicsSettings.defaultRenderPipeline == null)
        {
            var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/URP-Balanced.asset");
            if (urp != null) { GraphicsSettings.defaultRenderPipeline = urp; QualitySettings.renderPipeline = urp; }
        }

        EditorSceneManager.MarkSceneDirty(lever.scene);
        EditorSceneManager.SaveScene(lever.scene);
        AssetDatabase.SaveAssets();

        Report(lever, doorHinge, door);
        Debug.Log("IN309FIX movementType=" + new SerializedObject(lever.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "XRGrabInteractable")).FindProperty("m_MovementType").enumNames[new SerializedObject(lever.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "XRGrabInteractable")).FindProperty("m_MovementType").enumValueIndex]);
    }

    static void Report(GameObject lever, GameObject doorHinge, GameObject door)
    {
        var rb = lever.GetComponent<Rigidbody>();
        var hj = lever.GetComponent<HingeJoint>();
        var la = lever.GetComponent<AudioSource>();
        var da = doorHinge.GetComponent<AudioSource>();
        var lc = lever.GetComponent<Collider>().bounds;
        float gapDoor = Gap(lc, door.GetComponent<Collider>().bounds);
        float gapL = Gap(lc, GameObject.Find("WallLeft").GetComponent<Collider>().bounds);
        float gapR = Gap(lc, GameObject.Find("WallRight").GetComponent<Collider>().bounds);
        Debug.Log("IN309FIX lever parent=" + (lever.transform.parent ? lever.transform.parent.name : "none")
            + " pos=" + lever.transform.position + " rot=" + lever.transform.eulerAngles + " scale=" + lever.transform.localScale);
        Debug.Log("IN309FIX hinge axis=" + hj.axis + " connected=" + (hj.connectedBody ? hj.connectedBody.name : "None")
            + " limits=" + hj.limits.min + "/" + hj.limits.max + " gravity=" + rb.useGravity + " constraints=" + rb.constraints);
        Debug.Log("IN309FIX leverAudio loop=" + la.loop + " awake=" + la.playOnAwake + " clip=" + (la.clip ? la.clip.name : "none")
            + " | doorAudio loop=" + da.loop + " awake=" + da.playOnAwake);
        Debug.Log("IN309FIX doorHinge pos=" + doorHinge.transform.position + " scale=" + doorHinge.transform.localScale
            + " door local=" + door.transform.localPosition + " gaps door/wallL/wallR=" + gapDoor.ToString("F2") + "/" + gapL.ToString("F2") + "/" + gapR.ToString("F2"));
    }

    // distance between two AABBs (0 if overlapping)
    static float Gap(Bounds a, Bounds b)
    {
        float dx = Mathf.Max(0, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
        float dy = Mathf.Max(0, Mathf.Max(a.min.y - b.max.y, b.min.y - a.max.y));
        float dz = Mathf.Max(0, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}

public static class Week11FixSelfTest
{
    // Opens the puzzle scene and starts the IN309 self-test (same as menu IN309 > Run Week 11 Self-Test).
    public static void RunFromCommandLine()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool("IN309_RunSelfTest", true);
        EditorApplication.isPlaying = true;
    }
}

public static class Week11FixExport
{
    // Fix Guide 4.2: export Scenes, Scripts and Sounds with dependencies, scene included.
    public static void Export()
    {
        string outPath = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-out").Skip(1).First();
        var roots = new[] { "Assets/Scenes", "Assets/Scripts", "Assets/Sounds", "Assets/Editor", "Assets/XRI", "Assets/Samples/XR Interaction Toolkit/2.6.5/XR Device Simulator" };
        var files = AssetDatabase.FindAssets("", roots).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        // dependencies, but only project assets (never package source under Packages/)
        var all = AssetDatabase.GetDependencies(files, true).Concat(files)
            .Where(p => p.StartsWith("Assets/")).Distinct().ToArray();
        AssetDatabase.ExportPackage(all, outPath, ExportPackageOptions.Default);
        Debug.Log("IN309EXPORT done " + outPath);
    }
}
