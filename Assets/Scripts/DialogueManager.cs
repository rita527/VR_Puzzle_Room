using System.Collections;
using UnityEngine;
using TMPro;

[System.Serializable]
public class DialogueLine
{
    public string speaker;
    [TextArea(2, 4)] public string text;
}

public class DialogueManager : MonoBehaviour
{
    [Header("Dialogue")]
    public DialogueLine[] lines;
    public float typingSpeed = 0.03f;

    [Header("UI")]
    public GameObject dialoguePanel;
    public TMP_Text speakerText;
    public TMP_Text dialogueText;
    public TMP_Text nextButtonText;
    public GameObject talkButton;

    [Header("NPC Interaction")]
    public Transform player;
    public Transform npc;
    public Animator npcAnimator;
    public float interactionDistance = 2f;

    private int index = 0;
    private bool typing = false;
    private bool isDialogueActive = false;
    private bool isPlayerNear = false;

    void Start()
    {
        dialoguePanel.SetActive(false);
        talkButton.SetActive(false);
        npcAnimator.SetBool("IsTalking", false);
    }

    void Update()
    {
        // Detect the distance between player and NPC
        float distance = Vector3.Distance(
            player.position,
            npc.position
        );

        isPlayerNear = distance <= interactionDistance;

        if (isPlayerNear)
        {
            // Show the Talk button only when not talking
            talkButton.SetActive(!isDialogueActive);
        }
        else
        {
            // Hide the Talk button when the player leaves
            talkButton.SetActive(false);

            if (isDialogueActive)
            {
                CloseDialogue();
            }
        }
    }

    public void StartDialogue()
    {
        // Prevent dialogue from starting out of range
        if (!isPlayerNear || isDialogueActive)
            return;

        if (lines == null || lines.Length == 0)
            return;

        index = 0;
        isDialogueActive = true;

        dialoguePanel.SetActive(true);
        talkButton.SetActive(false);

        // Start NPC talking animation
        npcAnimator.SetBool("IsTalking", true);

        ShowLine();
    }

    public void Next()
    {
        if (!isDialogueActive)
            return;

        // Show the whole line if still typing
        if (typing)
        {
            StopAllCoroutines();
            dialogueText.maxVisibleCharacters = 99999;
            typing = false;
            return;
        }

        index++;

        if (index < lines.Length)
            ShowLine();
        else
            CloseDialogue();
    }

    void ShowLine()
    {
        speakerText.text = lines[index].speaker;
        dialogueText.text = lines[index].text;

        nextButtonText.text =
            index == lines.Length - 1 ? "Close" : "Next";

        StopAllCoroutines();
        StartCoroutine(TypeLine());
    }

    IEnumerator TypeLine()
    {
        typing = true;

        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();

        int total = dialogueText.textInfo.characterCount;

        for (int i = 0; i <= total; i++)
        {
            dialogueText.maxVisibleCharacters = i;

            yield return new WaitForSeconds(typingSpeed);
        }

        typing = false;
    }

    public void CloseDialogue()
    {
        StopAllCoroutines();

        typing = false;
        isDialogueActive = false;

        dialoguePanel.SetActive(false);

        // Return NPC to Idle animation
        npcAnimator.SetBool("IsTalking", false);

        // Show Talk button only if the player is nearby
        talkButton.SetActive(isPlayerNear);
    }
}
