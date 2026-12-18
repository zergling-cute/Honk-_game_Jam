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
        const string SceneryDir = "Assets/Honk/Art/Models/Scenery";
        const string IconDir = "Assets/Honk/Art/Icons";
        // 맵 스킨: "기본이름_스킨이름.png" 으로 넣으면 스킨이름별로 묶인다
        static readonly string[] MapSprites = { "groundTexture", "grassTextureA", "grassTextureB", "roadEdge" }; // Icons 폴더
        static readonly string[] MapTextures = { "Barn", "AppleTree", "AppleBox" };                  // Models/Scenery 폴더

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                string path = p.Replace('\\', '/');
                bool mapPicture = path.StartsWith(SceneryDir + "/") || (path.StartsWith(IconDir + "/") && (Path.GetFileName(path).Contains("Texture") || Path.GetFileName(path).StartsWith("roadEdge")));
                if (path.EndsWith(".png") && (path.StartsWith(FarmerDir + "/") || path.StartsWith(GooseDir + "/") || mapPicture))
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
        public static void Refresh()
        {
            var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
            if (!art) return;
            var farmer = Collect(FarmerDir, "Farmer");
            var goose = Collect(GooseDir, "Goose");
            var maps = CollectMaps();
            if (Same(art.farmerSkins, farmer) && Same(art.gooseSkins, goose) && SameMaps(art.mapSkins, maps)) return;
            art.farmerSkins = farmer;
            art.gooseSkins = goose;
            art.mapSkins = maps;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("[Honk] 스킨 목록: 농부 " + farmer.Length + "개, 거위 " + goose.Length + "개, 맵 " + (maps.Length + 1) + "개(기본 포함)");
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

        /// <summary>맵 스킨 그림들을 스킨 이름(파일 이름의 _ 뒤)별로 묶는다.</summary>
        static MapSkin[] CollectMaps()
        {
            var names = new SortedSet<string>(System.StringComparer.Ordinal);
            AddSuffixes(names, IconDir, MapSprites);
            AddSuffixes(names, SceneryDir, MapTextures);
            var result = new List<MapSkin>();
            foreach (var name in names)
            {
                result.Add(new MapSkin
                {
                    name = name,
                    ground = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/groundTexture_" + name + ".png"),
                    grassA = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/grassTextureA_" + name + ".png"),
                    grassB = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/grassTextureB_" + name + ".png"),
                    roadEdge = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/roadEdge_" + name + ".png"),
                    barn = AssetDatabase.LoadAssetAtPath<Texture2D>(SceneryDir + "/Barn_" + name + ".png"),
                    tree = AssetDatabase.LoadAssetAtPath<Texture2D>(SceneryDir + "/AppleTree_" + name + ".png"),
                    box = AssetDatabase.LoadAssetAtPath<Texture2D>(SceneryDir + "/AppleBox_" + name + ".png"),
                    // 교체 모델(HonkSceneryModelSetup이 만든 프리팹)이 있으면 그 모델을 쓴다
                    barnModel = AssetDatabase.LoadAssetAtPath<GameObject>(SceneryDir + "/Barn_" + name + "Scenery.prefab"),
                    treeModel = AssetDatabase.LoadAssetAtPath<GameObject>(SceneryDir + "/AppleTree_" + name + "Scenery.prefab"),
                    boxModel = AssetDatabase.LoadAssetAtPath<GameObject>(SceneryDir + "/AppleBox_" + name + "Scenery.prefab"),
                });
            }
            return result.ToArray();
        }

        static void AddSuffixes(SortedSet<string> names, string dir, string[] baseNames)
        {
            if (!AssetDatabase.IsValidFolder(dir)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string file = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var baseName in baseNames)
                    if (file.StartsWith(baseName + "_") && file.Length > baseName.Length + 1) names.Add(file.Substring(baseName.Length + 1));
            }
        }

        static bool SameMaps(MapSkin[] a, MapSkin[] b)
        {
            if (a == null) return b.Length == 0;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == null || a[i].name != b[i].name || a[i].ground != b[i].ground || a[i].grassA != b[i].grassA || a[i].grassB != b[i].grassB || a[i].roadEdge != b[i].roadEdge
                    || a[i].barn != b[i].barn || a[i].tree != b[i].tree || a[i].box != b[i].box
                    || a[i].barnModel != b[i].barnModel || a[i].treeModel != b[i].treeModel || a[i].boxModel != b[i].boxModel) return false;
            }
            return true;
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
