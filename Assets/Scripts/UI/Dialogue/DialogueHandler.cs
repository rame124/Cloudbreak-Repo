using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueHandler : MonoBehaviour
{
    public static DialogueHandler Instance;

    [Header("Component References")]
    [SerializeField] private TextMeshProUGUI textComponent;
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private HUDSwap hud;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private HarpoonPrompt buttonPrompt;

    [Header("Tutorial Settings")]
    [SerializeField] private bool isTutorial = false;

    [Header("Text Variables")]
    [KinematicCharacterController.ReadOnly]
    [SerializeField] private string[] lines;
    [SerializeField] private TextAsset sceneText;

    [Tooltip("Controls how quickly each letter appears in the dialogue box.")]
    [SerializeField] private float textSpeed;

    [KinematicCharacterController.ReadOnly]
    [SerializeField] private string[] speakers;

    [SerializeField] private float lineDelay;

    [Header("Character portraits")]
    [SerializeField] private CharacterPortrait[] portraits;

    [Header("One off/Repeatable Lines")]
    [SerializeField] private OneLiners boundaryDialogue;
    [SerializeField] private OneLiners waterDialogue;
    [SerializeField] private OneLiners tutorialDialogue;

    private int index;
    private int typingVersion;
    private int lineQueueAmount;

    private bool dialogueInterrupted;
    private bool finishLines;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        textComponent.text = string.Empty;

        dialogueBox.SetActive(false);

        foreach (CharacterPortrait port in portraits)
        {
            port.portrait.SetActive(false);
        }

        lines = SplitText(sceneText.text);
    }

    private string[] SplitText(string text)
    {
        if (text == null)
            return null;

        List<string> dialogueLines = new List<string>();
        List<string> characterNames = new List<string>();

        if (!string.IsNullOrWhiteSpace(text))
        {
            string[] rawlines = text.Split(
                new[] { "\r\n", "\r", "\n" },
                System.StringSplitOptions.RemoveEmptyEntries
            );

            foreach (string rawLine in rawlines)
            {
                string line = rawLine.Trim();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                int closingBracket = line.IndexOf('>');

                if (line.StartsWith("<") && closingBracket > 1)
                {
                    string speaker = line.Substring(
                        1, closingBracket - 1
                    ).Trim();

                    string dialogue = line.Substring(
                        closingBracket + 1
                    ).Trim();

                    characterNames.Add(speaker);
                    dialogueLines.Add(dialogue);
                }
                else
                {
                    characterNames.Add(string.Empty);
                    dialogueLines.Add(line);
                }
            }
        }

        speakers = characterNames.ToArray();

        return dialogueLines.ToArray();
    }

    public void StartDialogue()
    {
        SwapToDialogue();

        index = 0;

        UpdateTutorialPrompt();

        TypeLine(speakers[index], lines[index]);
    }

    private async void TypeLine(string speaker, string dialogue)
    {
        textComponent.text = string.Empty;

        int currentVersion = ++typingVersion;

        UpdatePortrait(speaker);

        foreach (char c in dialogue.ToCharArray())
        {
            if (currentVersion != typingVersion)
                return;

            textComponent.text += c;

            await Awaitable.WaitForSecondsAsync(textSpeed);
        }

        await Awaitable.WaitForSecondsAsync(lineDelay);

        if (currentVersion != typingVersion)
            return;

        dialogueInterrupted = false;

        if (finishLines)
        {
            NextLine();
        }
        else if (lineQueueAmount > 0)
        {
            lineQueueAmount--;
            NextLine();
        }
        else
        {
            CloseDialogue();
        }
    }

    public void PlayLine(string characterName, string dialogueLine)
    {
        SwapToDialogue();

        TypeLine(characterName, dialogueLine);
    }

    public void PlayBoundaryDialogue()
    {
        SwapToDialogue();

        TypeLine(
            boundaryDialogue.characterName,
            boundaryDialogue.DialogueLine
        );
    }

    public void NextLine()
    {
        if (index < lines.Length - 1)
        {
            SwapToDialogue();

            index++;

            UpdateTutorialPrompt();

            textComponent.text = string.Empty;

            TypeLine(speakers[index], lines[index]);
        }
        else
        {
            if (buttonPrompt != null)
                buttonPrompt.HideTutorialPrompt();

            CloseDialogue();

            finishLines = false;
            lineQueueAmount = 0;
        }
    }

    // Show the appropriate button during the tutorial.
    private void UpdateTutorialPrompt()
    {
        if (buttonPrompt == null)
            return;

        buttonPrompt.HideTutorialPrompt();

        // Do not show tutorial buttons in other scenes.
        if (!isTutorial)
            return;

        if (index == 2 || index == 4)
        {
            buttonPrompt.ShowSkillWheelPrompt();
        }
        else if (index == 5)
        {
            buttonPrompt.ShowMountPrompt();
        }
    }

    public void CloseDialogue()
    {

        if (dialogueBox == null)
            return;
        
        // Hide the tutorial prompt when the dialogue closes.
        if (buttonPrompt != null)
        {
            buttonPrompt.HideTutorialPrompt();
        }

        typingVersion++;

        dialogueBox.SetActive(false);

        foreach (CharacterPortrait port in portraits)
        {
            port.portrait.SetActive(false);
        }

        hud.EnableHUDElements();
    }

    public void NewSceneFile(TextAsset newDialogue)
    {
        sceneText = newDialogue;
        index = 0;

        lines = SplitText(sceneText.text);
    }

    private void UpdatePortrait(string speaker)
    {
        foreach (CharacterPortrait character in portraits)
        {
            bool isSpeaking = string.Equals(
                character.characterName,
                speaker,
                StringComparison.OrdinalIgnoreCase
            );

            character.portrait.SetActive(isSpeaking);
        }
    }

    public void QueueLines(int amount) => lineQueueAmount = amount;

    public void PlayWaterDialogue()
    {
        SwapToDialogue();

        TypeLine(
            waterDialogue.characterName,
            waterDialogue.DialogueLine
        );
    }

    public void PlayTutorialDialogue()
    {
        SwapToDialogue();

        TypeLine(
            tutorialDialogue.characterName,
            tutorialDialogue.DialogueLine
        );
    }

    public void ResumeDialogue()
    {
        if (dialogueInterrupted)
        {
            TypeLine(speakers[index], lines[index]);
        }
        else
        {
            CloseDialogue();
        }
    }

    public void FinishLines()
    {
        finishLines = true;

        NextLine();
    }

    private void SwapToDialogue()
    {
        if (!dialogueBox.activeInHierarchy)
        {
            hud.HideHUDElements();

            dialogueBox.SetActive(true);
        }
        else
        {
            dialogueInterrupted = true;
        }
    }
    
    public void SetTutorial(bool value)
    {
        isTutorial = value;

        if (!isTutorial && buttonPrompt != null)
        {
            buttonPrompt.HideTutorialPrompt();
        }
    }
}

[System.Serializable]
public class CharacterPortrait
{
    public string characterName;
    public GameObject portrait;
}

[System.Serializable]
public class OneLiners
{
    public string characterName;
    public string DialogueLine;
}