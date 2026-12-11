using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemySpawner))]
public class TestSpawner : Editor
{

    private EnemySpawner enemySpawner;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        enemySpawner = (EnemySpawner)target;

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Spawn Enemy", GUILayout.Width(100)))
        {
            if(Application.isPlaying)
                enemySpawner.SpawnEnemy();
        }
        
        EditorGUILayout.EndHorizontal();
    }
}
