using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HealthSystem))]
public class HealthTest : Editor
{

    private HealthSystem targetScript;

    public override void OnInspectorGUI()
    {

        DrawDefaultInspector();

        targetScript = (HealthSystem)target;
        
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Deal 20 Damage",GUILayout.Width(100)))
        {
            if (Application.isPlaying)
                targetScript.TakeDamage(20, false, false);
        }

        EditorGUILayout.EndHorizontal();
        
    }

}
