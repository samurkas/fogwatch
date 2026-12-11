using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools
{
    public static class FenerDevTools
    {
        /// Switches the Game view to a 1080x1920 phone-portrait size (adds it if missing).
        [MenuItem("Fener/Game View: Telefon Dikey (1080x1920)")]
        public static void SetPortrait() => SetGameViewSize(1080, 1920, "Phone Portrait");

        public static void SetGameViewSize(int w, int h, string label)
        {
            var asm = typeof(Editor).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instance = singleType.GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)GameViewSizeGroupType.Standalone });
            var groupType = group.GetType();
            var texts = (string[])groupType.GetMethod("GetDisplayTexts").Invoke(group, null);
            int idx = Array.FindIndex(texts, t => t.StartsWith(label));
            if (idx < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var enumType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
                var size = ctor.Invoke(new object[] { Enum.ToObject(enumType, 1), w, h, label });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                texts = (string[])groupType.GetMethod("GetDisplayTexts").Invoke(group, null);
                idx = Array.FindIndex(texts, t => t.StartsWith(label));
            }
            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType);
            var sel = gvType.GetMethod("SizeSelectionCallback", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            sel?.Invoke(gv, new object[] { idx, null });
        }

        /// Saves runtime-made materials as assets in Resources/Materials, so their shaders ship in builds.
        [MenuItem("Fener/Malzemeleri Pişir (build öncesi)")]
        public static string BakeMaterials()
        {
            const string dir = "Assets/Resources/Materials";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Resources", "Materials");
            int n = 0;
            foreach (var kv in Fener.GameAssets.WarmAll())
            {
                string path = $"{dir}/{kv.Key}.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path)) continue;
                AssetDatabase.CreateAsset(new Material(kv.Value) { name = kv.Key }, path);
                n++;
            }
            AssetDatabase.SaveAssets();
            return $"baked {n}";
        }

        [MenuItem("Fener/İlerlemeyi Sıfırla")]
        public static void ResetProgress() { PlayerPrefs.DeleteAll(); Debug.Log("Fener: progress reset"); }

        [MenuItem("Fener/Tüm Bölümleri Aç")]
        public static void UnlockAll() { PlayerPrefs.SetInt("unlocked", 30); PlayerPrefs.SetInt("tut", 1); }
    }
}
