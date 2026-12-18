using UnityEditor;
using UnityEngine;

namespace Honk.EditorTools
{
    /// <summary>HonkArt 에셋 인스펙터: 사용법 안내와 '씬에 적용' 버튼.</summary>
    [CustomEditor(typeof(HonkArtSet))]
    public class HonkArtSetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(
                "3D 모델(프리팹/FBX)과 UI 이미지(Sprite)를 각 칸에 끌어다 넣으세요.\n" +
                "비어 있는 칸은 기본 도형 모델과 기본 그림을 씁니다.\n\n" +
                "• 모델은 앞쪽이 +Z(파란 화살표)를 보게, 발이 원점(0,0,0)에 오게 만들면 보정 없이 맞습니다.\n" +
                "• 모델에 Animator가 있으면 아래 파라미터 이름으로 애니메이션을 재생합니다.\n" +
                "• 이미지는 Texture Type을 'Sprite (2D and UI)'로 설정하세요.",
                MessageType.Info);

            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10);
            if (Application.isPlaying)
            {
                if (GUILayout.Button("지금 게임에 적용 (Play 중)", GUILayout.Height(32)))
                {
                    var gm = Object.FindAnyObjectByType<GameManager>();
                    if (gm)
                    {
                        if (gm.art == null) gm.art = (HonkArtSet)target;
                        gm.ApplyArt();
                    }
                }
                EditorGUILayout.HelpBox("UI 이미지는 Play를 다시 시작해야 바뀝니다. 이미 길 위에 생긴 장애물은 그대로이고, 새로 생기는 것부터 바뀝니다.", MessageType.None);
            }
            else if (GUILayout.Button("열린 씬에 적용", GUILayout.Height(32)))
            {
                HonkSceneBuilder.ApplyArtToOpenScene();
            }
        }
    }
}
