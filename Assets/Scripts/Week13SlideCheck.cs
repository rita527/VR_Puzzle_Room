// IN309 Week 13 - checks every step of the slides, then clicks the buttons with the real controller ray
// (the right controller is aimed at the button and "UI Press" is pressed, like the left mouse in the simulator).
// Started from menu IN309 > Week 13 > Slide Check.
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class Week13SlideCheck : MonoBehaviour
{
    int pass, fail;
    public bool done;

    void Check(bool ok, string what)
    {
        if (ok) { pass++; Debug.Log("IN309SLIDE PASS: " + what); }
        else { fail++; Debug.LogError("IN309SLIDE FAIL: " + what); }
    }

    static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.15f;
    static readonly Color Sky = new Color(0.53f, 0.81f, 0.98f);
    static readonly Color DarkBlue = new Color(0.07f, 0.11f, 0.28f);

    T Get<T>(Transform root, string path) where T : Component
    {
        var t = root.Find(path);
        return t ? t.GetComponent<T>() : null;
    }

    bool StyledPanel(Image img, Color color) =>
        img && img.sprite && img.sprite.name == "UISprite" && img.type == Image.Type.Sliced && Near(img.color, color);

    bool HasBlueOutline(Component c)
    {
        var o = c ? c.GetComponent<Outline>() : null;
        return o && Near(o.effectColor, Sky) && o.effectDistance == new Vector2(20, -20);
    }

    bool SlideColors(Button b) =>
        b && Near(b.colors.normalColor, Color.white) && Near(b.colors.highlightedColor, Sky) &&
        b.colors.pressedColor.g > b.colors.pressedColor.r && b.colors.pressedColor.g > b.colors.pressedColor.b;

    bool Size(Component c, float w, float h)
    {
        var rt = c ? (RectTransform)c.transform : null;
        return rt && Mathf.Abs(rt.rect.width - w) < 1 && Mathf.Abs(rt.rect.height - h) < 1;
    }

    bool CallsMethod(Button b, Object target, string method) =>
        b && Enumerable.Range(0, b.onClick.GetPersistentEventCount())
            .Any(i => b.onClick.GetPersistentTarget(i) == target && b.onClick.GetPersistentMethodName(i) == method);

    IEnumerator Start()
    {
        yield return new WaitForSeconds(0.5f);

        // ---------- 1.1 ----------
        var welcome = GameObject.Find("WelcomeCanvas");
        var es = FindObjectOfType<EventSystem>();
        Check(welcome && welcome.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace && welcome.GetComponent<TrackedDeviceGraphicRaycaster>(),
              "1.1 WelcomeCanvas is an XR UI Canvas");
        Check(es && es.GetComponents<BaseInputModule>().Length == 1 && es.GetComponent<XRUIInputModule>(),
              "1.1 EventSystem keeps only Event System + XR UI Input Module");
        var cam = Camera.main.transform;
        Check(welcome && Vector3.Dot(welcome.transform.forward, welcome.transform.position - cam.position) > 0,
              "1.1 WelcomeCanvas front side faces the room");

        // ---------- 1.2 ----------
        var w = welcome.transform;
        var bg = Get<Image>(w, "Background");
        Check(StyledPanel(bg, DarkBlue) && Size(bg, ((RectTransform)w).rect.width, ((RectTransform)w).rect.height),
              "1.2 Background fills the canvas, UISprite, Sliced, dark blue");
        Check(HasBlueOutline(bg), "1.2 Background Outline sky blue, distance 20, -20");

        // ---------- 1.3 ----------
        var title = Get<TMP_Text>(w, "Title");
        Check(title && title.fontSize == 64 && (title.fontStyle & FontStyles.Bold) != 0 &&
              title.horizontalAlignment == HorizontalAlignmentOptions.Center && Near(title.color, Sky) &&
              title.text == "Welcome to the VR Puzzle Room!", "1.3 Title: 64, Bold, Center, sky blue, right text");
        var body = Get<TMP_Text>(w, "Body");
        Check(body && body.fontSize == 40 && body.horizontalAlignment == HorizontalAlignmentOptions.Left && Near(body.color, Color.white) &&
              body.text.Contains("Here's how to play:") && body.text.Contains("Tab: switch between head and hands") &&
              body.text.Contains("W, A, S, D: walk around") && body.text.Contains("G: grab the key or the lever") &&
              body.text.Contains("Put the key in the yellow lock, then pull the lever to open the door."),
              "1.3 Body: 40, Left, white, all how-to-play lines");

        // ---------- 1.4 ----------
        var close = Get<Button>(w, "CloseButton");
        var closeText = close ? close.GetComponentInChildren<TMP_Text>() : null;
        Check(Size(close, 300, 100) && close.transform.localPosition.y < body.transform.localPosition.y, "1.4 CloseButton 300 x 100, below the body");
        Check(SlideColors(close), "1.4 CloseButton colors: White / Sky Blue / Green");
        Check(closeText && closeText.text == "Got it!" && closeText.fontSize == 40 && (closeText.fontStyle & FontStyles.Bold) != 0,
              "1.4 Button text Got it!, 40, Bold");
        Check(close.onClick.GetPersistentEventCount() == 1 && close.onClick.GetPersistentTarget(0) == welcome &&
              close.onClick.GetPersistentMethodName(0) == "SetActive", "1.4 On Click: WelcomeCanvas > GameObject.SetActive (unticked)");

        // ---------- 2.2 ----------
        var dc = GameObject.Find("DialogueCanvas");
        var d = dc.transform;
        Check(dc.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace && dc.GetComponent<TrackedDeviceGraphicRaycaster>(),
              "2.2 DialogueCanvas is an XR UI Canvas");
        Check(((RectTransform)d).rect.width > ((RectTransform)d).rect.height * 2, "2.2 DialogueCanvas is a wide box");
        var panel = Get<Image>(d, "DialoguePanel");
        Check(StyledPanel(panel, DarkBlue) && Mathf.Approximately(panel.pixelsPerUnitMultiplier, 0.25f) &&
              Size(panel, ((RectTransform)d).rect.width, ((RectTransform)d).rect.height), "2.2 DialoguePanel fills, UISprite, Sliced, Multiplier 0.25, dark blue");
        Check(HasBlueOutline(panel), "2.2 DialoguePanel Outline sky blue");

        // ---------- 2.3 ----------
        var tag = Get<Image>(d, "DialoguePanel/SpeakerTag");
        Check(Size(tag, 360, 80) && StyledPanel(tag, Sky), "2.3 SpeakerTag 360 x 80, UISprite, Sliced, sky blue");
        var speaker = Get<TMP_Text>(d, "DialoguePanel/SpeakerTag/SpeakerText");
        Check(speaker && speaker.fontSize == 36 && (speaker.fontStyle & FontStyles.Bold) != 0 &&
              speaker.horizontalAlignment == HorizontalAlignmentOptions.Center && Near(speaker.color, Color.black), "2.3 SpeakerText 36, Bold, Center, black");
        var dtext = Get<TMP_Text>(d, "DialoguePanel/DialogueText");
        Check(dtext && dtext.fontSize == 40 && dtext.horizontalAlignment == HorizontalAlignmentOptions.Left && Near(dtext.color, Color.white),
              "2.3 DialogueText 40, Left, white");

        // ---------- 2.4 ----------
        var next = Get<Button>(d, "DialoguePanel/NextButton");
        var nextText = next.GetComponentInChildren<TMP_Text>();
        Check(Size(next, 260, 80) && nextText.fontSize == 36, "2.4 NextButton 260 x 80, text size 36");
        var talk = Get<Button>(d, "TalkButton");
        var talkText = talk.GetComponentInChildren<TMP_Text>(true);
        Check(talk.transform.parent == d && Size(talk, 420, 60) && talkText.text == "Talk to the Guide" && talkText.fontSize == 40 &&
              talk.transform.localPosition.y > ((RectTransform)d).rect.height / 2, "2.4 TalkButton on the canvas, above the panel, 420 x 60, Talk to the Guide, 40");
        Check(SlideColors(next) && SlideColors(talk), "2.4 Both buttons: White / Sky Blue / Green");

        // ---------- 2.5 / 2.6 ----------
        var dm = dc.GetComponent<DialogueManager>();
        Check(dm != null, "2.5 DialogueManager is on DialogueCanvas");
        Check(dm.dialoguePanel == panel.gameObject && dm.speakerText == speaker && dm.dialogueText == dtext &&
              dm.nextButtonText == nextText && dm.talkButton == talk.gameObject, "2.6 All five fields filled correctly");
        Check(Mathf.Approximately(dm.typingSpeed, 0.03f), "2.6 Typing Speed 0.03");
        Check(dm.player && dm.player.name == "XR Origin (XR Rig)" && dm.npc && dm.npc.name == "NPC" && dm.npcAnimator == (dm.npc ? dm.npc.GetComponent<Animator>() : null) &&
              Mathf.Approximately(dm.interactionDistance, 2f), "NPC version: Player, Npc, Npc Animator filled, Interaction Distance 2");

        // ---------- 2.7 ----------
        Check(dm.lines.Length >= 4 && dm.lines.All(l => !string.IsNullOrEmpty(l.speaker) && !string.IsNullOrEmpty(l.text)) &&
              dm.lines[0].text == "Hi! Welcome to the VR Puzzle Room.", "2.7 Lines: 4, each with Speaker and Text");

        // ---------- 2.8 ----------
        Check(CallsMethod(next, dm, "Next"), "2.8 NextButton On Click: DialogueManager.Next ()");
        Check(CallsMethod(talk, dm, "StartDialogue"), "2.8 TalkButton On Click: DialogueManager.StartDialogue ()");

        // ---------- 3.3 - 3.5 ----------
        var npc = GameObject.Find("NPC");
        var anim = npc ? npc.GetComponent<Animator>() : null;
        Check(anim && anim.avatar && anim.avatar.isHuman, "3.3 NPC rig is Humanoid");
        Check(anim && anim.runtimeAnimatorController && anim.runtimeAnimatorController.name == "NPC_Animator", "3.5 Animator Controller: NPC_Animator");
        Check(anim && anim.runtimeAnimatorController.animationClips.Count(c => c.name == "mixamo.com" && c.isLooping) == 2, "3.3/3.4 Idle and Talking clips, both Loop Time on");
        Check(anim && anim.parameters.Any(p => p.name == "IsTalking" && p.type == AnimatorControllerParameterType.Bool), "Animator has the bool IsTalking");
        Check(anim && anim.GetCurrentAnimatorStateInfo(0).IsName("Idle") && !anim.GetBool("IsTalking"), "NPC starts in Idle (IsTalking off)");
        Check(npc && Mathf.Abs(npc.transform.position.y) < 0.01f, "3.5 NPC on the floor (Y = 0)");
        Check(npc && Vector3.Dot(npc.transform.forward, cam.position - npc.transform.position) > 0, "3.5 NPC faces the player");
        float away = new[] { "Lever", "DoorHinge", "Key", "KeySocket" }.Select(GameObject.Find).Where(g => g)
            .Min(g => Vector2.Distance(new Vector2(g.transform.position.x, g.transform.position.z), new Vector2(npc.transform.position.x, npc.transform.position.z)));
        Check(away > 0.8f, "3.5 NPC away from the lever, door and key (" + away.ToString("F1") + " m)");
        Check(npc.transform.position.z > d.position.z && Mathf.Abs(npc.transform.position.x - d.position.x) < 0.5f, "3.5 NPC right behind the dialogue box");
        var r = npc.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
        Check(r.size.y > 1.4f && r.size.y < 2.1f, "3.5 NPC is human size (" + r.size.y.ToString("F2") + " m)");

        // ---------- Checklist with the real controller ray ----------
        var right = GameObject.Find("Right Controller")?.GetComponent<ActionBasedController>();
        var ray = right ? right.GetComponentInChildren<XRRayInteractor>() : null;
        Check(ray != null && ray.enableUIInteraction, "Right controller has a ray that can use UI");
        if (ray == null) { Finish(); yield break; }

        right.enableInputTracking = false;   // hold the controller still, aimed by this test
        right.enableInputActions = false;    // "UI Press" (left mouse) is pressed by this test

        Check(anim.GetCurrentAnimatorStateInfo(0).IsName("Idle") && anim.GetCurrentAnimatorStateInfo(0).normalizedTime > 0, "Checklist: the NPC stands and plays Idle");
        Check(!dm.dialoguePanel.activeSelf && talk.gameObject.activeSelf, "On Play: panel hidden, Talk to the Guide shows (player is near the NPC)");

        // Walk away -> Talk button hides; come back -> it shows again
        var rig = dm.player;
        var start = rig.position;
        rig.position = start + new Vector3(0, 0, -2.5f);
        yield return new WaitForSeconds(0.5f);
        Check(!talk.gameObject.activeSelf, "Far from the NPC: Talk to the Guide hides");
        rig.position = start;
        yield return new WaitForSeconds(0.5f);
        Check(talk.gameObject.activeSelf, "Back near the NPC: Talk to the Guide shows again");

        yield return Aim(right, ray, close.transform);
        Check(Highlighted(close), "Checklist: Got it! turns blue when the ray points at it");
        yield return Press(right);
        Check(!welcome.activeSelf, "Checklist: Got it! (ray + left mouse) closes the Welcome panel");

        yield return Aim(right, ray, talk.transform);
        Check(Highlighted(talk), "Checklist: Talk to the Guide turns blue when the ray points at it");
        yield return Press(right);
        Check(dm.dialoguePanel.activeSelf && !talk.gameObject.activeSelf && Typing(dm), "Talk to the Guide (ray click) opens the dialogue and the text types itself");
        yield return new WaitForSeconds(0.6f);
        Check(anim.GetBool("IsTalking") && anim.GetCurrentAnimatorStateInfo(0).IsName("Talking"), "While talking the NPC plays Talking (IsTalking on)");

        yield return new WaitUntil(() => !Typing(dm));
        yield return Aim(right, ray, next.transform);
        Check(Highlighted(next), "Checklist: Next turns blue when the ray points at it");
        Check(nextText.text == "Next", "Button says Next on line 1");
        for (int i = 0; i < 12 && dm.dialoguePanel.activeSelf; i++)
        {
            if (nextText.text == "Close") Check(true, "Last line: the button says Close");
            yield return Press(right);
            yield return new WaitForSeconds(0.6f);
        }
        Check(!dm.dialoguePanel.activeSelf && talk.gameObject.activeSelf, "Checklist: Next goes through the lines, Close hides it, Talk to the Guide comes back");
        yield return new WaitForSeconds(0.6f);
        Check(!anim.GetBool("IsTalking") && anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "After Close the NPC goes back to Idle");

        yield return Aim(right, ray, talk.transform);
        yield return Press(right);
        Check(dm.dialoguePanel.activeSelf && !talk.gameObject.activeSelf, "Talk to the Guide starts the dialogue again");
        yield return new WaitForSeconds(1.5f);
        dm.CloseDialogue();

        foreach (var st in FindObjectsOfType<XRTransformStabilizer>(true)) st.enabled = true;
        right.enableInputTracking = true;
        right.enableInputActions = true;
        Finish();
    }

    void Finish()
    {
        if (fail == 0) Debug.Log("IN309SLIDE RESULT: ALL " + pass + " SLIDE CHECKS PASSED");
        else Debug.LogError("IN309SLIDE RESULT: " + fail + " FAILED, " + pass + " passed");
        done = true;
    }

    public int failed => fail;

    static bool Typing(DialogueManager dm) =>
        (bool)typeof(DialogueManager).GetField("typing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(dm);

    static bool Highlighted(Selectable s)
    {
        var p = typeof(Selectable).GetProperty("currentSelectionState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return p.GetValue(s).ToString() == "Highlighted";
    }

    // Puts the controller a bit in front of the head, right hand side, and turns it so the ray hits the button.
    IEnumerator Aim(ActionBasedController c, XRRayInteractor ray, Transform target)
    {
        var cam = Camera.main.transform;
        var origin = ray.rayOriginTransform ? ray.rayOriginTransform : ray.transform;
        // The ray starts at "Right Controller Stabilized", which smooths the hand movement; switch the smoothing off while aiming.
        var stab = origin.GetComponent<XRTransformStabilizer>();
        if (stab) stab.enabled = false;
        c.transform.position = cam.position + cam.right * 0.2f - cam.up * 0.25f + cam.forward * 0.2f;
        c.transform.rotation = Quaternion.LookRotation(target.position - c.transform.position);
        origin.SetPositionAndRotation(c.transform.position, c.transform.rotation);
        yield return new WaitForSeconds(0.8f);
        bool ui = ray.TryGetCurrentUIRaycastResult(out var hit);
        Debug.Log("IN309SLIDE DEBUG aim " + target.name + ": origin=" + origin.name + " fwd=" + origin.forward.ToString("F2") +
                  " uiHit=" + (ui && hit.gameObject ? hit.gameObject.name : "-"));
    }

    // Left mouse in the simulator = UI Press on the controller.
    IEnumerator Press(ActionBasedController c)
    {
        var s = c.currentControllerState;
        s.uiPressInteractionState.SetFrameState(true);
        yield return null; yield return null; yield return new WaitForSeconds(0.15f);
        s.uiPressInteractionState.SetFrameState(false);
        yield return null; yield return null;
        yield return new WaitForSeconds(0.3f);
    }
}
