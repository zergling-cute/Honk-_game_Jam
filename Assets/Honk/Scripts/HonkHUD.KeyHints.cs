using UnityEngine;
using UnityEngine.UI;

namespace Honk
{
    /// <summary>
    /// 시작 달아나기 연출로 조작이 막힌 동안 보여 주는 키 안내.
    /// 왼쪽 끝 ←/A, 오른쪽 끝 →/D, 가운데 조금 아래 ↑/스페이스바.
    /// </summary>
    public partial class HonkHUD
    {
        CanvasGroup keyHints;
        readonly RectTransform[] keyGroups = new RectTransform[3];

        void BuildKeyHints(RectTransform parent)
        {
            var root = NewRect("KeyHints", parent);
            Stretch(root);
            keyHints = root.gameObject.AddComponent<CanvasGroup>();
            keyHints.blocksRaycasts = false;
            var arrow = KeyArrowSprite();

            var left = keyGroups[0] = KeyGroup(root, "Left", new Vector2(0.11f, 0.33f));
            KeyCap(left, "A", Vector2.zero, new Vector2(140f, 140f), "A", null, 0f);
            KeyCap(left, "LeftArrow", new Vector2(0f, 156f), new Vector2(140f, 140f), null, arrow, 90f);

            var right = keyGroups[1] = KeyGroup(root, "Right", new Vector2(0.89f, 0.33f));
            KeyCap(right, "D", Vector2.zero, new Vector2(140f, 140f), "D", null, 0f);
            KeyCap(right, "RightArrow", new Vector2(0f, 156f), new Vector2(140f, 140f), null, arrow, -90f);

            var jump = keyGroups[2] = KeyGroup(root, "Jump", new Vector2(0.5f, 0.19f));
            KeyCap(jump, "Space", Vector2.zero, new Vector2(380f, 120f), "SPACE", null, 0f);
            KeyCap(jump, "UpArrow", new Vector2(0f, 138f), new Vector2(130f, 130f), null, arrow, 0f);

            root.gameObject.SetActive(false);
        }

        static RectTransform KeyGroup(RectTransform parent, string name, Vector2 anchor)
        {
            var group = NewRect(name, parent);
            Place(group, anchor, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            return group;
        }

        // 아래 턱이 보이는 자판 모양. 글자나 화살표 중 하나를 올린다.
        void KeyCap(RectTransform group, string name, Vector2 position, Vector2 size, string label, Sprite icon, float angle)
        {
            var ink = new Color32(92, 52, 28, 255);
            var key = NewRect(name, group);
            Place(key, Vector2.one * 0.5f, Vector2.one * 0.5f, position, size);
            AddImage(key, ink, roundSprite, true).raycastTarget = false;
            var face = NewRect("Face", key);
            Stretch(face);
            face.offsetMin = new Vector2(8f, 18f);
            face.offsetMax = new Vector2(-8f, -8f);
            AddImage(face, Cream, roundSprite, true).raycastTarget = false;
            if (icon)
            {
                var mark = NewRect("Arrow", face);
                Place(mark, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 78f);
                mark.localRotation = Quaternion.Euler(0f, 0f, angle);
                AddImage(mark, ink, icon, false).raycastTarget = false;
            }
            else NewText(face, "Label", label, label.Length > 1 ? 50 : 76, ink, TextAnchor.MiddleCenter).raycastTarget = false;
        }

        // 위를 가리키는 화살표. 돌려서 좌우로도 쓴다.
        static Sprite KeyArrowSprite()
        {
            const int n = 64, samples = 4;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int inside = 0;
                    for (int j = 0; j < samples; j++)
                        for (int i = 0; i < samples; i++)
                        {
                            float px = x + (i + 0.5f) / samples, py = y + (j + 0.5f) / samples;
                            float off = Mathf.Abs(px - n * 0.5f);
                            bool head = py >= 32f && py <= 60f && off <= (60f - py) * (26f / 28f);
                            bool stem = py >= 5f && py < 32f && off <= 9f;
                            if (head || stem) inside++;
                        }
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, inside / (float)(samples * samples)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, n, n), Vector2.one * 0.5f, 100f);
        }

        void UpdateKeyHints()
        {
            bool show = game.Escaping && !game.Frozen;
            keyHints.gameObject.SetActive(show);
            if (!show) return;
            // 왼쪽 → 점프 → 오른쪽 순서로 톡톡 눌리듯 커져 눈길을 준다.
            float now = Time.unscaledTime * 6f;
            for (int i = 0; i < keyGroups.Length; i++)
            {
                float phase = i == 0 ? 0f : i == 2 ? 2.1f : 4.2f;
                keyGroups[i].localScale = Vector3.one * (1f + 0.1f * Mathf.Max(0f, Mathf.Sin(now - phase)));
            }
        }
    }
}
