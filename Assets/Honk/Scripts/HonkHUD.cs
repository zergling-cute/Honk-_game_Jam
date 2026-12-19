using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Honk
{
    /// <summary>
    /// 세로 화면 HUD를 실행 시 코드로 만든다: 거리 게이지, 아이템 버튼과 슬롯 3칸, 시작/결과 화면.
    /// 기준 해상도 1080x1920. 메인과 인게임 모두 9:16 화면으로 고정하고, 그 안의 Safe Area에 배치한다.
    /// </summary>
    public partial class HonkHUD : MonoBehaviour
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
        Vector2Int appliedScreen;
        readonly RectTransform[] bars = new RectTransform[4];
        const float FrameAspect = 9f / 16f;
        const float BleedScale = 1.01f; // 화면을 채우는 그림은 가장자리 틈이 없게 살짝 크게 그린다.

        // 거리 게이지: 농부와 거위 얼굴이 앞뒤로 엎치락뒤치락하며 쫓고 쫓긴다.
        RectTransform distanceBar, farmerBadge;
        readonly RectTransform[] farmerWind = new RectTransform[3], gooseWind = new RectTransform[3];
        Color gaugeColor = Orange;
        float shownGap, gapSpeed;
        RectTransform taunt;
        CanvasGroup tauntFade;
        float tauntStart;
        const float TauntTime = 1.7f;
        Image tauntImage, surpriseImage, mishapImage;
        RectTransform mishap;
        CanvasGroup mishapFade;
        float surpriseStart, mishapStart;
        Sprite teasing, laughing, goosePanic, gooseNetted, gooseFed, farmerDizzy, farmerMuddy;
        readonly Image[] slotImages = new Image[3];
        readonly Image[] slotIcons = new Image[3];
        readonly RectTransform[] slotGlows = new RectTransform[3];
        readonly Image[] masks = new Image[3];
        readonly Sprite[] icons = new Sprite[3];
        Image[,] pips;
        GameObject startPanel;
        CanvasGroup titleFade;
        RawImage titleArt, titleGoose;
        CanvasGroup loadingFade;
        RectTransform catchArrow;
        RectTransform sprintBar, sprintFill;
        const float ItemPopupTime = 0.9f;
        CanvasGroup itemPopup;
        Image popupItem, popupMark;
        Sprite[] popupItems;
        Sprite popupHourglass, popupCross;
        float popupStart = -10f;
        float catchArrowShown;
        RectTransform loadingStage, loadingFill, loadingFarmer, loadingGoose;
        RectTransform settingsArt, settingsContent;
        readonly RectTransform[] echoes = new RectTransform[3];
        GameObject resultPanel;

        RectTransform shout, impact, arrows, gooseBadge;
        CanvasGroup shoutFade, surpriseFade;
        RectTransform surprise;
        Sprite slowMark, stunMark, cornMark;
        readonly Image[] sparks = new Image[12];
        readonly RectTransform[] rays = new RectTransform[12];
        float shoutStart, hitStart;
        ItemType lastHit;
        Camera chaseCamera;

        Image damageEdge;
        float damageAt = -10f, damageStrength;
        RectTransform escapeTrail;
        CanvasGroup sprintGroup;
        RectTransform sprintFace, lightning;
        readonly RectTransform[] streaks = new RectTransform[32];
        GameObject menu, pauseButton, pauseActions;
        Text countdown;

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
                game.farmer.OnDamage += FlashDamage;
                game.farmer.OnTripped += StartMishap;
            }
            if (items)
            {
                items.OnChanged += RefreshItems;
                items.OnShout += StartShout;
                items.OnHit += StartImpact;
                items.OnMiss += StartTaunt;
            items.OnUsed += ShowItemUsed;
            items.OnBlocked += ShowItemBlocked;
            }
        }

        void OnDisable()
        {
            if (game)
            {
                game.OnStateChanged -= HandleState;
                if (game.farmer)
                {
                    game.farmer.OnDamage -= FlashDamage;
                    game.farmer.OnTripped -= StartMishap;
                }
            }
            if (items)
            {
                items.OnChanged -= RefreshItems;
                items.OnShout -= StartShout;
                items.OnHit -= StartImpact;
                items.OnMiss -= StartTaunt;
            items.OnUsed -= ShowItemUsed;
            items.OnBlocked -= ShowItemBlocked;
            }
        }

        void Update()
        {
            if (safeArea && (Screen.safeArea != appliedSafeArea ||
                appliedScreen != new Vector2Int(Screen.width, Screen.height))) ApplyLayout();
            if (!game || !config) return;

            bool danger = game.IsPlaying && !game.Escaping && game.Distance <= config.dangerDistance;
            gaugeColor = danger ? Color.Lerp(Orange, Red, Mathf.PingPong(Time.time * 4f, 1f)) : Orange;
            if (!items) return;
            float shared = items.Lock01;
            for (int i = 0; i < masks.Length; i++)
            {
                masks[i].fillAmount = Mathf.Max(shared, items.Cooldown01((ItemType)i));
                slotImages[i].color = items.GetCharges((ItemType)i) == 0 ? Disabled : Dark;
                slotIcons[i].color = new Color(1f, 1f, 1f, items.GetCharges((ItemType)i) == 0 ? 0.35f : 1f);
            }
            UpdateSlotGlows();
            UpdateKeyHints();
        }

        void HandleState(GameState state)
        {
            damageAt = -10f;
            shout.gameObject.SetActive(false);
            surprise.gameObject.SetActive(false);
            mishap.gameObject.SetActive(false);
            taunt.gameObject.SetActive(false);
            impact.gameObject.SetActive(false);
            gooseBadge.localScale = Vector3.one;
            startPanel.SetActive(state == GameState.Ready || state == GameState.Intro);
            // 전에 누른 버튼이 선택된 채 남으면 Enter·Space가 그 버튼을 누른다.
            if (state == GameState.Ready && EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (startPanel.activeSelf) UpdateTitle();
            bool caught = state == GameState.Caught;
            // 결과창은 끝 연출이 지난 뒤 UpdateResult가 연다.
            resultPanel.SetActive(false);
            UpdateResult();
            RefreshItems();
        }

        // 시작 연출로 조작이 막힌 동안 아이템 버튼 테두리를 빛내 눌러 보게 한다.
        RectTransform BuildSlotGlow(RectTransform slot)
        {
            var glow = NewRect("Glow", slot);
            Stretch(glow);
            var gold = new Color(1f, 0.9f, 0.3f);
            var ring = NewRect("Ring", glow);
            SetAnchors(ring, Vector2.one * -0.09f, Vector2.one * 1.09f);
            AddImage(ring, gold, RingSprite(), false).raycastTarget = false;
            var star = StarSprite();
            for (int i = 0; i < 2; i++)
            {
                var spark = NewRect("Spark" + i, glow);
                Place(spark, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 52f);
                AddImage(spark, Color.white, star, false).raycastTarget = false;
            }
            glow.gameObject.SetActive(false);
            return glow;
        }

        void UpdateSlotGlows()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < slotGlows.Length; i++)
            {
                var glow = slotGlows[i];
                bool on = game.Escaping && items.GetCharges((ItemType)i) > 0;
                glow.gameObject.SetActive(on);
                if (!on) continue;
                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 9f);
                var ring = glow.GetChild(0);
                ring.localScale = Vector3.one * (1f + 0.04f * pulse);
                var image = ring.GetComponent<Image>();
                var color = image.color;
                color.a = 0.55f + 0.45f * pulse;
                image.color = color;
                // 반짝이 두 개가 테두리를 마주 보고 돈다.
                for (int k = 0; k < 2; k++)
                {
                    var spark = (RectTransform)glow.GetChild(1 + k);
                    float angle = now * 4f + i * 2f + k * Mathf.PI;
                    spark.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 98f;
                    spark.localScale = Vector3.one * (0.65f + 0.35f * Mathf.Sin(now * 13f + k * 2f));
                }
            }
        }

        // 가운데는 비고 테두리 선 둘레로 빛이 번지는 고리.
        static Sprite RingSprite()
        {
            const int size = 256;
            float edge = size * 0.5f / 1.18f; // 버튼 바깥 둘레
            return AlphaSprite(size, (x, y) =>
            {
                float d = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - edge);
                return Mathf.Max(Mathf.Clamp01(7f - d), 0.6f * Mathf.Clamp01(1f - d / 20f));
            });
        }

        // 네 갈래 반짝임.
        static Sprite StarSprite()
        {
            const int size = 64;
            return AlphaSprite(size, (x, y) =>
            {
                float u = Mathf.Abs(x) / (size * 0.5f), v = Mathf.Abs(y) / (size * 0.5f);
                return Mathf.Clamp01((1f - (Mathf.Sqrt(u) + Mathf.Sqrt(v))) * 4f);
            });
        }

        // alpha는 그림 가운데를 (0, 0)으로 본 좌표를 받는다.
        static Sprite AlphaSprite(int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f));
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
        }

        void RefreshItems()
        {
            if (!items) return;
            for (int i = 0; i < slotImages.Length; i++)
            {
                for (int j = 0; j < pips.GetLength(1); j++)
                    pips[i,j].color = j < items.GetCharges((ItemType)i) ? Cream : Disabled;
            }
        }

        // Pixel symbols avoid reliance on system emoji fonts.
        static Sprite Symbol(params string[] rows)
        {
            int n = rows.Length;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    char c = rows[n - 1 - y][x];
                    Color color = c switch
                    {
                        '.' => Color.clear,
                        'y' => new Color32(255, 220, 65, 255),
                        'g' => Green,
                        'k' => new Color32(43, 29, 38, 255),
                        'b' => new Color32(116, 57, 34, 255),
                        's' => new Color32(255, 190, 137, 255),
                        'o' => Orange,
                        'r' => Red,
                        'h' => Cream,
                        _ => Color.white
                    };
                    tex.SetPixel(x, y, color);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0,0,n,n), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
        }

        // Sticker art supplied for the game, under Resources/Emoji.
        static Sprite Sticker(string name)
        {
            var tex = Resources.Load<Texture2D>("Emoji/" + name);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
        }

        static Image Icon(RectTransform parent, Sprite sprite, float y, float size)
        {
            var rt = NewRect("Icon", parent);
            Place(rt, new Vector2(0.5f, y), Vector2.one * 0.5f, Vector2.zero, Vector2.one * size);
            var img = AddImage(rt, Color.white, sprite, false);
            img.raycastTarget = false;
            return img;
        }

        // 게이지 뒤에 깔리는 반투명 눈금 바. 처음에 만들어야 얼굴과 바람선 뒤에 그려진다.
        void BuildTrack(RectTransform bar)
        {
            var track = NewRect("Track", bar);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.anchoredPosition = Vector2.zero;
            // 화면 중앙 기준 좌우 대칭. 오른쪽 일시정지 버튼 앞에서 끝난다.
            track.sizeDelta = new Vector2(-24f, 24f);
            AddImage(track, new Color(0.18f, 0.28f, 0.34f, 0.35f), roundSprite, true).raycastTarget = false;

            const int Steps = 12;
            for (int i = 0; i <= Steps; i++)
            {
                bool center = i == Steps / 2;
                bool end = i == 0 || i == Steps;
                var tick = NewRect("Tick", track);
                Place(tick, new Vector2((float)i / Steps, 0.5f), Vector2.one * 0.5f, Vector2.zero,
                    new Vector2(center ? 11f : 6f, center ? 74f : end ? 50f : 36f));
                AddImage(tick, new Color(1f, 1f, 1f, center ? 0.95f : 0.65f), roundSprite, true).raycastTarget = false;
            }
        }

        // 아래를 가리키는 둥근 화살표. 갈색 테두리와 노랑→주황 채움을 코드로 그린다.
        static Sprite ArrowSprite()
        {
            const int Size = 128;
            var shape = new[] { new Vector2(44, 116), new Vector2(84, 116), new Vector2(84, 66), new Vector2(108, 66),
                new Vector2(64, 14), new Vector2(20, 66), new Vector2(44, 66) };
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var border = new Color(0.36f, 0.16f, 0.05f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = false;
                    float edge = float.MaxValue;
                    for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                    {
                        Vector2 a = shape[j], b = shape[i];
                        if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                        var line = b - a;
                        float along = Mathf.Clamp01(Vector2.Dot(p - a, line) / line.sqrMagnitude);
                        edge = Mathf.Min(edge, Vector2.Distance(p, a + line * along));
                    }
                    float signed = inside ? edge : -edge;
                    var fill = Color.Lerp(new Color(1f, 0.58f, 0.05f), new Color(1f, 0.92f, 0.22f), (float)y / Size);
                    var color = Color.Lerp(border, fill, Mathf.Clamp01(signed - 2f));
                    color.a = Mathf.Clamp01(signed + 9f); // 바깥으로 9픽셀까지가 테두리
                    tex.SetPixel(x, y, color);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
        }

        // 화면 가운데에 잠깐 뜨는 [아이템 + 모래시계] 또는 [아이템 + X].
        void BuildItemPopup()
        {
            popupItems = new Sprite[3];
            for (int i = 0; i < popupItems.Length; i++) popupItems[i] = PopupSprite(((ItemType)i).ToString());
            popupHourglass = PopupSprite("Hourglass");
            popupCross = PopupSprite("X");
            var root = NewRect("ItemPopup", safeArea);
            Place(root, new Vector2(0.5f, 0.52f), Vector2.one * 0.5f, Vector2.zero, new Vector2(227f, 113f));
            itemPopup = root.gameObject.AddComponent<CanvasGroup>();
            itemPopup.blocksRaycasts = false;
            popupItem = PopupImage(root, "Item", -55f);
            popupMark = PopupImage(root, "Mark", 55f);
            root.gameObject.SetActive(false);
        }

        static Sprite PopupSprite(string name)
        {
            var texture = Resources.Load<Texture2D>("ItemUse/" + name);
            return texture ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect) : null;
        }

        Image PopupImage(RectTransform parent, string name, float x)
        {
            var rect = NewRect(name, parent);
            Place(rect, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(x, 0f), Vector2.one * 113f);
            var image = AddImage(rect, Color.white, null, false);
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        void ShowItemUsed(ItemType type) => ShowItemPopup(type, popupHourglass);

        void ShowItemBlocked(ItemType type) => ShowItemPopup(type, popupCross);

        void ShowItemPopup(ItemType type, Sprite mark)
        {
            popupItem.sprite = popupItems[(int)type];
            popupMark.sprite = mark;
            popupStart = Time.time;
            UpdateItemPopup();
            UpdateComic();
            UpdateWardrobe();
            UpdateResult();
            UpdateBackdrop();
            // 끝 연출 중에는 게이지와 아이템 버튼을 치운다.
            bool cinema = game.SceneRunning;
            distanceBar.gameObject.SetActive(!cinema);
            foreach (var slot in slotImages) slot.gameObject.SetActive(!cinema);
        }

        void UpdateItemPopup()
        {
            float t = Time.time - popupStart;
            bool show = game.State == GameState.Playing && t < ItemPopupTime;
            itemPopup.gameObject.SetActive(show);
            if (!show) return;
            // 톡 튀어나와 잠깐 머문 뒤 사라진다.
            float pop = Mathf.Clamp01(t / 0.15f);
            itemPopup.transform.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, pop) + 0.15f * Mathf.Sin(pop * Mathf.PI));
            itemPopup.alpha = Mathf.Clamp01((ItemPopupTime - t) / 0.2f);
            // 모래시계는 갸웃거리고, X는 좌우로 흔든다.
            var mark = popupMark.rectTransform;
            bool cross = popupMark.sprite == popupCross;
            mark.localRotation = Quaternion.Euler(0f, 0f, cross ? 0f : Mathf.Sin(t * 12f) * 12f);
            mark.anchoredPosition = new Vector2(82f + (cross ? Mathf.Sin(t * 45f) * 10f * Mathf.Clamp01(1f - t / 0.35f) : 0f), 0f);
        }

        void BuildSprintBar()
        {
            sprintBar = NewRect("SprintBar", safeArea);
            // 얇은 막대라 모서리만 살짝 둥근 스프라이트를 쓴다. 큰 반지름은 끝이 뾰족해진다.
            var blunt = MakeRoundSprite(16, 5);
            AddImage(sprintBar, new Color32(43, 29, 38, 150), blunt, true).raycastTarget = false;
            var track = NewRect("Track", sprintBar);
            Stretch(track);
            track.offsetMin = Vector2.one * 3f;
            track.offsetMax = Vector2.one * -3f;
            sprintFill = NewRect("Fill", track);
            Stretch(sprintFill);
            AddImage(sprintFill, Orange, blunt, true).raycastTarget = false;
            sprintBar.gameObject.SetActive(false);
        }

        // 월드 좌표를 SafeArea 앵커로 바꾼다. 카메라 화면 비율 → 전체 화면 비율 → SafeArea 안.
        Vector2 AnchorOf(Vector3 world)
        {
            var view = Camera.main.rect;
            var point = (Vector2)Camera.main.WorldToViewportPoint(world);
            var screen = view.position + Vector2.Scale(point, view.size);
            var span = safeArea.anchorMax - safeArea.anchorMin;
            return new Vector2((screen.x - safeArea.anchorMin.x) / span.x, (screen.y - safeArea.anchorMin.y) / span.y);
        }

        // 거위 머리 위 질주 게이지. 가로 길이는 거위가 있는 자리의 차선 폭보다 좁다.
        void UpdateSprintBar()
        {
            bool show = game.State == GameState.Playing && !game.Escaping && Camera.main;
            sprintBar.gameObject.SetActive(show);
            if (!show) return;
            var head = game.goose.transform.position + Vector3.up * 2.75f;
            var half = Vector3.right * (config.laneWidth * 0.45f);
            var left = AnchorOf(head - half);
            var right = AnchorOf(head + half);
            sprintBar.anchorMin = new Vector2(left.x, left.y);
            sprintBar.anchorMax = new Vector2(right.x, left.y);
            sprintBar.pivot = new Vector2(0.5f, 0.5f);
            sprintBar.anchoredPosition = Vector2.zero;
            sprintBar.sizeDelta = new Vector2(0f, 16f);
            float gauge = game.goose.SprintGauge;
            sprintFill.anchorMax = new Vector2(Mathf.Clamp01(gauge), 1f);
            sprintFill.gameObject.SetActive(gauge > 0.02f);
            // 거의 다 차면 깜빡여 곧 질주한다는 것을 알리고, 질주 중에는 빨갛게 줄어든다.
            var color = game.goose.IsSprinting ? Red :
                gauge > 0.75f && Mathf.Repeat(Time.time * 6f, 1f) > 0.5f ? Cream : Orange;
            color.a = 0.85f;
            sprintFill.GetComponent<Image>().color = color;
        }

        void BuildCatchArrow()
        {
            catchArrow = NewRect("CatchArrow", safeArea);
            Place(catchArrow, Vector2.one * 0.5f, new Vector2(0.5f, 0f), Vector2.zero, Vector2.one * 110f);
            AddImage(catchArrow, Color.white, ArrowSprite(), false).raycastTarget = false;
            catchArrow.gameObject.SetActive(false);
        }

        // 나란히 달리는 동안 거위 머리 위에서 통통 튄다. 켜지고 꺼질 때는 짧게 커지고 작아진다.
        void UpdateCatchArrow()
        {
            bool show = game.SideBySide;
            catchArrowShown = game.State != GameState.Playing ? 0f :
                Mathf.MoveTowards(catchArrowShown, show ? 1f : 0f, Time.deltaTime / 0.15f);
            catchArrow.gameObject.SetActive(catchArrowShown > 0f && Camera.main);
            if (!catchArrow.gameObject.activeSelf) return;
            float bounce = Mathf.Abs(Mathf.Sin(Time.time * 6f));
            var head = game.goose.transform.position + Vector3.up * (3.2f + 0.35f * bounce);
            catchArrow.anchorMin = catchArrow.anchorMax = AnchorOf(head);
            catchArrow.anchoredPosition = Vector2.zero;
            float pop = Mathf.SmoothStep(0f, 1f, catchArrowShown);
            // 바닥에 닿는 순간 살짝 눌린다.
            float squash = 0.12f * (1f - Mathf.Clamp01(bounce * 4f));
            catchArrow.localScale = new Vector3(pop * (1f + squash), pop * (1f - squash), 1f);
        }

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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = (RectTransform)canvasGO.transform;

            damageEdge = MakeEdge(root);
            safeArea = NewRect("SafeArea", root);
            Stretch(safeArea);

            for (int i = 0; i < icons.Length; i++) icons[i] = ItemArt.Get((ItemType)i);
            pips = new Image[3, config.maxCharges];

            // 거리 게이지: 두 얼굴 사이 간격이 추격 거리다.
            var bar = NewRect("DistanceBar", safeArea);
            bar.anchorMin = new Vector2(0.1f, 1f);
            bar.anchorMax = new Vector2(0.9f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -190f);
            bar.sizeDelta = new Vector2(0f, 46f);
            distanceBar = bar;
            BuildTrack(bar);
            for (int i = 0; i < farmerWind.Length * 2; i++)
            {
                var wind = NewRect("Wind", bar);
                AddImage(wind, Cream, roundSprite, true).raycastTarget = false;
                if (i < 3) farmerWind[i] = wind;
                else gooseWind[i - 3] = wind;
            }
            // Anchor the two portraits on opposite sides of the gap so both stay visible at capture.
            var farmerFace = Sticker("gauge_farmer");
            var gooseFace = Sticker("gauge_goose");
            var farmer = farmerBadge = Icon(bar, farmerFace, 0.5f, 195f).rectTransform;
            var goose = Icon(bar, gooseFace, 0.5f, 98f).rectTransform; // 농부의 절반 크기
            farmer.name = "FarmerFace";
            goose.name = "GooseFace";
            gooseBadge = goose;
            BuildSprint();
            BuildFeedback();
            BuildSprintBar();
            BuildItemPopup();
            BuildCatchArrow();
            farmer.anchorMin = farmer.anchorMax = goose.anchorMin = goose.anchorMax = new Vector2(0f, 0.5f);

            // Each slot fires its item directly.
            for (int i = 0; i < slotImages.Length; i++)
            {
                int index = i;
                var slot = NewRect("Slot" + i, safeArea);
                Place(slot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2((i - 1) * 226f, 72f), Vector2.one * 192f);
                slotImages[i] = AddImage(slot, Dark, circleSprite, false);
                var slotButton = slot.gameObject.AddComponent<Button>();
                slotButton.targetGraphic = slotImages[i];
                slotButton.onClick.AddListener(() => { if (items) items.UseSlot(index); });
                slotIcons[i] = Icon(slot, icons[i], 0.52f, 150f);
                var hotkey = NewText(slot, "Key", (i + 1).ToString(), 30, Cream, TextAnchor.MiddleCenter);
                SetAnchors(hotkey.rectTransform, new Vector2(0, 0.76f), Vector2.one);
                for (int j = 0; j < config.maxCharges; j++)
                {
                    var pip = pips[i,j] = Icon(slot, circleSprite, 0.16f, 14f);
                    pip.rectTransform.anchoredPosition = Vector2.right * (j - (config.maxCharges - 1) * 0.5f) * 22f;
                }
                var cooldown = NewRect("Cooldown", slot);
                Stretch(cooldown);
                var mask = masks[i] = AddImage(cooldown, new Color(0, 0, 0, 0.55f), circleSprite, false);
                mask.type = Image.Type.Filled;
                mask.fillMethod = Image.FillMethod.Radial360;
                mask.fillOrigin = (int)Image.Origin360.Top;
                mask.fillClockwise = false;
                mask.raycastTarget = false;
                slotGlows[i] = BuildSlotGlow(slot);
            }
            BuildKeyHints(safeArea);

            // 시작 화면 (아무 곳이나 탭하면 시작)
            BuildTitle(root);

            var result = NewRect("ResultPanel", root);
            Stretch(result);
            AddImage(result, Color.clear, null, false); // 뒤쪽 터치 막기
            BuildResult(result);
            resultPanel = result.gameObject;
            resultPanel.SetActive(false);
            BuildPause(root);
            foreach (var buttonControl in root.GetComponentsInChildren<Button>(true))
                buttonControl.navigation = new Navigation { mode = Navigation.Mode.None };
            // Last siblings, so effects sliding in from outside the frame stay hidden.
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = NewRect("FrameBar", root);
                AddImage(bars[i], new Color32(30, 49, 63, 255), null, false).raycastTarget = false;
            }
            ApplyLayout();
        }

        static Image MakeEdge(RectTransform root)
        {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs(2f * x / (n - 1) - 1f);
                    float v = Mathf.Abs(2f * y / (n - 1) - 1f);
                    float edge = 1f - (1f - Mathf.Pow(u, 6f)) * (1f - Mathf.Pow(v, 8f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
                }
            texture.Apply();
            var rect = NewRect("DamageEdge", root);
            Stretch(rect);
            var image = AddImage(rect, Color.clear,
                Sprite.Create(texture, new Rect(0, 0, n, n), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect), false);
            image.raycastTarget = false;
            return image;
        }

        void FlashDamage(float strength)
        {
            damageAt = Time.time;
            damageStrength = strength;
        }

        void BuildPause(RectTransform root)
        {
            var fast = Symbol("##..##...",".##..##..","..##..##.","...##..##","...##..##","...##..##","..##..##.",".##..##..","##..##...");
            var trail = Icon(gooseBadge, fast, 0.5f, 85f);
            escapeTrail = trail.rectTransform;
            escapeTrail.name = "Breakaway";
            trail.color = new Color32(54, 245, 255, 255);
            var border = trail.gameObject.AddComponent<Outline>();
            border.effectColor = new Color32(16, 47, 88, 255);
            border.effectDistance = new Vector2(4, -4);
            escapeTrail.gameObject.SetActive(false);

            // 인게임 정지(설정) 버튼은 메인의 설정 버튼 그림을 쓴다.
            var plate = Layer("Pause", safeArea, "SettingsBase");
            plate.raycastTarget = true;
            var pause = plate.gameObject.AddComponent<Button>();
            pause.targetGraphic = plate;
            FitIcon(plate.rectTransform, "SettingsIcon", 0.6f);
            pauseButton = pause.gameObject;
            var pauseRect = plate.rectTransform;
            Place(pauseRect, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.one);
            // 88짜리 버튼 중심. 위와 오른쪽 여백이 똑같이 24다.
            pauseRect.anchoredPosition = new Vector2(-68f, -68f);
            pauseRect.sizeDelta = Vector2.one * 88f;
            pause.onClick.AddListener(game.ToggleMenu);

            var panel = NewRect("PauseMenu", root);
            Stretch(panel);
            menu = panel.gameObject;
            var backdrop = NewRect("Backdrop", panel);
            Bleed(backdrop);
            var shade = AddImage(backdrop, new Color(0.05f, 0.07f, 0.12f, 0.6f), null, false);
            var dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = shade;
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(CloseSettings);
            // Both entry points use the same controls, so the toggle values stay in sync.
            BuildSettings(panel);
            menu.SetActive(false);
            countdown = NewText(root, "Countdown", "", 220, Cream, TextAnchor.MiddleCenter);
            countdown.enabled = false;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void UpdateRunFeedback()
        {
            pauseButton.SetActive(game.IsPlaying);
            menu.SetActive(game.MenuOpen || game.TitleSettingsOpen);
            // 인게임은 창(y 424)부터 버튼 아래(y 1102)까지가 화면 위아래 여백이 같도록 올린다. (720x1280 기준)
            float lift = game.MenuOpen ? (424f + 1102f - 1280f) * 0.5f / 1280f : 0f;
            settingsContent.anchorMin = new Vector2(0f, lift);
            settingsContent.anchorMax = new Vector2(1f, 1f + lift);
            pauseActions.SetActive(game.MenuOpen);
            countdown.enabled = game.Countdown > 0f;
            if (countdown.enabled)
            {
                int digit = Mathf.CeilToInt(game.Countdown);
                countdown.text = digit == 3 ? "3" : digit == 2 ? "2" : "1";
                countdown.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Pow(game.Countdown - digit + 1f, 6f));
            }
            float fade = Mathf.Clamp01(1f - (Time.time - damageAt) / 0.58f);
            damageEdge.color = new Color(1f, 0.025f, 0.04f, damageStrength * fade * fade);
            bool escaping = game.IsPlaying && game.goose.BreakingAway && !game.goose.IsSprinting;
            escapeTrail.gameObject.SetActive(escaping);
            if (escaping)
            {
                float beat = Mathf.Repeat(Time.time * 2f, 1f);
                escapeTrail.anchoredPosition = new Vector2(-120f + 44f * beat, -105f);
                gooseBadge.anchoredPosition = Vector2.up * (12f * Mathf.Abs(Mathf.Sin(beat * Mathf.PI)));
                gaugeColor = Color.Lerp(Orange, new Color32(0, 175, 232, 255), 0.7f + 0.3f * Mathf.Sin(beat * 6.28f));
            }
            else gooseBadge.anchoredPosition = Vector2.zero;
        }

        void BuildSprint()
        {
            var panel = NewRect("Sprint", safeArea);
            Stretch(panel);
            panel.SetAsFirstSibling();
            sprintGroup = panel.gameObject.AddComponent<CanvasGroup>();
            sprintGroup.blocksRaycasts = false;
            for (int i = 0; i < streaks.Length; i++)
            {
                var line = streaks[i] = NewRect("SpeedLine", panel);
                var image = AddImage(line, i % 3 == 0 ? new Color32(255, 217, 45, 230) :
                    new Color32(255, 255, 255, 178), null, false);
                image.raycastTarget = false;
            }
            sprintFace = NewRect("SprintFace", panel);
            Place(sprintFace, new Vector2(1f, 0.74f), Vector2.one * 0.5f, Vector2.zero, new Vector2(320f, 190f));
            for (int i = 0; i < 4; i++)
            {
                var tail = NewRect("Wind", sprintFace);
                Place(tail, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(95, 57 - i * 38),
                    new Vector2(i % 2 == 0 ? 165 : 115, 12));
                AddImage(tail, i % 2 == 0 ? Cream : Orange, null, false).raycastTarget = false;
            }
            Icon(sprintFace, Sticker("goose_running"), 0.5f, 260f).rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var bolt = Symbol("....yyyy.","...yyyy..","..yyyy...","..yyyyyy.","...yyyy..","...yyy...","..yyy....","..yy.....",".y.......");
            lightning = Icon(sprintFace, bolt, 0.5f, 138f).rectTransform;
            lightning.anchoredPosition = new Vector2(-165, 14);
            var edge = lightning.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color32(90, 42, 14, 255);
            edge.effectDistance = new Vector2(6, -6);
            panel.gameObject.SetActive(false);
        }

        void UpdateSprint()
        {
            var bird = game.goose;
            sprintGroup.gameObject.SetActive(bird.IsSprinting);
            if (!bird.IsSprinting) return;
            float p = bird.SprintProgress;
            float enter = Mathf.Clamp01(p * 8f);
            sprintGroup.alpha = Mathf.Clamp01((1f - p) * 7f);
            sprintFace.anchoredPosition = new Vector2(Mathf.Lerp(190, -185, 1f - (1f - enter) * (1f - enter)),
                10f * Mathf.Sin(Time.time * 32f));
            sprintFace.localRotation = Quaternion.Euler(0, 0, 8f);
            lightning.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(Time.time * 26f));
            gaugeColor = Color.Lerp(Orange, Color.yellow, Mathf.PingPong(Time.time * 7f, 1f));
            gooseBadge.localScale = Vector3.one * (1f + 0.13f * Mathf.Sin(Time.time * 28f));

            // Start at the bird and sweep outward. Keep the middle of the track unobstructed.
            Vector2 origin = BirdPosition(bird);
            Vector2 size = safeArea.rect.size;
            for (int i = 0; i < streaks.Length; i++)
            {
                float t = Mathf.Repeat(Time.time * (2.4f + i % 5 * 0.22f) + i * 0.618f, 1f);
                Vector2 end = new Vector2(i % 2 == 0 ? -0.65f : 0.65f, (i / 2 - 7.5f) * 0.074f) * size;
                Vector2 direction = end - origin;
                var line = streaks[i];
                line.anchoredPosition = Vector2.Lerp(origin, end, 0.4f + 0.6f * t);
                line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                line.sizeDelta = new Vector2(direction.magnitude * (0.12f + t * 0.19f), (3 + i % 4) * Mathf.Sin(t * Mathf.PI));
            }
        }

        Vector2 BirdPosition(GooseAI bird)
        {
            if (!chaseCamera) chaseCamera = Camera.main;
            if (!chaseCamera) return Vector2.zero;
            var screen = chaseCamera.WorldToScreenPoint(bird.transform.position + Vector3.up);
            var canvas = safeArea.GetComponentInParent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safeArea, screen, uiCamera, out var local);
            return local;
        }

        void BuildFeedback()
        {
            shout = NewRect("Shout", safeArea);
            Place(shout, new Vector2(0f, 0.74f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(500f, 210f));
            shoutFade = shout.gameObject.AddComponent<CanvasGroup>();
            shoutFade.blocksRaycasts = false;
            Icon(shout, Sticker("farmer_megaphone"), 0.5f, 340f).rectTransform.anchoredPosition = Vector2.left * 85f;
            var cry = NewText(shout, "ShoutMarks", "!@#$!@#$", 56, Cream, TextAnchor.MiddleCenter);
            SetAnchors(cry.rectTransform, new Vector2(0.62f, 0.55f), new Vector2(1.3f, 1.2f));
            cry.horizontalOverflow = HorizontalWrapMode.Overflow;
            cry.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
            cry.GetComponent<Outline>().effectDistance = new Vector2(4, -4);
            cry.GetComponent<Outline>().effectColor = new Color32(67, 23, 14, 255);
            shout.gameObject.SetActive(false);

            surprise = NewRect("StartledGoose", safeArea);
            Place(surprise, new Vector2(1f, 0.74f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(350f, 230f));
            surpriseFade = surprise.gameObject.AddComponent<CanvasGroup>();
            surpriseFade.blocksRaycasts = false;
            goosePanic = Sticker("goose_surprised");
            gooseNetted = Sticker("goose_caught");
            gooseFed = Sticker("goose_corn");
            surpriseImage = Icon(surprise, goosePanic, 0.5f, 340f);
            surprise.gameObject.SetActive(false);

            farmerDizzy = Sticker("farmer_dizzy");
            farmerMuddy = Sticker("farmer_mud");
            mishap = NewRect("FarmerMishap", safeArea);
            Place(mishap, new Vector2(0f, 0.69f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 360f));
            mishapFade = mishap.gameObject.AddComponent<CanvasGroup>();
            mishapFade.blocksRaycasts = false;
            mishapImage = Icon(mishap, farmerDizzy, 0.5f, 360f);
            mishap.gameObject.SetActive(false);
            // 투망이 빗나가면 거위가 날개를 흔들고 혀를 날름거리며 약 올린다.
            BuildTaunt();
            impact = NewRect("GooseImpact", safeArea);
            Place(impact, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            for (int i = 0; i < rays.Length; i++)
            {
                var ray = rays[i] = NewRect("Spark", impact);
                var img = sparks[i] = AddImage(ray, i % 2 == 0 ? Cream : Orange, roundSprite, true);
                img.raycastTarget = false;
                ray.localRotation = Quaternion.Euler(0, 0, i * 30f);
            }
            stunMark = Symbol("....y....","...yyy...","...yyy...","yyyyyyyyy",".yyyyyyy.","..yyyyy..","..yyyyy..",".yyy.yyy.",".y.....y.");
            cornMark = Symbol(".rrr.rrr.","rrrrrrrrr","rrrrrrrrr","rrrrrrrrr",".rrrrrrr.","..rrrrr..","...rrr...","....r....",".........");
            slowMark = Symbol("##.....##","###...###",".###.###.","..#####..","...###...","##..#..##",".##...##.","..##.##..","...###...");
            arrows = Icon(impact, slowMark, 0.5f, 80f).rectTransform;
            var outline = arrows.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(25, 42, 72, 255);
            outline.effectDistance = new Vector2(4, -4);
            impact.gameObject.SetActive(false);
        }

        void StartShout()
        {
            shoutStart = Time.time;
            shout.gameObject.SetActive(true);
            mishap.gameObject.SetActive(false);
            ShowGoose(goosePanic);
        }

        void ShowGoose(Sprite face)
        {
            surpriseStart = Time.time;
            surpriseImage.sprite = face;
            surprise.gameObject.SetActive(true);
            taunt.gameObject.SetActive(false);
        }

        void StartMishap(Obstacle obstacle)
        {
            mishapImage.sprite = obstacle.kind == ObstacleKind.Slow ? farmerMuddy : farmerDizzy;
            mishapStart = Time.time;
            mishap.gameObject.SetActive(true);
            shout.gameObject.SetActive(false);
        }

        void UpdateMishap()
        {
            if (!mishap.gameObject.activeSelf) return;
            float t = Time.time - mishapStart;
            float enter = Mathf.Clamp01(t / 0.15f);
            float shake = Mathf.Sin(t * 40f) * (1f - Mathf.Clamp01(t * 1.6f));
            mishap.anchoredPosition = new Vector2(-400f * (1f - enter) * (1f - enter), 18f * shake);
            mishap.localRotation = Quaternion.Euler(0, 0, 10f * shake);
            mishap.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(enter * Mathf.PI));
            mishapFade.alpha = Mathf.Clamp01((1.1f - t) / 0.25f);
            if (t >= 1.1f) mishap.gameObject.SetActive(false);
        }

        void UpdateGooseReaction()
        {
            if (!surprise.gameObject.activeSelf) return;
            float t = Time.time - surpriseStart;
            float recoil = Mathf.Clamp01((t - 0.09f) / 0.18f);
            float shake = Mathf.Sin(62f * t) * (1f - Mathf.Clamp01(t));
            surprise.anchoredPosition = new Vector2(390f * (1f - recoil) * (1f - recoil), 14f * shake);
            surprise.localRotation = Quaternion.Euler(0, 0, -8f + shake * 13f);
            surprise.localScale = Vector3.one * (1f + 0.21f * Mathf.Sin(recoil * Mathf.PI) + 0.05f * shake);
            surpriseFade.alpha = Mathf.Clamp01((1.15f - t) / 0.22f);
            if (t >= 1.15f) surprise.gameObject.SetActive(false);
        }

        void StartTaunt()
        {
            tauntStart = Time.time;
            taunt.gameObject.SetActive(true);
            surprise.gameObject.SetActive(false);
        }

        void BuildTaunt()
        {
            taunt = NewRect("TauntingGoose", safeArea);
            Place(taunt, new Vector2(1f, 0.69f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(480f, 480f));
            tauntFade = taunt.gameObject.AddComponent<CanvasGroup>();
            tauntFade.blocksRaycasts = false;
            teasing = Sticker("goose_teasing");
            laughing = Sticker("goose_laughing");
            tauntImage = Icon(taunt, teasing, 0.5f, 480f);
            taunt.gameObject.SetActive(false);
        }

        // Pops well into the screen and sways, switching between sticking out its tongue and pointing.
        void UpdateTaunt()
        {
            if (!taunt.gameObject.activeSelf) return;
            float t = Time.time - tauntStart;
            float enter = Mathf.Clamp01(t / 0.16f);
            float sway = Mathf.Sin(t * 13f);
            tauntImage.sprite = Mathf.Repeat(t, 0.7f) < 0.35f ? teasing : laughing;
            taunt.anchoredPosition = new Vector2(540f * (1f - enter) * (1f - enter) + 45f * sway,
                34f * Mathf.Abs(sway));
            taunt.localRotation = Quaternion.Euler(0, 0, -15f * sway);
            taunt.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(enter * Mathf.PI));
            tauntFade.alpha = Mathf.Clamp01((TauntTime - t) / 0.25f);
            if (t >= TauntTime) taunt.gameObject.SetActive(false);
        }

        // Both runners surge and drop back around the real gap, like rubber banding in a racing game.
        void UpdateChase()
        {
            float target = Mathf.Lerp(90f, 560f, Mathf.Clamp01(game.Distance / config.escapeDistance));
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (game.State == GameState.Ready || game.State == GameState.Intro || game.Escaping)
            {
                // 시작 연출 동안에는 게이지도 거위를 그대로 따라 벌어진다.
                shownGap = target;
                gapSpeed = 0f;
            }
            else
            {
                // A loose spring overshoots, so a sudden change reads as a burst of speed.
                gapSpeed = (gapSpeed + (target - shownGap) * 70f * dt) * Mathf.Exp(-5f * dt);
                shownGap = Mathf.Clamp(shownGap + gapSpeed * dt, 70f, 590f);
            }

            float time = Time.time;
            bool running = game.State == GameState.Playing;
            float sway = running ? 1f : 0f;
            float middle = distanceBar.rect.width * 0.5f + sway * 30f * Mathf.Sin(time * 1.3f);
            float farmerSurge = sway * (16f * Mathf.Sin(time * 3.1f) + 8f * Mathf.Sin(time * 5.3f));
            float gooseSurge = sway * (14f * Mathf.Sin(time * 2.4f + 2f) + 6f * Mathf.Sin(time * 6.1f));
            float farmerX = middle - shownGap * 0.5f + farmerSurge;
            float gooseX = middle + shownGap * 0.5f + gooseSurge;
            float farmerHop = sway * Mathf.Abs(Mathf.Sin(time * 11f));
            float gooseHop = sway * Mathf.Abs(Mathf.Sin(time * 14f));

            farmerBadge.anchoredPosition = new Vector2(farmerX, 14f * farmerHop);
            farmerBadge.localRotation = Quaternion.Euler(0, 0, -sway * (8f + 5f * Mathf.Sin(time * 11f)));
            // UpdateRunFeedback already set the breakaway bob on the goose.
            gooseBadge.anchoredPosition = new Vector2(gooseX, gooseBadge.anchoredPosition.y + 11f * gooseHop);
            gooseBadge.localRotation = Quaternion.Euler(0, 0, sway * 6f * Mathf.Sin(time * 14f));

            // Wind streams behind whoever is gaining: the farmer closing in, or the goose pulling away.
            SetWind(farmerWind, farmerX - 86f, running ? Mathf.Clamp01(-gapSpeed / 90f) : 0f, -1f);
            SetWind(gooseWind, gooseX - 90f, running ? Mathf.Clamp01(gapSpeed / 90f) : 0f, -1f);
        }

        // side -1 trails to the left, behind a runner heading right.
        void SetWind(RectTransform[] lines, float x, float strength, float side)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].gameObject.SetActive(strength > 0.08f);
                float flicker = Mathf.Repeat(Time.time * 4f + i * 0.33f, 1f);
                Place(lines[i], new Vector2(0f, 0.5f), new Vector2(side < 0 ? 1f : 0f, 0.5f),
                    new Vector2(x + side * 26f * flicker, (i - 1) * 30f), new Vector2((35f + 45f * strength) * (1f - 0.5f * flicker), 9f));
                lines[i].GetComponent<Image>().color = gaugeColor == Orange ? Cream : gaugeColor;
            }
        }

        void StartImpact(ItemType type)
        {
            hitStart = Time.time;
            lastHit = type;
            var marker = arrows.GetComponent<Image>();
            marker.sprite = type == ItemType.Net ? slowMark : type == ItemType.Corn ? cornMark : stunMark;
            marker.color = type == ItemType.Net ? new Color32(99, 230, 255, 255) : Color.white;
            Color accent = type == ItemType.Net ? marker.color :
                type == ItemType.Corn ? new Color32(255, 211, 55, 255) : Orange;
            for (int i = 0; i < sparks.Length; i++)
                sparks[i].color = i % 2 == 0 ? Cream : accent;
            impact.gameObject.SetActive(true);
            if (type == ItemType.Net) ShowGoose(gooseNetted);
            else if (type == ItemType.Corn) ShowGoose(gooseFed);
        }

        // Coordinates are fractions of the artwork, measured from its top left.
        static void Region(RectTransform rect, float x, float y, float width, float height)
        {
            SetAnchors(rect, new Vector2(x, 1f - y - height), new Vector2(x + width, 1f - y));
        }

        static RawImage Picture(string name, RectTransform parent, string asset, float aspect, float scale)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Title/" + asset);
            image.raycastTarget = false;
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = aspect;
            rect.localScale = Vector3.one * scale;
            return image;
        }

        static Button HitArea(RectTransform parent, string name, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction click)
        {
            var rect = NewRect(name, parent);
            Region(rect, x, y, w, h);
            var target = rect.gameObject.AddComponent<Image>();
            target.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = colors.highlightedColor = Color.clear;
            colors.pressedColor = new Color(0.23f, 0.07f, 0.01f, 0.24f);
            colors.fadeDuration = 0.055f;
            button.colors = colors;
            target.canvasRenderer.SetColor(Color.clear);
            button.onClick.AddListener(click);
            return button;
        }

        void BuildTitle(RectTransform root)
        {
            var start = NewRect("StartPanel", root);
            Stretch(start);
            startPanel = start.gameObject;
            titleFade = startPanel.AddComponent<CanvasGroup>();
            AddImage(start, new Color32(30, 49, 63, 255), null, false);
            titleArt = Picture("MainArt", start, "TitleBackgroundClean", 9f / 16f, BleedScale);
            var art = titleArt.rectTransform;
            // 배경에서 떼어 낸 농부·거위·먼지를 원래 자리에 얹는다. 좌표는 1080x1920 원본의 왼쪽 위 기준.
            menuDust[0] = Runner(art, "MenuDustFarmer", 18, 1210, 232, 103, new Vector2(1f, 0f));
            menuDust[1] = Runner(art, "MenuDustGoose", 511, 1197, 137, 121, new Vector2(1f, 0f));
            menuFarmer = Runner(art, "MenuFarmer", 71, 775, 432, 559, new Vector2(0.5f, 0f)).rectTransform;
            menuGoose = Runner(art, "MenuGoose", 614, 905, 338, 406, new Vector2(0.5f, 0f)).rectTransform;
            // The logo waits without the goose; it pops up behind the sign on the honk.
            var logo = Layer("Logo", art, "TitleLogo");
            Region(logo.rectTransform, 28f / 941f, 80f / 1670f, 883f / 941f, 589f / 1670f);
            titleGoose = Layer("TitleGoose", logo.rectTransform, "TitleGoose");
            Region(titleGoose.rectTransform, 294f / 1536f, -18f / 1024f, 363f / 1536f, 377f / 1024f);
            titleGoose.rectTransform.pivot = new Vector2(0.4f, 0.1f);
            for (int i = 0; i < echoes.Length; i++)
            {
                var line = echoes[i] = NewRect("HonkRay", art);
                line.anchorMin = line.anchorMax = new Vector2(0.375f, 0.9f);
                AddImage(line, new Color32(255, 198, 20, 255), roundSprite, true).raycastTarget = false;
            }
            // 시작 버튼의 좌우 끝은 아래 설정 버튼 왼쪽, 나가기 버튼 오른쪽과 같다.
            TitleButton(art, "Play", "Start", "StartIcon", 0.293f, 0.747f, 0.414f, 0.1014f, 0.56f, OnPlayPressed);
            // 옷장: 시작 버튼 오른쪽
            var closet = ArtButton("WardrobeOpen", art, "Wardrobe/wardrobeButton", OpenWardrobe);
            Region((RectTransform)closet.transform, 0.775f, 0.757f, 0.15f, 0.0815f);
            TitleButton(art, "Settings", "Settings", "SettingsIcon", 0.293f, 0.866f, 0.19f, 0.096f, 0.54f, game.ToggleTitleSettings);
            TitleButton(art, "ExitGame", "Exit", "ExitIcon", 0.517f, 0.866f, 0.19f, 0.096f, 0.54f, Quit);
            BuildLoading(start);
            BuildComic(start);
            BuildWardrobe(start);
        }

        // 버튼 판(asset + "Base") 위에 아이콘을 얹는다. iconHeight는 버튼 높이에 대한 비율.
        static void TitleButton(RectTransform parent, string name, string asset, string icon, float x, float y, float w, float h,
            float iconHeight, UnityEngine.Events.UnityAction click)
        {
            var plate = Layer(name, parent, asset + "Base");
            Region(plate.rectTransform, x, y, w, h);
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.7f, 0.65f, 1f);
            button.colors = colors;
            button.onClick.AddListener(click);
            FitIcon(plate.rectTransform, icon, iconHeight);
        }

        static void FitIcon(RectTransform parent, string asset, float height)
        {
            var icon = Layer("Icon", parent, asset);
            var rect = icon.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f - height * 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f + height * 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = (float)icon.texture.width / icon.texture.height;
        }

        // 1080x1920 그림 위에서 왼쪽 아래 기준 위치에 놓는다.
        static RectTransform LoadingLayer(RectTransform parent, string name, string asset, Vector2 position, Vector2 size)
        {
            var rect = Layer(name, parent, asset).rectTransform;
            Place(rect, Vector2.zero, Vector2.one * 0.5f, position, size);
            return rect;
        }

        void BuildLoading(RectTransform start)
        {
            var panel = NewRect("Loading", start);
            Stretch(panel);
            loadingFade = panel.gameObject.AddComponent<CanvasGroup>();
            AddImage(panel, new Color32(30, 49, 63, 255), null, false);
            var art = Picture("LoadingArt", panel, "LoadingBackground", 9f / 16f, BleedScale).rectTransform;
            // 9:16 그림 크기가 달라져도 1080x1920 좌표를 그대로 쓰도록 무대를 그림에 맞춰 키운다.
            loadingStage = NewRect("Stage", art);
            Place(loadingStage, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1080f, 1920f));
            LoadingLayer(loadingStage, "Track", "LoadingTrack", new Vector2(540f, 500f), new Vector2(850f, 145f));
            var fill = NewRect("Fill", loadingStage);
            var texture = Resources.Load<Texture2D>("Title/LoadingFill");
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, new Vector4(33f, 0f, 33f, 0f));
            AddImage(fill, Color.white, sprite, true).raycastTarget = false;
            Place(fill, Vector2.zero, new Vector2(0f, 0.5f), new Vector2(163f, 500f), new Vector2(68f, 69f));
            loadingFill = fill;
            loadingGoose = LoadingLayer(loadingStage, "Goose", "LoadingGoose", Vector2.zero, new Vector2(209f, 150f));
            loadingFarmer = LoadingLayer(loadingStage, "Farmer", "LoadingFarmer", Vector2.zero, new Vector2(267f, 190f));
        }

        // 막대가 차는 만큼 농부와 거위가 그 위를 달린다.
        void UpdateLoading(float t)
        {
            float alpha = Mathf.SmoothStep(0, 1, (t - (GameManager.LoadingStart - 0.25f)) / 0.25f);
            loadingFade.alpha = alpha;
            loadingFade.gameObject.SetActive(alpha > 0f);
            if (alpha <= 0f) return;
            loadingStage.localScale = Vector3.one * (((RectTransform)loadingStage.parent).rect.width / 1080f);
            // 끝의 0.3초는 다 찬 모습을 보여 주며 게임 화면으로 넘어간다.
            float p = Mathf.Clamp01((t - GameManager.LoadingStart) / (GameManager.LoadingDuration - 0.3f));
            loadingFill.sizeDelta = new Vector2(Mathf.Lerp(68f, 754f, p), 69f);
            float x = Mathf.Lerp(250f, 700f, p);
            loadingFarmer.anchoredPosition = new Vector2(x, 660f + 20f * Mathf.Abs(Mathf.Sin(t * 11f)));
            loadingGoose.anchoredPosition = new Vector2(x + Mathf.Lerp(250f, 210f, p),
                640f + 18f * Mathf.Abs(Mathf.Sin(t * 14f)));
        }

        RectTransform menuFarmer, menuGoose;
        readonly RawImage[] menuDust = new RawImage[2];

        static RawImage Runner(RectTransform art, string asset, float x, float y, float width, float height, Vector2 pivot)
        {
            var image = Layer(asset, art, asset);
            Region(image.rectTransform, x / 1080f, y / 1920f, width / 1080f, height / 1920f);
            image.rectTransform.pivot = pivot;
            return image;
        }

        // 제자리에서 살짝 왔다 갔다 하며 통통 뛴다. 거위는 반 박자 늦게 움직여 쫓기는 느낌을 준다.
        void AnimateRunners()
        {
            float now = Time.unscaledTime;
            float unit = titleArt.rectTransform.rect.width / 1080f;
            float farmerX = Mathf.Sin(now * 1.7f) * 10f, gooseX = Mathf.Sin(now * 1.7f - 0.9f) * 12f;
            menuFarmer.anchoredPosition = new Vector2(farmerX, Mathf.Abs(Mathf.Sin(now * 8f)) * 4f) * unit;
            menuFarmer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.7f) * -1.2f);
            menuGoose.anchoredPosition = new Vector2(gooseX, Mathf.Abs(Mathf.Sin(now * 10f)) * 5f) * unit;
            menuGoose.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.7f - 0.9f) * -1.5f);
            for (int i = 0; i < menuDust.Length; i++)
            {
                // 먼지는 뒤로 밀려나며 커지다가 사라지기를 반복한다.
                float p = Mathf.Repeat(now * 1.15f + i * 0.45f, 1f);
                var dust = menuDust[i].rectTransform;
                dust.anchoredPosition = new Vector2((i == 0 ? farmerX : gooseX) - p * 26f, p * 6f) * unit;
                dust.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.2f, p);
                menuDust[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(p * 6f, (1f - p) * 2.2f)));
            }
        }

        static RawImage Layer(string name, RectTransform parent, string asset)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Title/" + asset);
            image.raycastTarget = false;
            return image;
        }

        void CloseSettings()
        {
            if (game.MenuOpen) game.ToggleMenu();
            else if (game.TitleSettingsOpen) game.ToggleTitleSettings();
        }

        void BuildSettings(RectTransform panel)
        {
            settingsArt = Picture("TitleSettings", panel, "Settings", 9f / 16f, 1f).rectTransform;
            // 배경 그림은 쓰지 않는다. 뒤의 실제 화면(메인은 흐리게, 인게임은 어둡게)이 비쳐 보인다.
            settingsArt.GetComponent<RawImage>().enabled = false;
            var frame = NewRect("SettingsFrame", settingsArt);
            Region(frame, 0.15f, 0.35f, 0.70f, 0.42f);
            AddImage(frame, Color.clear, null, false);
            HitArea(settingsArt, "CloseSettings", 0.71f, 0.33f, 0.13f, 0.074f, CloseSettings);
            BuildSettingsPanel();
            // 일시정지에서만 보이는 홈·계속하기·나가기. 메인 화면의 나무 버튼 판과 아이콘을 쓴다.
            var row = NewRect("PauseActions", settingsArt);
            Stretch(row);
            pauseActions = row.gameObject;
            TitleButton(row, "Home", "Settings", "HomeIcon", 128f / 720f, 982f / 1280f, 136f / 720f, 120f / 1280f, 0.54f, game.ResetRun);
            TitleButton(row, "Resume", "Settings", "StartIcon", 292f / 720f, 982f / 1280f, 136f / 720f, 120f / 1280f, 0.52f, game.ToggleMenu);
            TitleButton(row, "Quit", "Exit", "ExitIcon", 456f / 720f, 982f / 1280f, 136f / 720f, 120f / 1280f, 0.54f, Quit);
            pauseActions.SetActive(false);
            // 배경은 두고 창과 버튼만 옮길 수 있게 한데 묶는다.
            settingsContent = NewRect("SettingsContent", settingsArt);
            Stretch(settingsContent);
            for (int i = settingsArt.childCount - 2; i >= 0; i--)
            {
                var child = settingsArt.GetChild(i);
                child.SetParent(settingsContent, false);
                child.SetAsFirstSibling();
            }
        }

        // 설정창 부품(Resources/Title/Set). 좌표는 720x1280 화면의 왼쪽 위 기준이다.
        static RawImage Piece(RectTransform parent, string name, string asset, float x, float y, float width, float height)
        {
            var image = Layer(name, parent, "Set/" + asset);
            Region(image.rectTransform, x / 720f, y / 1280f, width / 720f, height / 1280f);
            return image;
        }

        void BuildSettingsPanel()
        {
            Piece(settingsArt, "PanelInner", "PanelInner", 134, 472, 450, 480);
            Piece(settingsArt, "PanelRim", "PanelRim", 111, 450, 496, 525);
            Piece(settingsArt, "Header", "Header", 241, 424, 234, 101);
            Piece(settingsArt, "Gear", "Gear", 319, 436, 78, 78);
            Piece(settingsArt, "CloseInner", "CloseInner", 522, 436, 68, 68);
            Piece(settingsArt, "CloseRim", "CloseRim", 514, 428, 84, 84);
            Piece(settingsArt, "CloseX", "CloseX", 536, 450, 40, 40);
            // Values are local to the menu. Audio and device vibration are intentionally unchanged.
            BuildToggle("Sound", 599f);
            BuildToggle("Music", 724f);
            BuildToggle("Vibration", 849f);
        }

        void BuildToggle(string name, float centerY)
        {
            Piece(settingsArt, name + "Row", "Row", 160, centerY - 58f, 398, 116);
            var icon = Piece(settingsArt, name + "Icon", name, 200, centerY - 40f, 112, 80);
            // 그림마다 가로세로 비율이 달라 자리 안에서 비율을 지킨다.
            var fit = icon.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = (float)icon.texture.width / icon.texture.height;

            // 켜짐 그림 위에 꺼짐 그림을 덮는다.
            Piece(settingsArt, name + "On", "ToggleOn", 387, centerY - 29f, 130, 58);
            Piece(settingsArt, name + "Rim", "ToggleRim", 379, centerY - 37f, 146, 74);
            Piece(settingsArt, name + "Knob", "Knob", 457, centerY - 29f, 60, 60);
            var off = NewRect(name + "Off", settingsArt);
            Stretch(off);
            Piece(off, "Track", "ToggleOff", 387, centerY - 29f, 130, 58);
            Piece(off, "Rim", "ToggleRim", 379, centerY - 37f, 146, 74);
            Piece(off, "Knob", "Knob", 387, centerY - 29f, 60, 60);
            off.gameObject.SetActive(false);
            HitArea(settingsArt, name, 0.217f, (centerY - 58f) / 1280f, 0.565f, 0.091f,
                () => off.gameObject.SetActive(!off.gameObject.activeSelf));
        }
        Material titleBlur;
        bool titleBlurred;

        // 설정창이 열리면 메인 화면의 그림들을 그대로 흐리게 그린다.
        void BlurTitle(bool blur)
        {
            if (blur == titleBlurred) return;
            titleBlurred = blur;
            if (!titleBlur) titleBlur = new Material(Resources.Load<Shader>("Shaders/HonkUIBlur"));
            titleBlur.SetFloat("_Radius", Screen.height / 1920f * 14f);
            foreach (var graphic in titleArt.GetComponentsInChildren<Graphic>(true)) graphic.material = blur ? titleBlur : null;
        }

        void UpdateTitle()
        {
            BlurTitle(game.TitleSettingsOpen);
            AnimateRunners();
            float t = game.IntroTime;
            titleFade.blocksRaycasts = game.State == GameState.Ready || comic.activeSelf;
            titleFade.alpha = 1f - Mathf.SmoothStep(0, 1, (t - (GameManager.IntroDuration - 0.25f)) / 0.25f);
            UpdateLoading(t);
            float voice = t - GameManager.HonkAt;
            titleGoose.enabled = voice >= 0;
            // Ease out with a small overshoot.
            float rise = Mathf.Clamp01(voice / 0.18f) - 1f;
            titleGoose.rectTransform.localScale = Vector3.one * (1f + 2.7f * rise * rise * rise + 1.7f * rise * rise);
            float height = titleArt.rectTransform.rect.height;
            for (int i = 0; i < echoes.Length; i++)
            {
                float phase = Mathf.Clamp01((voice - i * 0.035f) / 0.4f);
                var line = echoes[i];
                line.gameObject.SetActive(phase > 0 && phase < 1);
                if (!line.gameObject.activeSelf) continue;
                line.localRotation = Quaternion.Euler(0, 0, -22f + i * 39f);
                Vector2 direction = line.localRotation * Vector3.right;
                line.anchoredPosition = direction * (height * (0.04f + phase * 0.054f));
                line.sizeDelta = new Vector2(0.035f, 0.007f) * (height * Mathf.Sin(phase * Mathf.PI));
            }
        }

        void LateUpdate()
        {
            if (startPanel.activeSelf) UpdateTitle();
            UpdateRunFeedback();
            if (!impact.gameObject.activeSelf) gooseBadge.localScale = Vector3.one;
            UpdateSprint();
            UpdateChase();
            UpdateTaunt();
            UpdateMishap();
            UpdateGooseReaction();
            UpdateSprintBar();
            UpdateItemPopup();
            UpdateComic();
            UpdateWardrobe();
            UpdateResult();
            UpdateBackdrop();
            // 끝 연출 중에는 게이지와 아이템 버튼을 치운다.
            bool cinema = game.SceneRunning;
            distanceBar.gameObject.SetActive(!cinema);
            foreach (var slot in slotImages) slot.gameObject.SetActive(!cinema);
            UpdateCatchArrow();
            if (shout.gameObject.activeSelf)
            {
                float t = Time.time - shoutStart;
                float enter = Mathf.Clamp01(t / 0.13f);
                shout.anchoredPosition = Vector2.left * (510f * (1f - enter) * (1f - enter));
                shout.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(45f * t) * 3f);
                shout.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(t * 32f));
                shoutFade.alpha = Mathf.Clamp01((1.05f - t) / 0.22f);
                if (t >= 1.05f)
                {
                    shout.gameObject.SetActive(false);
                }
            }
            if (!impact.gameObject.activeSelf) return;
            var bird = game.goose;
            float age = Time.time - hitStart;
            bool affected = lastHit == ItemType.Net ? bird.IsSlowed :
                lastHit == ItemType.Megaphone ? bird.IsStunned : bird.IsEating;
            if (!affected && age >= 0.36f)
            {
                impact.gameObject.SetActive(false);
                gooseBadge.localScale = Vector3.one;
                return;
            }
            impact.anchoredPosition = BirdPosition(bird);
            float progress = Mathf.Clamp01(age / 0.36f);
            float burst = 1f - (1f - progress) * (1f - progress);
            for (int i = 0; i < rays.Length; i++)
            {
                var ray = rays[i];
                ray.anchoredPosition = ray.localRotation * Vector3.up * (34f + burst * (i % 2 == 0 ? 116f : 84f));
                ray.sizeDelta = (lastHit == ItemType.Corn ? new Vector2(18f, 26f) : new Vector2(11f, 72f)) * (1f - progress);
            }
            gooseBadge.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(progress * Mathf.PI));
            float beat = Mathf.Repeat(age * 2.8f, 1f);
            bool corn = lastHit == ItemType.Corn;
            float tilt = lastHit == ItemType.Megaphone ? 24f * Mathf.Sin(age * 16f) : 0f;
            arrows.localRotation = Quaternion.Euler(0, 0, tilt);
            arrows.anchoredPosition = Vector2.up * (corn ? 100f + 45f * beat : 130f - 30f * beat);
            arrows.localScale = Vector3.one * (1f + (1f - burst) * 0.7f + 0.12f * Mathf.Sin(beat * Mathf.PI * 2f));
        }

        // The title art is 9:16, so the chase camera and HUD use the same centred frame.
        Color sky;
        bool skyKnown;

        // UI가 맨 윗줄 1px을 덮지 못하면 카메라 배경색이 비친다(에디터 게임 뷰).
        // 그림이 화면을 덮는 동안에는 배경색을 테두리 색으로 바꿔 선이 보이지 않게 한다.
        void UpdateBackdrop()
        {
            if (!chaseCamera) return;
            if (!skyKnown)
            {
                sky = chaseCamera.backgroundColor;
                skyKnown = true;
            }
            bool covered = startPanel.activeSelf || resultPanel.activeSelf;
            chaseCamera.backgroundColor = covered ? (Color)new Color32(30, 49, 63, 255) : sky;
            HonkWeather.Cover(covered || game.MenuOpen);
        }

        void ApplyLayout()
        {
            appliedSafeArea = Screen.safeArea;
            appliedScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var screen = new Vector2(Screen.width, Screen.height);
            float aspect = screen.x / screen.y;
            var size = aspect > FrameAspect ? new Vector2(FrameAspect / aspect, 1f) : new Vector2(1f, aspect / FrameAspect);
            // 창이 9:16에서 몇 픽셀만 어긋나면 꽉 채우고, 아니면 경계를 정수 픽셀에 맞춘다.
            // 소수점 틈이 남으면 화면 맨 위에 가는 선이 보인다.
            var gap = Vector2.Scale(Vector2.one - size, screen);
            if (gap.x < 8f && gap.y < 8f) gap = Vector2.zero;
            var corner = new Vector2(Mathf.Round(gap.x * 0.5f) / screen.x, Mathf.Round(gap.y * 0.5f) / screen.y);
            var frame = new Rect(corner, Vector2.one - corner * 2f);
            if (!chaseCamera) chaseCamera = Camera.main;
            if (chaseCamera) chaseCamera.rect = frame;
            SetAnchors(damageEdge.rectTransform, frame.min, frame.max);
            SetAnchors(bars[0], Vector2.zero, new Vector2(frame.xMin, 1f));
            SetAnchors(bars[1], new Vector2(frame.xMax, 0f), Vector2.one);
            SetAnchors(bars[2], Vector2.zero, new Vector2(1f, frame.yMin));
            SetAnchors(bars[3], new Vector2(0f, frame.yMax), Vector2.one);
            SetAnchors(safeArea, Vector2.Max(appliedSafeArea.min / screen, frame.min),
                Vector2.Min(appliedSafeArea.max / screen, frame.max));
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
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
