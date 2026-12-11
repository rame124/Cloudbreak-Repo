using UnityEngine;

public class TrainingDialogueController : MonoBehaviour
{

    public void NextDialogueLine()
    {
        
        DialogueHandler.Instance.NextLine();

    }
    
}
