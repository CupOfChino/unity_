using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Duel.View;

public static class DuelEditor
{
    const string Arena = "Assets/Scenes/Arena.unity";
    [MenuItem("Duel/Run combat checks")]
    public static void Check()
    {
        Debug.Log("[Duel] "+CombatChecks.Run());
        Debug.Log("[Duel] "+FormChecks.Run());
        Debug.Log("[Duel] Cards: "+CardChecks.Run());
        Debug.Log("[Duel] Keyboard: "+BindingChecks.Run());
        Debug.Log("[Duel] Strategies: "+StrategyChecks.Run());
        Debug.Log("[Duel] Rien: "+RienChecks.Run());
        Debug.Log("[Duel] "+BladeNinjaChecks.Run());
        Duel.View.Stage.VerifyHeart();
        Duel.View.Stage.VerifyRienAudio();
        Duel.View.Stage.VerifyRienTrails();
        Duel.View.Stage.VerifySteel();
        foreach(Duel.Core.Role role in Enum.GetValues(typeof(Duel.Core.Role)))
        {
            var face=Resources.Load<Texture2D>("Duel/Portraits/"+role);
            if(face==null || face.width!=face.height)
                throw new Exception("Missing or non-square fighter portrait for "+role);
        }
        var files = File.ReadAllLines("Docs/Sources.tsv");
        for (int i=1; i<files.Length; i++)
        {
            string target=files[i].Split('\t')[1];
            string path=target.StartsWith("Assets/StreamingAssets/",StringComparison.Ordinal)
                ? target : "Assets/Duel/Resources/Duel/"+target;
            var asset=AssetDatabase.LoadMainAssetAtPath(path);
            if(asset==null) throw new Exception("Missing resource "+path);
        }
        Debug.Log("[Duel] Imported assets verified: "+(files.Length-1));
    }

    public static void Prepare()
    {
        Check();
        var scene=EditorSceneManager.OpenScene(Arena);
        if(UnityEngine.Object.FindFirstObjectByType<DuelRunner>()==null)
        {
            new GameObject("Duel").AddComponent<DuelRunner>();
            EditorSceneManager.SaveScene(scene);
        }
        PlayerSettings.defaultIsNativeResolution=false;
        QualitySettings.vSyncCount=1;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Duel/Build Windows")]
    public static void Build()
    {
        Check();
        var options = new BuildPlayerOptions {
            scenes=new[]{Arena}, target=BuildTarget.StandaloneWindows64,
            locationPathName="Builds/Windows/ProjectDuel.exe", options=BuildOptions.None
        };
        var summary=BuildPipeline.BuildPlayer(options).summary;
        Debug.Log("[Duel] Player build: "+summary.result+" / "+summary.totalSize+" B");
        if(summary.result!=BuildResult.Succeeded) throw new Exception("Player build failed");
    }
    public static void Bootstrap() { Prepare(); Build(); }
}
