using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProPixelFootball.EditorTools
{
    /// <summary>
    /// Menu: Pro Pixel Football > Build Practice Field
    /// Generates the pixel-art field and goal posts, then builds and opens the PracticeField scene.
    /// Safe to run again at any time; it rebuilds everything from code.
    /// </summary>
    public static class PracticeFieldBuilder
    {
        const string SpriteFolder = "Assets/Sprites/Field";
        const string FieldPath = SpriteFolder + "/PracticeField.png";
        const string GoalPostNearPath = SpriteFolder + "/GoalPostNear.png";
        const string GoalPostFarPath = SpriteFolder + "/GoalPostFar.png";
        const string PlayerFolder = "Assets/Sprites/Players";
        const string OffensePath = PlayerFolder + "/Placeholder_Home_Back.png";
        const string DefensePath = PlayerFolder + "/Placeholder_Away_Front.png";
        const string ScenePath = "Assets/Scenes/PracticeField.unity";

        [MenuItem("Pro Pixel Football/Build Practice Field", priority = 1)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets/Sprites");
            EnsureFolder(SpriteFolder);
            EnsureFolder("Assets/Scenes");

            // 1. Paint the art.
            var field = FieldPainter.PaintField(new FieldStyle());
            WritePng(field, FieldPath);
            var nearPost = FieldPainter.PaintGoalPost(false, out Vector2 nearPivot);
            WritePng(nearPost, GoalPostNearPath);
            var farPost = FieldPainter.PaintGoalPost(true, out Vector2 farPivot);
            WritePng(farPost, GoalPostFarPath);
            EnsureFolder(PlayerFolder);
            var offenseArt = PlayerPainter.Paint(TeamColors.Home(), false, out Vector2 playerPivot);
            WritePng(offenseArt, OffensePath);
            WritePng(PlayerPainter.Paint(TeamColors.Away(), true, out _), DefensePath);
            AssetDatabase.Refresh();
            ConfigurePixelSprite(OffensePath, playerPivot);
            ConfigurePixelSprite(DefensePath, playerPivot);
            ConfigurePixelSprite(FieldPath, new Vector2(0.5f, 0.5f));
            ConfigurePixelSprite(GoalPostNearPath, nearPivot);
            ConfigurePixelSprite(GoalPostFarPath, farPivot);

            var fieldSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FieldPath);
            var nearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GoalPostNearPath);
            var farSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GoalPostFarPath);
            if (fieldSprite == null || nearSprite == null || farSprite == null)
            {
                Debug.LogError("[PPF] Could not load the generated field sprites.");
                return;
            }

            // 2. Build the scene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var fieldGo = new GameObject("Field");
            var fieldSr = fieldGo.AddComponent<SpriteRenderer>();
            fieldSr.sprite = fieldSprite;
            fieldSr.sortingOrder = 0;

            var posts = new GameObject("Goal Posts");
            posts.transform.SetParent(fieldGo.transform, false);
            AddPost(posts.transform, nearSprite, "Bottom Goal Post", FieldSpace.ToWorld(0f, FieldSpace.FieldWidth * 0.5f), 20);
            AddPost(posts.transform, farSprite, "Top Goal Post", FieldSpace.ToWorld(FieldSpace.FieldLength, FieldSpace.FieldWidth * 0.5f), 5);

            var playGo = new GameObject("Practice Play");
            var play = playGo.AddComponent<PracticePlay>();
            play.OffenseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(OffensePath);
            play.DefenseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DefensePath);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(24, 30, 24, 255);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PixelScreen>();
            camGo.AddComponent<FieldCameraController>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);

            Debug.Log("[PPF] Practice field built: " + ScenePath + ". Press Play to look around.");
            EditorUtility.DisplayDialog("Pro Pixel Football",
                "Practice field built.\n\nPress Play. Cross (or Space) snaps the ball and the camera follows the play.\n" +
                "Options (or P) pauses and gives you a free camera. L1 / R1 (or Q / E) zoom.", "OK");
        }

        static void AddPost(Transform parent, Sprite sprite, string name, Vector3 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = FieldSpace.SnapToPixel(pos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            go.AddComponent<YSort>();   // posts are "standing" objects: sort with the players
        }

        static void WritePng(PixelCanvas canvas, string assetPath)
        {
            var tex = canvas.ToTexture(Path.GetFileNameWithoutExtension(assetPath));
            File.WriteAllBytes(Path.GetFullPath(assetPath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>Pixel-art import settings: no blur, no compression, 8 pixels per unit.</summary>
        public static void ConfigurePixelSprite(string assetPath, Vector2 pivot)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = FieldSpace.PixelsPerUnit;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);

            imp.SaveAndReimport();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        [MenuItem("Pro Pixel Football/Open Practice Field", priority = 2)]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) { Build(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
