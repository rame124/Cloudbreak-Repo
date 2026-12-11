using System;
using UnityEngine;
using UnityEditor;
using System.IO;

public class GoapActionCreator : ScriptableWizard
{

    [Tooltip("Name for the new GAction subclass and file.")]
    public string actionName = "NewGoapAction";

    [MenuItem("Assets/Create/GOAP/Action Script", priority = 1)]
    static void CreateWizard()
    {

        ScriptableWizard.DisplayWizard<GoapActionCreator>(
            "Create GOAP Action",
            "Generate");

    }

    private void OnWizardCreate()
    {
        string folder = "Assets/Scripts/Big Boy/GOAP/Actions";

        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        string path = Path.Combine(folder, actionName + ".cs");
        if (File.Exists(path))
        {
            Debug.LogError($"A script name '{actionName}' already exists.");
            return;
        }

        string className = actionName;
        string template =
            "using System.Collections;\n" +
            "using System.Collections.Generic;\n" +
            "using UnityEngine;\n\n" +
            "public class " + className + " : GAction\n" +
            "{\n" +
            "    // Define Preconditions and Effects in Awake()\n" +
            "    void Awake()\n" +
            "    {\n" +
            "        // Example:\n" +
            "        // AddPrecondition(\"someState\", true);\n" +
            "        // AddEffect(\"someOtherState\", true);\n" +
            "    }\n\n" +
            "    public override bool IsAchievable(GameObject agent)\n" +
            "    {\n" +
            "        // Set target dynamically, e.g.:\n" +
            "        // target = GameObject.FindWithTag(\"Player\");\n" +
            "        return target != null;\n" +
            "    }\n\n" +
            "    public override bool Perform(GameObject agent)\n" +
            "    {\n" +
            "        // Implement the action logic here.\n" +
            "        // Return false when action is complete.\n" +
            "        return false;\n" +
            "    }\n\n" +
            "    public override void DoReset()\n" +
            "    {\n" +
            "        target = null;\n" +
            "    }\n\n" +
            "}\n";

        File.WriteAllText(path, template);
        AssetDatabase.Refresh();
        MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
        AssetDatabase.OpenAsset(script);

    }
}
