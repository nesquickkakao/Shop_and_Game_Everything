using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RelaxingGame.EditorTools
{
    /// <summary>Settings for the downloaded models (so the map can get solid ground at run time).</summary>
    public class ModelSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("RelaxingGame/Resources/Models/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.addCollider = false;
            importer.importCameras = false; importer.importLights = false;
            importer.importAnimation = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
        }
    }

    /// <summary>The game talks to the shop's back end over plain http on this computer: allow that (Unity blocks it by default).</summary>
    [InitializeOnLoad]
    static class ProjectSettingsFix
    {
        static ProjectSettingsFix()
        {
            if (PlayerSettings.insecureHttpOption != InsecureHttpOption.AlwaysAllowed)
            {
                PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
                AssetDatabase.SaveAssets();
            }
        }
    }

    /// <summary>The fox's colour picture is huge: keep it at 1024 pixels so the game stays small.</summary>
    public class FoxTextureSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("RelaxingGame/Resources/Models/Fox_")) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024; importer.textureCompression = TextureImporterCompression.Compressed; importer.mipmapEnabled = true;
        }
    }

    /// <summary>Menu: Relaxing Game > Create the game scene. Makes the scene, the sky and sets the scene to open first.</summary>
    public static class GameSetup
    {
        const string ScenePath = "Assets/Scenes/RelaxingGame.unity";
        const string SkyPath = "Assets/RelaxingGame/Resources/Materials/Sky.mat";

        [MenuItem("Relaxing Game/Create the game scene")]
        public static void CreateAll()
        {
            CreateSky();
            CreateItemMaterial();
            CreateScene();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Relaxing Game: scene created at " + ScenePath + ". Open it and press Play.");
        }

        [MenuItem("Relaxing Game/Open the game scene")]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) CreateAll();
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Relaxing Game/Build a Windows game (.exe)")]
        public static void BuildWindows()
        {
            CreateAll();
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            string folder = null; var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildPath") folder = args[i + 1];
            folder ??= Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/RelaxingValley"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = Path.Combine(folder, "RelaxingValley.exe"),
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            Debug.Log("Relaxing Game build: " + report.summary.result + " -> " + folder);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>The plain lit material that every piece of food is copied from.</summary>
        static void CreateItemMaterial()
        {
            const string path = "Assets/RelaxingGame/Resources/Materials/ItemLit.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            EditorUtility.SetDirty(mat);
        }

        static void CreateSky()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SkyPath));
            var shader = Shader.Find("Skybox/Procedural");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, SkyPath); }
            mat.SetFloat("_SunSize", 0.04f); mat.SetFloat("_SunSizeConvergence", 5f); mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", new Color(0.46f, 0.64f, 0.88f)); mat.SetColor("_GroundColor", new Color(0.55f, 0.62f, 0.55f)); mat.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(mat);
        }

        static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("RelaxingGame");
            go.AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(new EditorBuildSettingsScene(s.path, s.enabled));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
