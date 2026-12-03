// IN309 Week 13 Part 3 - sets up NPC.fbx exactly like slides 3.3 - 3.5.
// Menu: IN309 > Week 13 > Set Up NPC
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Week13NPC
{
    const string FbxPath = "Assets/NPC.fbx";
    const string ControllerPath = "Assets/NPC_Animator.controller";
    const string TexFolder = "Assets/NPC Textures";

    [MenuItem("IN309/Week 13/Set Up NPC")]
    public static void SetUp()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
        if (importer == null) { Debug.LogError("IN309NPC NPC.fbx not found in Assets"); return; }

        // 3.3 step 2: Rig -> Humanoid
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();

        // 3.3 step 3: Animation -> Loop Time
        var clips = importer.defaultClipAnimations;
        foreach (var c in clips) { c.loopTime = true; }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();

        // 3.3 step 4: Materials -> Extract Textures (and "Fix now" for normal maps)
        if (!AssetDatabase.IsValidFolder(TexFolder)) AssetDatabase.CreateFolder("Assets", "NPC Textures");
        importer.ExtractTextures(TexFolder);
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexFolder }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p).ToLower().Contains("normal"))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            }
        }
        importer.SaveAndReimport();

        // 3.4: NPC_Animator with the mixamo.com clip as the default (orange) state
        var clip = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>()
            .First(a => !a.name.StartsWith("__preview__"));
        AssetDatabase.DeleteAsset(ControllerPath);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var sm = controller.layers[0].stateMachine;
        var state = sm.AddState(clip.name.Replace(".", "_"));   // mixamo.com -> mixamo_com, like Unity does
        state.motion = clip;
        sm.defaultState = state;
        AssetDatabase.SaveAssets();

        // 3.5: NPC in the room, on the floor, right behind the dialogue box, facing the player
        if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/SampleScene.unity")
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var old = GameObject.Find("NPC");
        if (old) Object.DestroyImmediate(old);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var npc = (GameObject)PrefabUtility.InstantiatePrefab(model);
        npc.name = "NPC";
        var dialogue = GameObject.Find("DialogueCanvas");
        var behind = dialogue ? dialogue.transform.position + new Vector3(0, 0, 0.35f) : new Vector3(0, 0, 0.65f);
        npc.transform.position = new Vector3(behind.x, 0f, behind.z);
        npc.transform.rotation = Quaternion.Euler(0, 180, 0);   // face the player (-Z)
        npc.transform.localScale = Vector3.one;

        var animator = npc.GetComponent<Animator>();
        if (animator == null) animator = npc.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;   // stays on its spot

        EditorSceneManager.MarkSceneDirty(npc.scene);
        EditorSceneManager.SaveScene(npc.scene);

        var r = npc.GetComponentsInChildren<Renderer>();
        var b = r.Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
        // 3.5: "also the scale if the character is too big" -> about 1.75 m tall
        npc.transform.localScale = Vector3.one * (1.75f / b.size.y);
        b = r.Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
        PlayerSettings.runInBackground = true;   // keep Play running when the Unity window is not in front
        EditorSceneManager.MarkSceneDirty(npc.scene);
        EditorSceneManager.SaveScene(npc.scene);
        AssetDatabase.SaveAssets();
        // Like the teacher's project: Idle <-> Talking with IsTalking (needs Assets/Idle.fbx)
        if (AssetImporter.GetAtPath("Assets/Idle.fbx") != null) Week13NPCTalk.SetUp();
        Debug.Log("IN309NPC done: clip=" + clip.name + " loop=" + clip.isLooping + " humanoid=" + (animator.avatar != null && animator.avatar.isHuman)
                  + " pos=" + npc.transform.position + " scale=" + npc.transform.localScale.x.ToString("F3") + " height=" + b.size.y.ToString("F2") + " textures=" +
                  AssetDatabase.FindAssets("t:Texture2D", new[] { TexFolder }).Length);
    }
}
