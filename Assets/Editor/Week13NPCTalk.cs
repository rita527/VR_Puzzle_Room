// IN309 Week 13 - NPC with Idle and Talking (like the teacher's project):
// NPC_Animator: Idle (default) <-> Talking, switched by the bool IsTalking,
// and the teacher's "DialogueManager for NPC" fields (player, npc, npcAnimator) filled in.
// Menu: IN309 > Week 13 > Set Up NPC Idle + Talking
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Week13NPCTalk
{
    const string TalkFbx = "Assets/NPC.fbx";
    const string IdleFbx = "Assets/Idle.fbx";
    const string ControllerPath = "Assets/NPC_Animator.controller";

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && System.IO.File.Exists("Temp/in309_npctalk"))
            {
                System.IO.File.Delete("Temp/in309_npctalk");
                SetUp();
            }
        };
    }

    [MenuItem("IN309/Week 13/Set Up NPC Idle + Talking")]
    public static void SetUp()
    {
        // Idle.fbx: Humanoid using the same avatar as NPC.fbx, Loop Time on
        var talkAvatar = AssetDatabase.LoadAllAssetsAtPath(TalkFbx).OfType<Avatar>().First();
        var idle = (ModelImporter)AssetImporter.GetAtPath(IdleFbx);
        idle.animationType = ModelImporterAnimationType.Human;
        idle.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        idle.sourceAvatar = talkAvatar;
        idle.materialImportMode = ModelImporterMaterialImportMode.None;
        idle.SaveAndReimport();
        var ic = idle.defaultClipAnimations;
        foreach (var c in ic) c.loopTime = true;
        idle.clipAnimations = ic;
        idle.SaveAndReimport();

        AnimationClip Clip(string p) => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(a => !a.name.StartsWith("__preview__"));
        var idleClip = Clip(IdleFbx);
        var talkClip = Clip(TalkFbx);

        // NPC_Animator: Idle (orange, default) <-> Talking with the bool IsTalking
        AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle", new Vector3(300, 120, 0));
        sIdle.motion = idleClip;
        var sTalk = sm.AddState("Talking", new Vector3(600, 120, 0));
        sTalk.motion = talkClip;
        sm.defaultState = sIdle;

        var toTalk = sIdle.AddTransition(sTalk);
        toTalk.hasExitTime = false; toTalk.duration = 0.25f;
        toTalk.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");
        var toIdle = sTalk.AddTransition(sIdle);
        toIdle.hasExitTime = false; toIdle.duration = 0.25f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
        AssetDatabase.SaveAssets();

        // Scene: NPC uses the controller; DialogueManager gets player, npc and npcAnimator
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var npc = GameObject.Find("NPC");
        // 3.5: right behind the dialogue box, away from the lever, door and key -> both at x = -0.6
        var canvas = (RectTransform)GameObject.Find("DialogueCanvas").transform;
        canvas.anchoredPosition = new Vector2(-0.6f, canvas.anchoredPosition.y);
        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(npc.transform);
        npc.transform.position = new Vector3(canvas.position.x, 0f, canvas.position.z + 0.35f);
        var anim = npc.GetComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        var dm = GameObject.Find("DialogueCanvas").GetComponent<DialogueManager>();
        dm.player = GameObject.Find("XR Origin (XR Rig)").transform;
        dm.npc = npc.transform;
        dm.npcAnimator = anim;
        dm.interactionDistance = 2f;
        dm.typingSpeed = 0.03f;
        EditorUtility.SetDirty(dm);
        EditorUtility.SetDirty(anim);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("IN309NPCTALK done: idle=" + idleClip.name + " loop=" + idleClip.isLooping + " talk=" + talkClip.name +
                  " states=" + string.Join(",", sm.states.Select(s => s.state.name)) + " default=" + sm.defaultState.name +
                  " distance=" + Vector3.Distance(dm.player.position, dm.npc.position).ToString("F2"));
    }
}
