// IN309 Week 13 - builds Part 1 (Welcome panel) and Part 2 (Dialogue system) exactly like the slides.
// Menu: IN309 > Week 13 > Build UI & Dialogue
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class Week13Build
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    
    static readonly Color DarkBlue = new Color(0.07f, 0.11f, 0.28f, 0.95f);
    static readonly Color SkyBlue = new Color(0.53f, 0.81f, 0.98f, 1f);
    static readonly Color Green = new Color(0.30f, 0.80f, 0.35f, 1f);

    static Sprite uiSprite;
    static TMP_FontAsset font;

    [MenuItem("IN309/Week 13/Build UI & Dialogue")]
    public static void Build()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        font = TMP_Settings.defaultFontAsset;

        foreach (var n in new[] { "WelcomeCanvas", "DialogueCanvas", "EventSystem" })
        {
            var old = GameObject.Find(n);
            if (old) Object.DestroyImmediate(old);
        }

        // 1.1 EventSystem: only Event System + XR UI Input Module
        new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));

        BuildWelcome();
        BuildDialogue();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("IN309W13 build done");
    }

    // ---------------- Part 1 ----------------
    static void BuildWelcome()
    {
        // 1.1 XR UI Canvas on the free part of the right wall, front facing the room
        var canvas = MakeXRCanvas("WelcomeCanvas", new Vector2(1400, 1000), new Vector3(2.75f, 1.15f, 0.88f));

        // 1.2 Background
        var bg = Panel("Background", canvas.transform, DarkBlue, 0.25f);
        Stretch(bg.rectTransform);
        AddOutline(bg.gameObject);

        // 1.3 Title + Body
        var title = Text("Title", canvas.transform, "Welcome to the VR Puzzle Room!", 64, FontStyles.Bold, TextAlignmentOptions.Center, SkyBlue);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(1300, 120), new Vector2(0, -110));

        string b = font != null && font.HasCharacter('•') ? "•" : "-";
        var body = Text("Body", canvas.transform,
            "Here's how to play:\n" +
            b + " Tab: switch between head and hands\n" +
            b + " W, A, S, D: walk around\n" +
            b + " G: grab the key or the lever\n" +
            b + " Put the key in the yellow lock, then pull the lever to open the door.",
            40, FontStyles.Normal, TextAlignmentOptions.TopLeft, Color.white);
        Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1200, 520), new Vector2(0, 20));

        // 1.4 Got it! button closes the panel
        var close = MakeButton("CloseButton", canvas.transform, "Got it!", 40, true, new Vector2(300, 100));
        Place((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(300, 100), new Vector2(0, 110));
        UnityEventTools.AddBoolPersistentListener(close.onClick, canvas.gameObject.SetActive, false);
    }

    // ---------------- Part 2 ----------------
    static void BuildDialogue()
    {
        // 2.2 Dialogue canvas: wide box in front of the player start (a bit left, so the NPC behind it is away from the door and key)
        var canvas = MakeXRCanvas("DialogueCanvas", new Vector2(1400, 420), new Vector3(-0.6f, 1.3f, 0.3f));

        var panel = Panel("DialoguePanel", canvas.transform, DarkBlue, 0.25f);
        Stretch(panel.rectTransform);
        AddOutline(panel.gameObject);

        // 2.3 Speaker tag + text
        var tag = Panel("SpeakerTag", panel.transform, SkyBlue, 0.25f);
        Place(tag.rectTransform, new Vector2(0, 1), new Vector2(360, 80), new Vector2(230, -10));
        var speaker = Text("SpeakerText", tag.transform, "Guide", 36, FontStyles.Bold, TextAlignmentOptions.Center, Color.black);
        Stretch(speaker.rectTransform);

        var dialogue = Text("DialogueText", panel.transform, "", 40, FontStyles.Normal, TextAlignmentOptions.TopLeft, Color.white);
        var drt = dialogue.rectTransform;
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
        drt.offsetMin = new Vector2(60, 110); drt.offsetMax = new Vector2(-60, -80);

        // 2.4 Next (in the panel) and Talk (outside the panel, on the canvas)
        var next = MakeButton("NextButton", panel.transform, "Next", 36, false, new Vector2(260, 80));
        Place((RectTransform)next.transform, new Vector2(1, 0), new Vector2(260, 80), new Vector2(-170, 65));

        var talk = MakeButton("TalkButton", canvas.transform, "Talk to the Guide", 40, false, new Vector2(420, 60));
        Place((RectTransform)talk.transform, new Vector2(0.5f, 1), new Vector2(420, 60), new Vector2(0, 60));

        // 2.5 / 2.6 DialogueManager on the canvas, fields filled
        var dm = canvas.gameObject.AddComponent<DialogueManager>();
        dm.dialoguePanel = panel.gameObject;
        dm.speakerText = speaker;
        dm.dialogueText = dialogue;
        dm.nextButtonText = next.GetComponentInChildren<TMP_Text>();
        dm.talkButton = talk.gameObject;
        dm.typingSpeed = 0.03f;

        // 2.7 Lines
        dm.lines = new[]
        {
            Line("Guide", "Hi! Welcome to the VR Puzzle Room."),
            Line("Guide", "The door is locked. To open it, you need the lever."),
            Line("Guide", "But the lever only works when the key is in the yellow lock."),
            Line("Guide", "Find the key, put it in the lock and pull the lever. Good luck!"),
        };

        // 2.8 Buttons
        UnityEventTools.AddPersistentListener(next.onClick, dm.Next);
        UnityEventTools.AddPersistentListener(talk.onClick, dm.StartDialogue);
        talk.gameObject.SetActive(false);   // shown again after Close
    }

    // ---------------- helpers ----------------
    static Canvas MakeXRCanvas(string name, Vector2 size, Vector3 pos)
    {
        // Same components as Hierarchy > XR > UI Canvas (the ray can click it)
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        c.worldCamera = Camera.main;
        go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 10;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.position = pos;
        rt.rotation = Quaternion.identity;          // front faces the room (-Z)
        rt.localScale = Vector3.one * 0.001f;       // 1 pixel = 1 mm
        return c;
    }

    static Image Panel(string name, Transform parent, Color color, float multiplier)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = uiSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = multiplier;
        img.color = color;
        return img;
    }

    static void AddOutline(GameObject go)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = SkyBlue;
        o.effectDistance = new Vector2(20, -20);
    }

    static TextMeshProUGUI Text(string name, Transform parent, string text, float size, FontStyles style, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = color;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(string name, Transform parent, string label, float size, bool bold, Vector2 dim)
    {
        var img = Panel(name, parent, Color.white, 1f);
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = SkyBlue;
        cb.pressedColor = Green;
        cb.selectedColor = Color.white;
        btn.colors = cb;
        ((RectTransform)img.transform).sizeDelta = dim;

        var t = Text("Text (TMP)", img.transform, label, size, bold ? FontStyles.Bold : FontStyles.Normal,
            TextAlignmentOptions.Center, new Color(0.15f, 0.15f, 0.2f));
        Stretch(t.rectTransform);
        return btn;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    static DialogueLine Line(string s, string t) => new DialogueLine { speaker = s, text = t };

    // Command line (batchmode): import TMP Essentials (first time only).
    public static void ImportTMPEssentials()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) { Debug.Log("IN309W13 TMP already there"); return; }
        AssetDatabase.ImportPackage("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage", false);
        AssetDatabase.Refresh();
        Debug.Log("IN309W13 TMP imported: " + AssetDatabase.IsValidFolder("Assets/TextMesh Pro"));
    }
}

