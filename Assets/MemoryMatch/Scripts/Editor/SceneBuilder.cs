using System.IO;
using System.Linq;
using MemoryMatch.Game;
using MemoryMatch.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MemoryMatch.EditorTools
{
    /// <summary>シーンの生成と、検証用メニュー（contracts/game-interface.md）。</summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/MemoryMatch/Scenes/MemoryMatch.unity";

        [MenuItem("MemoryMatch/Build Scene")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("MemoryMatch");
            go.AddComponent<Probe>();
            go.AddComponent<Boot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[MemoryMatch] scene built: " + ScenePath);
        }

        static string TempPath => Path.Combine(Path.GetTempPath(), "memorymatch-verify", Store.FileName);

        [MenuItem("MemoryMatch/Verify/Use Temp Save")]
        public static void UseTempSave()
        {
            Store.PathOverride = TempPath;
            Reload();
            Debug.Log("[MemoryMatch] save path: " + Store.Path);
        }

        [MenuItem("MemoryMatch/Verify/Clear Temp Save")]
        public static void ClearTempSave()
        {
            Store.PathOverride = TempPath;
            if (File.Exists(TempPath)) File.Delete(TempPath);
            Reload();
        }

        [MenuItem("MemoryMatch/Verify/Unlock All")]
        public static void UnlockAll()
        {
            Store.PathOverride = TempPath;
            var p = Store.Load();
            foreach (var id in new[] { "H01", "H02", "H03", "H04", "H05", "H06", "H07", "H08", "H09" })
                if (!p.Has(id)) p.Achieved[id] = Store.Today();
            Store.Save(p);
            Reload();
        }

        [MenuItem("MemoryMatch/Verify/Corrupt Temp Save")]
        public static void CorruptTempSave()
        {
            Store.PathOverride = TempPath;
            Directory.CreateDirectory(Path.GetDirectoryName(TempPath));
            File.WriteAllText(TempPath, "MMSAVE 1\ninitials ???\nbroken\n");
            Reload();
        }

        [MenuItem("MemoryMatch/Verify/Seed 1234")]
        public static void Seed() => Boot().SetSeed(1234);

        [MenuItem("MemoryMatch/Verify/Reveal Pairs On")]
        public static void RevealOn() => MemoryMatch.Game.Boot.RevealPairs = true;

        [MenuItem("MemoryMatch/Verify/Reveal Pairs Off")]
        public static void RevealOff() => MemoryMatch.Game.Boot.RevealPairs = false;

        static void Reload()
        {
            var b = Object.FindAnyObjectByType<Boot>();
            if (b != null && Application.isPlaying) b.ReloadProgress();
        }

        static Boot Boot() => Object.FindAnyObjectByType<Boot>();
    }
}
