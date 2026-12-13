using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProPixelFootball.EditorTools
{
    /// <summary>Builds the main menu scene and sets the scene order (Main Menu first).</summary>
    public static class MainMenuBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Pro Pixel Football/Build Everything", priority = 0)]
        public static void BuildEverything()
        {
            PracticeFieldBuilder.BuildQuiet();
            Build();
            EditorUtility.DisplayDialog("Pro Pixel Football",
                "Main menu and practice field are built.\n\nThe Main Menu scene is open. Press Play to start.", "OK");
        }

        [MenuItem("Pro Pixel Football/Build Main Menu", priority = 3)]
        public static void BuildMenuOnly()
        {
            Build();
            EditorUtility.DisplayDialog("Pro Pixel Football", "Main menu built. Press Play to start.", "OK");
        }

        public static void WindowsDev()
        {
            if (!Application.isBatchMode) throw new System.InvalidOperationException("Batch mode only.");
            PracticeFieldBuilder.BuildQuiet();
            Build();
            Directory.CreateDirectory("Builds/GameDay");
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath, PracticeFieldBuilder.ScenePath },
                "Builds/GameDay/Pro Pixel Football.exe", BuildTarget.StandaloneWindows64, BuildOptions.Development);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new IOException("Windows build: " + report.summary.result);
            Directory.CreateDirectory("Builds/GameDay/Licenses");
            foreach (var path in Directory.GetFiles("docs/licenses", "*.txt"))
                File.Copy(path, "Builds/GameDay/Licenses/" + Path.GetFileName(path), true);
            File.Copy("docs/Game-Day.md", "Builds/GameDay/Game-Day.md", true);
            File.Copy("docs/CREDITS.md", "Builds/GameDay/CREDITS.md", true);
        }

        static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = MenuApp.Bg;
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            new GameObject("Menu").AddComponent<MenuApp>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes();
            Debug.Log("[PPF] Main menu built: " + ScenePath);
        }

        /// <summary>Scene order for the game: Main Menu, then Practice Field.</summary>
        public static void SetBuildScenes()
        {
            var order = new[] { ScenePath, PracticeFieldBuilder.ScenePath };
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in order) if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            foreach (var s in EditorBuildSettings.scenes)
                if (System.Array.IndexOf(order, s.path) < 0 && s.path != "Assets/Scenes/SampleScene.unity") list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }

        [MenuItem("Pro Pixel Football/Open Main Menu", priority = 4)]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) { BuildMenuOnly(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Pro Pixel Football/Open Saves Folder", priority = 20)]
        public static void OpenSaves()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Saves");
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir);
        }
    }
}
