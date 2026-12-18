using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Honk.EditorTools
{
    /// <summary>
    /// 스킨 텍스처를 HonkArt의 스킨 목록에 자동으로 넣는다.
    /// - Assets/Honk/Art/Models/Farmer/Farmer.png (기본) + Farmer_*.png  → farmerSkins
    /// - Assets/Honk/Art/Models/Goose/Goose.png (기본) + Goose_*.png     → gooseSkins
    /// 새 스킨을 추가하려면 같은 폴더에 Farmer_이름.png / Goose_이름.png 를 넣으면 된다.
    /// </summary>
    public class HonkSkinSetup : AssetPostprocessor
    {
        const string ArtPath = "Assets/Honk/Art/HonkArt.asset";
        const string FarmerDir = "Assets/Honk/Art/Models/Farmer";
        const string GooseDir = "Assets/Honk/Art/Models/Goose";

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                string path = p.Replace('\\', '/');
                if (path.EndsWith(".png") && (path.StartsWith(FarmerDir + "/") || path.StartsWith(GooseDir + "/")))
                {
                    EditorApplication.delayCall -= Refresh;
                    EditorApplication.delayCall += Refresh;
                    return;
                }
            }
        }

        [InitializeOnLoadMethod]
        static void AfterReload()
        {
            EditorApplication.delayCall -= Refresh;
            EditorApplication.delayCall += Refresh;
        }

        [MenuItem("Honk/Refresh Skins (스킨 목록 다시 채우기)")]
        static void Refresh()
        {
            var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
            if (!art) return;
            var farmer = Collect(FarmerDir, "Farmer");
            var goose = Collect(GooseDir, "Goose");
            if (Same(art.farmerSkins, farmer) && Same(art.gooseSkins, goose)) return;
            art.farmerSkins = farmer;
            art.gooseSkins = goose;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("[Honk] 스킨 목록: 농부 " + farmer.Length + "개, 거위 " + goose.Length + "개");
        }

        static Texture2D[] Collect(string dir, string baseName)
        {
            var result = new List<Texture2D>();
            if (!AssetDatabase.IsValidFolder(dir)) return result.ToArray();
            var basic = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + baseName + ".png");
            if (basic) result.Add(basic);
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path).StartsWith(baseName + "_")) paths.Add(path);
            }
            paths.Sort(System.StringComparer.Ordinal);
            foreach (var path in paths)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex && !result.Contains(tex)) result.Add(tex);
            }
            return result.ToArray();
        }

        static bool Same(Texture2D[] a, Texture2D[] b)
        {
            if (a == null) return b.Length == 0;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
