using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DragonMovement))]
public class DragonMovementTest : Editor
{

    private DragonMovement targetScript;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        
        if (GUILayout.Button("Toggle Ridden",GUILayout.Width(100)))
        {
            if (Application.isPlaying)
                DragonMovement.DragonRidden(!DragonMovement.IsBeingRidden);
        }
        
        EditorGUILayout.EndHorizontal();
    }
}