public static class Week13Open
{
    // Command line: open the puzzle scene and press Play (no demo), so the player can try the simulator.
    public static void OpenAndPlay()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        EditorApplication.isPlaying = true;
    }
}

public static class FullRun
{
    const string Flag = "IN309_FullRun";

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && System.IO.File.Exists("Temp/in309_fullrun"))
            {
                System.IO.File.Delete("Temp/in309_fullrun");
                Run();
            }
        };
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
            {
                SessionState.SetBool(Flag, false);
                new GameObject("FullRunTest").AddComponent<FullRunTest>();
            }
        };
    }

    [MenuItem("IN309/Run Full Test")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        SessionState.SetBool(Flag, true);
        EditorApplication.isPlaying = true;
    }
}

public static class Week13SlideCheckMenu
{
    const string Flag = "IN309_SlideCheck";

    [InitializeOnLoadMethod]
    static void Hook()
    {
        // Also starts when the file Temp/in309_slidecheck exists (used to run it from outside Unity).
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && System.IO.File.Exists("Temp/in309_slidecheck"))
            {
                System.IO.File.Delete("Temp/in309_slidecheck");
                Run();
            }
        };
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
            {
                SessionState.SetBool(Flag, false);
                new GameObject("Week13SlideCheck").AddComponent<Week13SlideCheck>();
            }
        };
    }

    // Plays the scene that is open (nothing is saved or reloaded) and checks every slide step.
    [MenuItem("IN309/Week 13/Slide Check")]
    public static void Run()
    {
        SessionState.SetBool(Flag, true);
        EditorApplication.isPlaying = true;
    }
}
