using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Honk
{
    /// <summary>
    /// 세로 화면 HUD를 실행 시 코드로 만든다: 거리 게이지, 시간, 아이템 버튼과 슬롯 3칸, 알림, 시작/결과 화면.
    /// 기준 해상도 1080x1920, Safe Area 안에 배치한다.
    /// </summary>
    public class HonkHUD : MonoBehaviour
    {
        public GameManager game;
        public ItemSystem items;
        public HonkConfig config;

        static readonly Color Cream = new Color32(255, 246, 224, 255);
        static readonly Color Orange = new Color32(242, 140, 40, 255);
        static readonly Color Red = new Color32(224, 60, 49, 255);
        static readonly Color Green = new Color32(90, 164, 60, 255);
        static readonly Color Dark = new Color(0.12f, 0.09f, 0.06f, 0.85f);
        static readonly Color Disabled = new Color(0.45f, 0.4f, 0.35f, 1f);

        Font font;
        Sprite roundSprite;
        Sprite circleSprite;

        RectTransform safeArea;
        Rect appliedSafeArea;

        RectTransform distanceFill;
        Image distanceFillImage;
        Text distanceText;
        Text timeText;

        Image itemButtonImage;
        Text itemNameText;
        Text itemCountText;
        Image itemCooldown;
        readonly Image[] slotImages = new Image[3];
        readonly Text[] slotTexts = new Text[3];

        GameObject startPanel;
        GameObject resultPanel;
        Text resultTitle;
        Text resultBody;

        Text toastText;
        float toastUntil;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundSprite = MakeRoundSprite(64, 24);
            circleSprite = MakeRoundSprite(128, 64);
            EnsureEventSystem();
            BuildUI();
        }

        void OnEnable()
        {
            if (game)
            {
                game.OnStateChanged += HandleState;
                game.OnMessage += ShowToast;
            }
            if (items) items.OnChanged += RefreshItems;
        }

        void OnDisable()
        {
            if (game)
            {
                game.OnStateChanged -= HandleState;
                game.OnMessage -= ShowToast;
            }
            if (items) items.OnChanged -= RefreshItems;
        }

        void Update()
        {
            if (safeArea && Screen.safeArea != appliedSafeArea) ApplySafeArea();
            if (!game || !config) return;

            float d = game.Distance;
            float closeness = 1f - Mathf.Clamp01(d / config.escapeDistance);
            distanceFill.anchorMax = new Vector2(Mathf.Max(0.04f, closeness), 1f);

            bool danger = game.IsPlaying && d <= config.dangerDistance;
            Color barColor = danger ? Color.Lerp(Orange, Red, Mathf.PingPong(Time.time * 4f, 1f)) : Orange;
            distanceFillImage.color = barColor;
            distanceText.text = "거위까지 " + Mathf.CeilToInt(d) + "m";
            distanceText.color = danger ? barColor : Cream;
            timeText.text = FormatTime(game.Elapsed);

            if (items) itemCooldown.fillAmount = items.Cooldown01((ItemType)items.Selected);

            if (toastText.enabled)
            {
                float left = toastUntil - Time.time;
                if (left <= 0f)
                {
                    toastText.enabled = false;
                }
                else
                {
                    var c = toastText.color;
                    c.a = Mathf.Clamp01(left / 0.3f);
                    toastText.color = c;
                }
            }
        }

        void HandleState(GameState state)
        {
            startPanel.SetActive(state == GameState.Ready);
            resultPanel.SetActive(state == GameState.Caught || state == GameState.Escaped);

            if (state == GameState.Caught)
            {
                resultTitle.text = "잡았다!";
                resultTitle.color = Orange;
                resultBody.text = FormatTime(game.Elapsed) + " 만에 거위 포획\n별 " + game.Stars + " / 3";
            }
            else if (state == GameState.Escaped)
            {
                resultTitle.text = "놓쳤다...";
                resultTitle.color = Cream;
                resultBody.text = "거위가 멀리 도망쳤다\n투망과 확성기로 거리를 좁혀 보자";
            }
            RefreshItems();
        }

        void RefreshItems()
        {
            if (!items) return;
            var selected = (ItemType)items.Selected;
            int count = items.GetCharges(selected);
            itemNameText.text = ItemSystem.Name(selected);
            itemCountText.text = "x" + count;
            itemButtonImage.color = count > 0 ? Orange : Disabled;

            for (int i = 0; i < slotTexts.Length; i++)
            {
                var type = (ItemType)i;
                slotTexts[i].text = ItemSystem.Name(type) + "\n" + items.GetCharges(type);
                slotImages[i].color = i == items.Selected ? Orange : Dark;
            }
        }

        void ShowToast(string message)
        {
            toastText.text = message;
            toastText.color = Color.white;
            toastText.enabled = true;
            toastUntil = Time.time + 1.4f;
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        // ---------------------------------------------------------------- UI 만들기

        void BuildUI()
        {
            var canvasGO = new GameObject("HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGO.transform;

            safeArea = NewRect("SafeArea", root);
            Stretch(safeArea);
            ApplySafeArea();

            // 시간
            timeText = NewText(safeArea, "Time", "00:00", 40, Cream, TextAnchor.MiddleCenter);
            Place(timeText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(400f, 60f));

            // 거리 게이지: 오른쪽으로 찰수록 거위에 가까움
            var bar = NewRect("DistanceBar", safeArea);
            bar.anchorMin = new Vector2(0.1f, 1f);
            bar.anchorMax = new Vector2(0.9f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -100f);
            bar.sizeDelta = new Vector2(0f, 46f);
            AddImage(bar, new Color(0f, 0f, 0f, 0.35f), roundSprite, true);

            distanceFill = NewRect("Fill", bar);
            distanceFill.anchorMin = Vector2.zero;
            distanceFill.anchorMax = new Vector2(0.5f, 1f);
            distanceFill.offsetMin = Vector2.zero;
            distanceFill.offsetMax = Vector2.zero;
            distanceFillImage = AddImage(distanceFill, Orange, roundSprite, true);

            var leftLabel = NewText(bar, "LeftLabel", "놓침", 30, Cream, TextAnchor.UpperLeft);
            leftLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            leftLabel.rectTransform.pivot = new Vector2(0f, 1f);
            leftLabel.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            leftLabel.rectTransform.sizeDelta = new Vector2(0f, 44f);

            var rightLabel = NewText(bar, "RightLabel", "잡기!", 30, Cream, TextAnchor.UpperRight);
            rightLabel.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            rightLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            rightLabel.rectTransform.pivot = new Vector2(1f, 1f);
            rightLabel.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            rightLabel.rectTransform.sizeDelta = new Vector2(0f, 44f);

            distanceText = NewText(safeArea, "Distance", "", 52, Cream, TextAnchor.MiddleCenter);
            Place(distanceText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(800f, 70f));

            // 아이템 버튼 (오른쪽 아래, 엄지 위치)
            var button = NewRect("ItemButton", safeArea);
            Place(button, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-50f, 80f), new Vector2(260f, 260f));
            itemButtonImage = AddImage(button, Orange, circleSprite, false);
            var useButton = button.gameObject.AddComponent<Button>();
            useButton.targetGraphic = itemButtonImage;
            useButton.onClick.AddListener(() => { if (items) items.UseSelected(); });

            var cooldownRect = NewRect("Cooldown", button);
            Stretch(cooldownRect);
            itemCooldown = AddImage(cooldownRect, new Color(0f, 0f, 0f, 0.45f), circleSprite, false);
            itemCooldown.type = Image.Type.Filled;
            itemCooldown.fillMethod = Image.FillMethod.Radial360;
            itemCooldown.fillOrigin = (int)Image.Origin360.Top;
            itemCooldown.fillClockwise = false;
            itemCooldown.fillAmount = 0f;
            itemCooldown.raycastTarget = false;

            itemNameText = NewText(button, "Name", "", 50, Color.white, TextAnchor.MiddleCenter);
            SetAnchors(itemNameText.rectTransform, new Vector2(0f, 0.45f), new Vector2(1f, 0.85f));
            itemCountText = NewText(button, "Count", "", 40, Color.white, TextAnchor.MiddleCenter);
            SetAnchors(itemCountText.rectTransform, new Vector2(0f, 0.15f), new Vector2(1f, 0.45f));

            // 아이템 슬롯 3칸 (버튼 왼쪽)
            for (int i = 0; i < slotImages.Length; i++)
            {
                int index = i;
                var slot = NewRect("Slot" + i, safeArea);
                Place(slot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-340f - i * 170f, 135f), new Vector2(150f, 150f));
                slotImages[i] = AddImage(slot, Dark, circleSprite, false);
                var slotButton = slot.gameObject.AddComponent<Button>();
                slotButton.targetGraphic = slotImages[i];
                slotButton.onClick.AddListener(() => { if (items) items.Select(index); });
                slotTexts[i] = NewText(slot, "Label", "", 30, Cream, TextAnchor.MiddleCenter);
            }

            // 알림
            toastText = NewText(safeArea, "Toast", "", 46, Color.white, TextAnchor.MiddleCenter);
            SetAnchors(toastText.rectTransform, new Vector2(0.05f, 0.6f), new Vector2(0.95f, 0.68f));
            toastText.enabled = false;

            // 시작 화면 (아무 곳이나 탭하면 시작)
            var start = NewRect("StartPanel", root);
            Stretch(start);
            var startImage = AddImage(start, new Color(0f, 0f, 0f, 0.55f), null, false);
            var startButton = start.gameObject.AddComponent<Button>();
            startButton.targetGraphic = startImage;
            startButton.onClick.AddListener(() => { if (game) game.StartRun(); });
            var title = NewText(start, "Title", "Honk!", 200, Orange, TextAnchor.MiddleCenter);
            SetAnchors(title.rectTransform, new Vector2(0f, 0.62f), new Vector2(1f, 0.8f));
            var help = NewText(start, "Help",
                "탈출한 거위를 잡아라!\n\n" +
                "좌우 스와이프 : 레인 이동\n" +
                "위로 스와이프 : 점프\n" +
                "아이템 버튼 : 투망 · 확성기 · 옥수수\n\n" +
                "PC : A/D 이동, Space 점프, E 아이템, 1~3 선택",
                40, Cream, TextAnchor.UpperCenter);
            SetAnchors(help.rectTransform, new Vector2(0.08f, 0.3f), new Vector2(0.92f, 0.6f));
            var tap = NewText(start, "Tap", "화면을 탭해서 시작", 56, Color.white, TextAnchor.MiddleCenter);
            SetAnchors(tap.rectTransform, new Vector2(0f, 0.18f), new Vector2(1f, 0.26f));
            startPanel = start.gameObject;

            // 결과 화면
            var result = NewRect("ResultPanel", root);
            Stretch(result);
            AddImage(result, new Color(0f, 0f, 0f, 0.65f), null, false);
            resultTitle = NewText(result, "Title", "", 130, Orange, TextAnchor.MiddleCenter);
            SetAnchors(resultTitle.rectTransform, new Vector2(0f, 0.58f), new Vector2(1f, 0.72f));
            resultBody = NewText(result, "Body", "", 48, Cream, TextAnchor.UpperCenter);
            SetAnchors(resultBody.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.57f));
            var restart = NewRect("RestartButton", result);
            Place(restart, new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 160f));
            var restartImage = AddImage(restart, Green, roundSprite, true);
            var restartButton = restart.gameObject.AddComponent<Button>();
            restartButton.targetGraphic = restartImage;
            restartButton.onClick.AddListener(() => { if (game) game.ResetRun(); });
            NewText(restart, "Label", "다시 하기", 56, Color.white, TextAnchor.MiddleCenter);
            resultPanel = result.gameObject;
            resultPanel.SetActive(false);
        }

        void ApplySafeArea()
        {
            appliedSafeArea = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Vector2 min = appliedSafeArea.position;
            Vector2 max = appliedSafeArea.position + appliedSafeArea.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            safeArea.anchorMin = min;
            safeArea.anchorMax = max;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static Image AddImage(RectTransform rt, Color color, Sprite sprite, bool sliced)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return img;
        }

        Text NewText(RectTransform parent, string name, string content, int size, Color color, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            Stretch(rt);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.55f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>둥근 모서리 사각형 스프라이트(9-slice). radius가 size/2이면 원.</summary>
        static Sprite MakeRoundSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
