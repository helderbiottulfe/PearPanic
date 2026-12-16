using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PearlPanic.EditorTools
{
    /// <summary>
    /// Builds the MainMenu and Game scenes with real GameObjects (camera, backdrop, Pip, the five dive
    /// layouts, menu UI, HUD) and the three pearl prefabs, so everything can be seen and edited in the
    /// Hierarchy and Scene view. Only the student's sprites and Unity's 2D primitives are used.
    ///
    /// Menu: Pearl Panic > Rebuild Scenes (this replaces both scenes, so any hand edits in them are lost).
    /// Command line: -executeMethod PearlPanic.EditorTools.PearlPanicSceneBuilder.RebuildFromCommandLine
    /// The scenes are also built automatically the first time the project is opened, if they are still empty.
    /// </summary>
    [InitializeOnLoad]
    public static class PearlPanicSceneBuilder
    {
        const string Root = "Assets/PearlPanic";
        const string MenuScenePath = Root + "/Scenes/MainMenu.unity";
        const string GameScenePath = Root + "/Scenes/Game.unity";
        const string PrefabFolder = Root + "/Prefabs";
        const string PrimitiveFolder = Root + "/Resources/Primitives";
        static readonly string[] PrimitiveNames = { "Square", "Circle", "Capsule", "9-Sliced" };

        static PearlPanicSceneBuilder()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += AutoBuildIfEmpty;
        }

        static void AutoBuildIfEmpty()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!PrimitivesPresent()) ImportPrimitives();

            bool empty = !SceneHasObject(MenuScenePath, "Menu Canvas") || !SceneHasObject(GameScenePath, "HUD Canvas");
            bool oldArt = SceneHasObject(GameScenePath, "Light Rays"); // scenes from the version that used generated art
            if (empty)
            {
                Debug.Log("[Pearl Panic] Scenes are empty, building them now (Pearl Panic > Rebuild Scenes).");
                RebuildAll();
                EditorSceneManager.OpenScene(MenuScenePath);
            }
            else if (oldArt && EditorUtility.DisplayDialog("Pearl Panic",
                         "The scenes still use the old helper art. Rebuild them with Unity's 2D primitive shapes now?\n\n" +
                         "Hand edits in the MainMenu and Game scenes will be replaced.", "Rebuild", "Later"))
            {
                RebuildAll();
                EditorSceneManager.OpenScene(MenuScenePath);
            }
        }

        // ------------------------------------------------------------------ Unity 2D primitives

        static bool PrimitivesPresent()
        {
            foreach (string n in PrimitiveNames)
                if (!File.Exists($"{PrimitiveFolder}/{n}.png")) return false;
            return true;
        }

        /// <summary>
        /// Copies Unity's built-in 2D primitive sprites (the ones behind Create > 2D > Sprites) from the
        /// 2D Sprite package into Resources/Primitives so the game can load them.
        /// </summary>
        [MenuItem("Pearl Panic/Import 2D Primitives")]
        public static void ImportPrimitives()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Resources")) AssetDatabase.CreateFolder(Root, "Resources");
            if (!AssetDatabase.IsValidFolder(PrimitiveFolder)) AssetDatabase.CreateFolder(Root + "/Resources", "Primitives");

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Packages/com.unity.2d.sprite" });
            foreach (string name in PrimitiveNames)
            {
                string dst = $"{PrimitiveFolder}/{name}.png";
                if (File.Exists(dst)) continue;
                string src = null;
                foreach (string g in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    if (Path.GetFileNameWithoutExtension(path).Equals(name, System.StringComparison.OrdinalIgnoreCase)) { src = path; break; }
                }
                if (src == null)
                {
                    Debug.LogError($"[Pearl Panic] Could not find the '{name}' 2D primitive in the 2D Sprite package. " +
                                   $"Create it with Assets > Create > 2D > Sprites > {name} and move it to {PrimitiveFolder}.");
                    continue;
                }
                if (!AssetDatabase.CopyAsset(src, dst))
                {
                    File.Copy(Path.GetFullPath(src), dst, true);
                    AssetDatabase.ImportAsset(dst);
                }
                var importer = (TextureImporter)AssetImporter.GetAtPath(dst);
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = 256;
                    if (name == "9-Sliced") importer.spriteBorder = new Vector4(64, 64, 64, 64);
                    importer.SaveAndReimport();
                }
                Debug.Log($"[Pearl Panic] Imported 2D primitive {name} from {src}");
            }
            AssetDatabase.Refresh();
        }

        static bool SceneHasObject(string path, string objectName)
        {
            return File.Exists(path) && File.ReadAllText(path).Contains("m_Name: " + objectName);
        }

        [MenuItem("Pearl Panic/Rebuild Scenes")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild Pearl Panic scenes",
                    "This rebuilds the MainMenu and Game scenes and the pearl prefabs from the scripts.\n\n" +
                    "Any changes you made by hand in those two scenes will be replaced.", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RebuildAll();
            EditorSceneManager.OpenScene(MenuScenePath);
        }

        [MenuItem("Pearl Panic/Open Main Menu Scene")]
        static void OpenMenu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MenuScenePath); }

        [MenuItem("Pearl Panic/Open Game Scene")]
        static void OpenGame() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(GameScenePath); }

        /// <summary>Entry point for -executeMethod (batch mode).</summary>
        public static void RebuildFromCommandLine()
        {
            RebuildAll();
            Debug.Log("[Pearl Panic] Scenes and prefabs rebuilt.");
        }

        public static void RebuildAll()
        {
            Random.InitState(77750); // same layout every time
            ImportPrimitives();
            GameAssets.EnsureLoaded();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Pearl[] prefabs = BuildPearlPrefabs();
            BuildMenuScene();
            BuildGameScene(prefabs);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true),
            };
            AssetDatabase.SaveAssets();
        }

        static Pearl[] BuildPearlPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder(Root, "Prefabs");
            PearlType[] types = { PearlType.White, PearlType.Pink, PearlType.Black };
            var result = new Pearl[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                Pearl temp = Pearl.Create(null, types[i], Vector2.zero);
                string path = $"{PrefabFolder}/{types[i]}Pearl.prefab";
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp.gameObject, path);
                Object.DestroyImmediate(temp.gameObject);
                result[i] = saved.GetComponent<Pearl>();
            }
            return result;
        }

        static void BuildMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Arena.SetupCamera(new Color(0.05f, 0.25f, 0.4f));

            var menu = new GameObject("Main Menu").AddComponent<MainMenuController>();
            menu.BuildScene();
            new GameObject("FX").AddComponent<Fx>();

            EditorUtility.SetDirty(menu);
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        static void BuildGameScene(Pearl[] prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Arena.SetupCamera(new Color(0.05f, 0.2f, 0.35f));

            var gm = new GameObject("Game Manager").AddComponent<GameManager>();

            OceanBackdrop backdrop = OceanBackdrop.Create();
            LevelData first = LevelData.All[0];
            backdrop.ApplyTheme(first.waterTop, first.waterBottom, first.lightRays, first.sandTint);

            Player player = Player.Create(null);
            player.transform.position = new Vector3(Arena.MinX + 2f, 0.3f, 0f);

            var divesRoot = new GameObject("Dives").transform;
            var dives = new DiveLayout[LevelData.All.Length];
            for (int i = 0; i < dives.Length; i++)
            {
                dives[i] = DiveLayout.Build(divesRoot, i);
                dives[i].gameObject.SetActive(i == 0); // only Dive 1 shows while editing; switch others on to edit them
            }

            Transform pearlRoot = new GameObject("Pearls").transform;
            new GameObject("FX").AddComponent<Fx>();
            GameHUD hud = GameHUD.Create();

            gm.Assign(player, hud, backdrop, dives, pearlRoot, prefabs[0], prefabs[1], prefabs[2]);
            EditorUtility.SetDirty(gm);
            EditorSceneManager.SaveScene(scene, GameScenePath);
        }
    }
}
