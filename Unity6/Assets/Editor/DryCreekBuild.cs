using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using DryCreek;

[InitializeOnLoad]
public static class DryCreekBuild
{
    const string Scene = "Assets/Scenes/Ranch.unity";
    static RanchView preview;

    static DryCreekBuild()
    {
        if(Application.isBatchMode) return;
        EditorApplication.delayCall += ShowRanch;
        EditorSceneManager.sceneOpened += (_,__) => ShowRanch();
        EditorSceneManager.sceneClosing += (_,__) => ClosePreview();
        AssemblyReloadEvents.beforeAssemblyReload += ClosePreview;
        EditorApplication.playModeStateChanged += change => {
            if(change == PlayModeStateChange.ExitingEditMode) ClosePreview();
            if(change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += ShowRanch;
        };
    }

    static void ClosePreview()
    {
        preview?.Dispose();
        preview=null;
    }

    // Preview only. The running scene draws from the actual saved ranch.
    static void ShowRanch()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || preview!=null) return;
        var game=UnityEngine.Object.FindAnyObjectByType<RanchGame>();
        if(!game || game.gameObject.scene.path!=Scene) return;
        preview=new RanchView(game.GetComponent<Camera>(),RanchState.Start(),true);
        SceneView.RepaintAll();
    }

    [MenuItem("Dry Creek/Open ranch")]
    public static void OpenRanch()
    {
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(Scene);
    }

    [MenuItem("Dry Creek/Build Windows player")]
    public static void Windows()
    {
        ClosePreview();
        try
        {
            // Pass -buildFolder to build beside a copy that is still running.
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-buildFolder");
            string folder=at>=0 && at+1<args.Length?args[at+1]:"Builds/Frontier";
            Directory.CreateDirectory(folder);
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{Scene},locationPathName=folder+"/Dry Creek.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            });
            if(result.summary.result!=BuildResult.Succeeded)
                throw new Exception("Build failed: "+result.summary.totalErrors+" errors.");
            Debug.Log("Dry Creek Windows player built.");
        }
        finally { if(!Application.isBatchMode) EditorApplication.delayCall += ShowRanch; }
    }
}
