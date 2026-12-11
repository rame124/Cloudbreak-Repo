using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueHandler))]
public class DialogueTest : Editor
{

    private DialogueHandler targetScript;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        targetScript = (DialogueHandler)target;

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Start Dialogue", GUILayout.Width(125)))
        {
            if(Application.isPlaying)
                targetScript.StartDialogue();
        }

        if (GUILayout.Button("Next Dialogue Line", GUILayout.Width(125)))
        {
            if(Application.isPlaying)
                targetScript.NextLine();
        }

        if (GUILayout.Button("Close Dialogue", GUILayout.Width(125)))
        {
            if(Application.isPlaying)
                targetScript.CloseDialogue();
        }
        
        EditorGUILayout.EndHorizontal();
    }
}
