using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Honk.EditorTools
{
    /// <summary>
    /// Assets/Honk/Art/Icons 폴더의 PNG를 UI 스프라이트로 설정하고,
    /// 파일 이름과 같은 이름의 HonkArt 칸(예: gooseIcon.png → gooseIcon)에 자동으로 넣습니다.
    /// 새 그림으로 바꾸려면 같은 이름으로 덮어쓰면 됩니다.
    /// </summary>
    public class HonkIconImporter : AssetPostprocessor
    {
        public const string IconFolder = "Assets/Honk/Art/Icons";
        const string ArtPath = "Assets/Honk/Art/HonkArt.asset";

        // 9-slice 테두리 (픽셀). 나무 패널의 리벳/테두리가 늘어나지 않도록
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "panelFrame", new Vector4(130, 130, 130, 130) },
            { "settingsRow", new Vector4(60, 0, 60, 0) },
        };
        // 위 테두리 값을 바꾸면 이 표시도 바꾼다 (이미 들어와 있는 그림에 한 번 다시 적용됨)
        const string BorderMark = "honkBorder:2";

        // 화면을 가득 채우는 큰 그림은 1024로 줄이지 않는다
        static readonly HashSet<string> BigPictures = new HashSet<string>
        {
            "menuBackground", "loadingBackground", "escapedPicture", "caughtPicture", "comicPanel1", "comicPanel2", "comicPanel3", "logo",
        };

        static bool InIconFolder(string path) =>
            path.Replace('\\', '/').StartsWith(IconFolder + "/") && path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);

        void OnPreprocessTexture()
        {
            if (!InIconFolder(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            // 처음 들어올 때만 설정 (직접 바꾼 설정은 유지)
            if (!assetImporter.importSettingsMissing) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = BigPictures.Contains(Path.GetFileNameWithoutExtension(assetPath)) ? 2048 : 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            if (Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var border))
            {
                ti.spriteBorder = border;
                ti.userData = BorderMark;
            }
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                if (InIconFolder(p))
                {
                    EditorApplication.delayCall -= AutoAssign;
                    EditorApplication.delayCall += AutoAssign;
                    return;
                }
            }
        }

        static void AutoAssign() => Assign(false);

        // 그림과 스크립트가 같이 바뀌면 컴파일 뒤 재로딩 때문에 위 delayCall이 사라지므로, 재로딩 뒤에도 한 번 채운다
        [InitializeOnLoadMethod]
        static void AfterReload()
        {
            EditorApplication.delayCall -= EnsureBigPictures;
            EditorApplication.delayCall += EnsureBigPictures;
            EditorApplication.delayCall -= EnsureBorders;
            EditorApplication.delayCall += EnsureBorders;
            EditorApplication.delayCall -= AutoAssign;
            EditorApplication.delayCall += AutoAssign;
        }

        /// <summary>그림이 바뀌어 9-slice 테두리 값이 달라졌으면, 이미 들어와 있는 그림에도 한 번 적용한다.</summary>
        static void EnsureBorders()
        {
            foreach (var pair in Borders)
            {
                var ti = AssetImporter.GetAtPath(IconFolder + "/" + pair.Key + ".png") as TextureImporter;
                if (!ti || ti.userData == BorderMark) continue;
                ti.spriteBorder = pair.Value;
                ti.userData = BorderMark;
                ti.SaveAndReimport();
            }
        }

        /// <summary>화면 가득 쓰는 그림이 1024로 줄어든 채 들어와 있으면 2048로 다시 가져온다.</summary>
        static void EnsureBigPictures()
        {
            foreach (var name in BigPictures)
            {
                var ti = AssetImporter.GetAtPath(IconFolder + "/" + name + ".png") as TextureImporter;
                if (ti && ti.maxTextureSize < 2048)
                {
                    ti.maxTextureSize = 2048;
                    ti.SaveAndReimport();
                }
            }
        }

        [MenuItem("Honk/Assign UI Icons From Art Folder")]
        static void AssignMenu() => Assign(true);

        /// <summary>
        /// force=false: 비어 있는 칸이나 Icons 폴더 그림이 들어 있던 칸만 채움 (직접 넣은 다른 그림은 그대로 둠).
        /// force=true: 폴더에 같은 이름 그림이 있으면 모두 덮어씀.
        /// </summary>
        public static int Assign(bool force)
        {
            var art = AssetDatabase.LoadAssetAtPath<HonkArtSet>(ArtPath);
            if (!art)
            {
                if (force) Debug.LogWarning("[Honk] HonkArt.asset이 없습니다. 먼저 Honk > Build Prototype Scene을 실행하세요.");
                return 0;
            }

            var so = new SerializedObject(art);
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { IconFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var name = Path.GetFileNameWithoutExtension(path);
                var prop = so.FindProperty(name);
                if (prop == null || prop.propertyType != SerializedPropertyType.ObjectReference) continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite || prop.objectReferenceValue == sprite) continue;
                var current = prop.objectReferenceValue;
                bool currentIsOurs = current && AssetDatabase.GetAssetPath(current).StartsWith(IconFolder + "/");
                if (!force && current && !currentIsOurs) continue;
                prop.objectReferenceValue = sprite;
                count++;
            }

            if (count > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(art);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Honk] UI 그림 {count}개를 HonkArt에 연결했습니다.");
            }
            else if (force)
            {
                Debug.Log("[Honk] 새로 연결할 UI 그림이 없습니다.");
            }
            return count;
        }
    }
}
