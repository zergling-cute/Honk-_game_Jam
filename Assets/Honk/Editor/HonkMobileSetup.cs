using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Honk.EditorTools
{
    /// <summary>
    /// 모바일 세로 화면 설정과 앱 아이콘.
    /// - 플레이어 설정: 세로 고정, PC 실행 창 540x960
    /// - Game 창: 1080x1920 세로 해상도를 추가하고 선택
    /// - 앱 아이콘: Assets/Honk/Art/AppIcon.png
    /// 처음 한 번은 자동으로 하고, 메뉴 Honk > Mobile Portrait Setup 으로 다시 할 수 있다.
    /// </summary>
    public class HonkMobileSetup : AssetPostprocessor
    {
        public const string AppIconPath = "Assets/Honk/Art/AppIcon.png";
        const string DoneKey = "Honk_MobileSetup_v1_";
        const string SizeLabel = "Honk 세로 1080x1920";

        static string ProjectKey => DoneKey + Application.dataPath.GetHashCode();

        [InitializeOnLoadMethod]
        static void AutoSetup()
        {
            if (EditorPrefs.GetBool(ProjectKey, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Apply(false);
                EditorPrefs.SetBool(ProjectKey, true);
            };
        }

        [MenuItem("Honk/Mobile Portrait Setup (세로 화면 + 앱 아이콘)")]
        static void Menu() => Apply(true);

        public static void Apply(bool verbose)
        {
            // 세로 고정
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // PC로 빌드해도 휴대폰 모양 창
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;

            bool icon = ApplyAppIcon();
            bool view = SelectPortraitGameView();

            Debug.Log("[Honk] 모바일 세로 설정 완료" + (icon ? " · 앱 아이콘 적용" : " · 앱 아이콘은 아직 적용 안 됨 (" + AppIconPath + ")") +
                      (view ? " · Game 창 1080x1920" : " · Game 창 해상도는 직접 세로로 골라 주세요"));
        }

        static bool ApplyAppIcon()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (!tex) return false;
            // 기본 아이콘(Default Icon). Unity는 아이콘 개수가 칸 수와 같을 때만 넣어 주므로 칸 수만큼 같은 그림을 채운다
            int slots = Mathf.Max(1, PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown, IconKind.Any).Length);
            var icons = new Texture2D[slots];
            for (int i = 0; i < slots; i++) icons[i] = tex;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, icons, IconKind.Any);
            // 실제로 들어갔는지 다시 읽어서 확인
            var now = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            return now != null && now.Length > 0 && now[0] == tex;
        }

        // 앱 아이콘은 스프라이트가 아니라 압축 없는 기본 텍스처로
        void OnPreprocessTexture()
        {
            if (assetPath.Replace('\\', '/') != AppIconPath) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 1024;
            ti.alphaIsTransparency = false;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                if (p.Replace('\\', '/') == AppIconPath)
                {
                    EditorApplication.delayCall += () => Debug.Log("[Honk] 앱 아이콘 " + (ApplyAppIcon() ? "적용 완료" : "적용 실패") + " (" + AppIconPath + ")");
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- Game 창 해상도 (Unity 내부 API라 실패해도 게임에는 영향 없음)

        static bool SelectPortraitGameView()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                var gameViewType = asm.GetType("UnityEditor.GameView");
                if (sizesType == null || sizeType == null || sizeKind == null || gameViewType == null) return false;

                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = single.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                var groupType = sizesType.GetProperty("currentGroupType", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)?.GetValue(instance);
                var group = sizesType.GetMethod("GetGroup").Invoke(instance, new[] { groupType });
                var gt = group.GetType();

                int count = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    var size = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    var text = (string)sizeType.GetProperty("baseText").GetValue(size);
                    if (text == SizeLabel) { index = i; break; }
                }
                if (index < 0)
                {
                    var fixedRes = Enum.Parse(sizeKind, "FixedResolution");
                    var ctor = sizeType.GetConstructor(new[] { sizeKind, typeof(int), typeof(int), typeof(string) });
                    var newSize = ctor.Invoke(new object[] { fixedRes, 1080, 1920, SizeLabel });
                    gt.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                    sizesType.GetMethod("SaveToHDD")?.Invoke(instance, null);
                    index = (int)gt.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                }

                var window = EditorWindow.GetWindow(gameViewType, false, null, false);
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                for (var t = gameViewType; t != null; t = t.BaseType)
                {
                    var prop = t.GetProperty("selectedSizeIndex", flags);
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(window, index);
                        window.Repaint();
                        return true;
                    }
                    var m = t.GetMethod("SizeSelectionCallback", flags);
                    if (m != null)
                    {
                        m.Invoke(window, new object[] { index, null });
                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Honk] Game 창 세로 해상도 설정을 건너뜁니다: " + e.Message);
            }
            return false;
        }
    }
}
