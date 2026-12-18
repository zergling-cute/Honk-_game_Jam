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
        Sprite circleSprite, levelSprite;

        RectTransform safeArea;
        Rect appliedSafeArea;

        RectTransform distanceFill;
        Image distanceFillImage;
        readonly Image[] slotImages = new Image[3];
        readonly Image[] masks = new Image[3];
        readonly Sprite[] icons = new Sprite[3];
        Image[,] pips;
        GameObject startPanel;
        CanvasGroup titleFade;
        RawImage titleArt, restingFace;
        RectTransform settingsArt;
        readonly RectTransform[] echoes = new RectTransform[3];
        GameObject resultPanel;
        Image outcome;
        Sprite success, failure;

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
            }
            if (items)
            {
                items.OnChanged += RefreshItems;
                items.OnShout += StartShout;
                items.OnHit += StartImpact;
            }
        }

        void OnDisable()
        {
            if (game)
            {
                game.OnStateChanged -= HandleState;
                if (game.farmer) game.farmer.OnDamage -= FlashDamage;
            }
            if (items)
            {
                items.OnChanged -= RefreshItems;
                items.OnShout -= StartShout;
                items.OnHit -= StartImpact;
            }
        }

        void Update()
        {
            if (safeArea && Screen.safeArea != appliedSafeArea) ApplySafeArea();
            if (!game || !config) return;

            float d = game.Distance;
            float closeness = 1f - Mathf.Clamp01(d / config.escapeDistance);
            distanceFill.anchorMax = new Vector2(closeness, 1f);

            bool danger = game.IsPlaying && d <= config.dangerDistance;
            Color barColor = danger ? Color.Lerp(Orange, Red, Mathf.PingPong(Time.time * 4f, 1f)) : Orange;
            distanceFillImage.color = barColor;
            if (!items) return;
            float shared = items.Lock01;
            for (int i = 0; i < masks.Length; i++)
            {
                masks[i].fillAmount = Mathf.Max(shared, items.Cooldown01((ItemType)i));
                slotImages[i].color = items.GetCharges((ItemType)i) == 0 ? Disabled : Dark;
            }
        }

        void HandleState(GameState state)
        {
            damageAt = -10f;
            shout.gameObject.SetActive(false);
            surprise.gameObject.SetActive(false);
            impact.gameObject.SetActive(false);
            gooseBadge.localScale = Vector3.one;
            startPanel.SetActive(state == GameState.Ready || state == GameState.Intro);
            if (startPanel.activeSelf) UpdateTitle();
            bool caught = state == GameState.Caught;
            resultPanel.SetActive(caught || state == GameState.Escaped);
            outcome.sprite = caught ? success : failure;
            outcome.color = caught ? Green : Red;
            RefreshItems();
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

        static Image Icon(RectTransform parent, Sprite sprite, float y, float size)
        {
            var rt = NewRect("Icon", parent);
            Place(rt, new Vector2(0.5f, y), Vector2.one * 0.5f, Vector2.zero, Vector2.one * size);
            var img = AddImage(rt, Color.white, sprite, false);
            img.raycastTarget = false;
            return img;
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGO.transform;

            damageEdge = MakeEdge(root);
            safeArea = NewRect("SafeArea", root);
            Stretch(safeArea);
            ApplySafeArea();

            icons[0] = Symbol(".....yy....","....yyyy...","...y#..#y..","..y..##..y.",".y.##..##.y",".y#..##..#y","y..##..##.y","y.#..##..#y","yyyyyyyyyyy","o..o...o..o","...........");
            icons[1] = Symbol("......#..","....###.#","...####..","#######.#","#######..","...####.#",".##..##..",".##...#..","..##.....");
            icons[2] = Symbol("...yyy...","..yyyyy..","..yy#yy..","..yyyyy..","g.yy#yy.g","ggyyyyygg",".ggyyygg.","..ggggg..","...ggg...");
            success = Symbol(".........",".......##","......###",".....###.","##..###..","######...",".####....","..##.....",".........");
            failure = Symbol(".........",".##...##.",".###.###.","..#####..","...###...","..#####..",".###.###.",".##...##.",".........");
            pips = new Image[3, config.maxCharges];

            // 거리 게이지: 오른쪽으로 찰수록 거위에 가까움
            var bar = NewRect("DistanceBar", safeArea);
            bar.anchorMin = new Vector2(0.1f, 1f);
            bar.anchorMax = new Vector2(0.9f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(62f, -100f);
            bar.sizeDelta = new Vector2(-212f, 46f);
            AddImage(bar, new Color(0f, 0f, 0f, 0.35f), roundSprite, true);

            distanceFill = NewRect("Fill", bar);
            distanceFill.anchorMin = Vector2.zero;
            distanceFill.anchorMax = new Vector2(0.5f, 1f);
            distanceFill.offsetMin = Vector2.zero;
            distanceFill.offsetMax = Vector2.zero;
            distanceFillImage = AddImage(distanceFill, Orange, roundSprite, true);

            // Anchor the two portraits on opposite sides of the gap so both stay visible at capture.
            var farmerFace = Symbol(
                ".....kkkkkk.....",
                "....kyyyyyyk....",
                "...kyyyyyyyyk...",
                "...kyyhhhhyyk...",
                "...krrrrrrrrk...",
                ".kkkyyyyyyyykkk.",
                "kyyyyyyyyyyyyyyk",
                ".kkbbbbbbbbbbkk.",
                "..kbbssskksbbk..",
                "..kbskssskssbk..",
                "..kskkssskkssk..",
                "..ksssssoosssk..",
                "...ksbbbbbbsk...",
                "...kbbkwwkbbk...",
                "....kkbbbbkk....",
                "......kkkk......");
            var gooseFace = Symbol(
                ".......kkkkkk...",
                "......kwwwwwwk..",
                ".....kwwwwwwwwk.",
                "....kwwwwwwwwwk.",
                "....kwwkkwwwwwk.",
                "...kkwwkkwwwwwk.",
                "..koookwwwwwwwk.",
                ".koooookwwwwwk..",
                "koooooookwwwk...",
                ".kkkkkkkwwwwk...",
                ".......kwwwwk...",
                ".......kwwwwk...",
                ".......kwwwwk...",
                "......kwwwwwwk..",
                ".....kwwwwwwwwk.",
                ".....kkkkkkkkkk.");
            var farmer = Icon(distanceFill, farmerFace, 0.5f, 112f).rectTransform;
            var goose = Icon(bar, gooseFace, 0.5f, 112f).rectTransform;
            farmer.name = "FarmerFace";
            goose.name = "GooseFace";
            gooseBadge = goose;
            BuildSprint();
            BuildFeedback();
            farmer.anchorMin = farmer.anchorMax = goose.anchorMin = goose.anchorMax = new Vector2(1f, 0.5f);
            farmer.pivot = new Vector2(1f, 0.5f);
            goose.pivot = new Vector2(0f, 0.5f);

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
                Icon(slot, icons[i], 0.53f, 94f);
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
            }

            // 시작 화면 (아무 곳이나 탭하면 시작)
            BuildTitle(root);

            var result = NewRect("ResultPanel", root);
            Stretch(result);
            AddImage(result, new Color(0f, 0f, 0f, 0.65f), null, false);
            outcome = Icon(result, success, 0.59f, 200f);
            BuildResultButtons(result);
            resultPanel = result.gameObject;
            resultPanel.SetActive(false);
            BuildPause(root);
            foreach (var buttonControl in root.GetComponentsInChildren<Button>(true))
                buttonControl.navigation = new Navigation { mode = Navigation.Mode.None };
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

        Button MenuButton(string label, RectTransform parent, Vector2 anchor, Color tint, Sprite symbol)
        {
            var rect = NewRect(label, parent);
            Place(rect, anchor, Vector2.one * 0.5f, Vector2.zero, new Vector2(200, 180));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = AddImage(rect, tint, roundSprite, true);
            Icon(rect, symbol, 0.5f, 94f);
            return button;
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

            var pause = MenuButton("Pause", safeArea, Vector2.up, Dark,
                Symbol(".........",".##...##.",".##...##.",".##...##.",".##...##.",".##...##.",".##...##.",".##...##.","........."));
            pauseButton = pause.gameObject;
            var pauseRect = (RectTransform)pause.transform;
            pauseRect.anchoredPosition = new Vector2(82f, -123f);
            pauseRect.sizeDelta = Vector2.one * 116f;
            pause.onClick.AddListener(game.ToggleMenu);

            var panel = NewRect("PauseMenu", root);
            Stretch(panel);
            menu = panel.gameObject;
            var backdrop = NewRect("Backdrop", panel);
            Stretch(backdrop);
            var shade = AddImage(backdrop, new Color(0.05f, 0.07f, 0.12f, 0.78f), null, false);
            var dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = shade;
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(CloseSettings);
            // Both entry points use the same controls, so the slider and toggle values stay in sync.
            BuildSettings(panel);
            menu.SetActive(false);
            countdown = NewText(root, "Countdown", "", 220, Cream, TextAnchor.MiddleCenter);
            countdown.enabled = false;
        }

        void BuildResultButtons(RectTransform parent)
        {
            var anchor = new Vector2(0.5f, 0.39f);
            var home = MenuButton("Home", parent, anchor, new Color32(43, 132, 188, 255),
                Symbol("....#....","...###...","..#####..",".#######.","#########",".#######.",".##...##.",".##...##.",".##...##."));
            ((RectTransform)home.transform).anchoredPosition = Vector2.left * 119f;
            home.onClick.AddListener(game.ResetRun);
            var retry = MenuButton("Retry", parent, anchor, Green,
                Symbol("#..####..","####..##.","###....##","####....#","........#","#.......#","##.....##",".##...##.","..#####.."));
            ((RectTransform)retry.transform).anchoredPosition = Vector2.right * 119f;
            retry.onClick.AddListener(game.RestartFromMenu);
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
                distanceFillImage.color = Color.Lerp(Orange, new Color32(0, 175, 232, 255), 0.7f + 0.3f * Mathf.Sin(beat * 6.28f));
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
            var determined = Symbol(
                "......kkkkkk....",
                "....kkwwwwwwkk..",
                "...kwwwwwwwwwwk.",
                "..kwwwwwwwkkwwk.",
                "..kwwwwwkkwwwwwk",
                "..kwwwkkkwwwwwwk",
                "..kwwwkkwwwwwwwk",
                ".kkwwwwwwwwwwwk.",
                "koookwwwwwwwwk..",
                "kooooookwwwwwk..",
                ".kkkkkkwwwwwwk..",
                "......kwwwwwwwk.",
                "......kwwwwwwwwk",
                ".....kwwwwwwwwwk",
                "....kwwwwwwwwwk.",
                "....kkkkkkkkkk..");
            Icon(sprintFace, determined, 0.5f, 196f);
            var bolt = Symbol("....yyyy.","...yyyy..","..yyyy...","..yyyyyy.","...yyyy..","...yyy...","..yyy....","..yy.....",".y.......");
            lightning = Icon(sprintFace, bolt, 0.5f, 138f).rectTransform;
            lightning.anchoredPosition = new Vector2(-136, 14);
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
            distanceFillImage.color = Color.Lerp(Orange, Color.yellow, Mathf.PingPong(Time.time * 7f, 1f));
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
            var canvas = distanceFillImage.canvas;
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
            var yelling = Symbol(
                ".....kkkkkk.....",
                "....kyyyyyyk....",
                "...kyyyyyyyyk...",
                "...kyyhhhhyyk...",
                "...krrrrrrrrk...",
                ".kkkyyyyyyyykkk.",
                "kyyyyyyyyyyyyyyk",
                ".kkbbbbbbbbbbkk.",
                "..kbbkssssskbk..",
                "..kbskkssskksk..",
                "..kssskssskssk..",
                "..ksssbwwwbssk..",
                "...ksbkkkkkbk...",
                "...kbbkrrrkbbk..",
                "....kbbrrrbbk...",
                ".....kkkkkkk....");
            Icon(shout, yelling, 0.5f, 184f).rectTransform.anchoredPosition = Vector2.left * 145f;
            var cry = NewText(shout, "ShoutMarks", "!@#$!@#$", 56, Cream, TextAnchor.MiddleCenter);
            SetAnchors(cry.rectTransform, new Vector2(0.38f, 0.32f), new Vector2(1.1f, 0.95f));
            cry.horizontalOverflow = HorizontalWrapMode.Overflow;
            cry.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
            cry.GetComponent<Outline>().effectDistance = new Vector2(4, -4);
            cry.GetComponent<Outline>().effectColor = new Color32(67, 23, 14, 255);
            shout.gameObject.SetActive(false);

            surprise = NewRect("StartledGoose", safeArea);
            Place(surprise, new Vector2(1f, 0.74f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(350f, 230f));
            surpriseFade = surprise.gameObject.AddComponent<CanvasGroup>();
            surpriseFade.blocksRaycasts = false;
            var startledFace = Symbol(
                "......kkkkkk....",
                "....kkwwwwwwkk..",
                "...kwwwwwwwwwwk.",
                "...kwkkwwwkkwwk.",
                "..kwkwwkwkwwkwwk",
                "..kwkwkkwkwkkwwk",
                "..kwkwwkwkwwkwwk",
                "..kkwkkwwwkkwwwk",
                ".kookkkkkwwwwwk.",
                "kooooookwwwwwwk.",
                ".kkkkrrkwwwwwk..",
                "....krrkwwwwwk..",
                "..koooookwwwwk..",
                "...kkkkkwwwwwk..",
                "......kwwwwwwwk.",
                ".....kwwwwwwwwwk");
            Icon(surprise, startledFace, 0.5f, 210f).rectTransform.anchoredPosition = Vector2.right * 42f;
            var alarm = Icon(surprise, Symbol("yy..yy...","yy..yy...","yy..yy...","yy..yy...","yy..yy...",".........","yy..yy...","yy..yy...","........."), 0.5f, 120f);
            alarm.rectTransform.anchoredPosition = new Vector2(-94f, 65f);
            alarm.rectTransform.localRotation = Quaternion.Euler(0, 0, 14);
            var ink = alarm.gameObject.AddComponent<Outline>();
            ink.effectColor = new Color32(65, 29, 16, 255);
            ink.effectDistance = new Vector2(6, -6);
            surprise.gameObject.SetActive(false);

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
            surprise.gameObject.SetActive(true);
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
            var background = AddImage(start, new Color32(30, 49, 63, 255), null, false);
            var tap = startPanel.AddComponent<Button>();
            tap.targetGraphic = background;
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(game.BeginIntro);
            titleArt = Picture("MainArt", start, "HonkOpen", 9f / 16f, 1f);
            var art = titleArt.rectTransform;
            restingFace = NewRect("RestingFace", art).gameObject.AddComponent<RawImage>();
            restingFace.texture = Resources.Load<Texture2D>("Title/HonkClosed");
            restingFace.raycastTarget = false;
            Region(restingFace.rectTransform, 0.253f, 0.076f, 0.15f, 0.081f);
            restingFace.uvRect = new Rect(0.253f, 1f - 0.157f, 0.15f, 0.081f);
            for (int i = 0; i < echoes.Length; i++)
            {
                var line = echoes[i] = NewRect("HonkRay", art);
                line.anchorMin = line.anchorMax = new Vector2(0.344f, 0.895f);
                AddImage(line, new Color32(255, 198, 20, 255), roundSprite, true).raycastTarget = false;
            }
            HitArea(art, "Play", 0.228f, 0.713f, 0.535f, 0.14f, game.BeginIntro);
            HitArea(art, "Settings", 0.293f, 0.865f, 0.195f, 0.1f, game.ToggleTitleSettings);
            HitArea(art, "ExitGame", 0.506f, 0.865f, 0.195f, 0.1f, Quit);

        }

        void CloseSettings()
        {
            if (game.MenuOpen) game.ToggleMenu();
            else if (game.TitleSettingsOpen) game.ToggleTitleSettings();
        }

        void BuildSettings(RectTransform panel)
        {
            settingsArt = Picture("TitleSettings", panel, "Settings", 9f / 16f, 1f).rectTransform;
            var frame = NewRect("SettingsFrame", settingsArt);
            Region(frame, 0.15f, 0.35f, 0.70f, 0.42f);
            AddImage(frame, Color.clear, null, false);
            HitArea(settingsArt, "CloseSettings", 0.71f, 0.33f, 0.13f, 0.074f, CloseSettings);
            levelSprite = MakeRoundSprite(128, 63, true);
            BuildVolumeSlider("Sound", 599f, 0.8f);
            BuildVolumeSlider("Music", 724f, 0.55f);
            var off = NewRect("VibrationOff", settingsArt);
            Region(off, 387f / 720f, 819f / 1280f, 128f / 720f, 60f / 1280f);
            AddImage(off, new Color32(100, 45, 20, 255), circleSprite, true).raycastTarget = false;
            var track = NewRect("OffTrack", off);
            SetAnchors(track, new Vector2(0.012f, 0.045f), new Vector2(0.988f, 0.92f));
            AddImage(track, new Color32(185, 89, 44, 255), circleSprite, true).raycastTarget = false;
            var knob = NewRect("Knob", off);
            SetAnchors(knob, new Vector2(0.015f, 0.02f), new Vector2(0.465f, 0.98f));
            IvoryCap(knob);
            off.gameObject.SetActive(false);
            HitArea(settingsArt, "Vibration", 0.217f, 0.618f, 0.565f, 0.091f,
                () => off.gameObject.SetActive(!off.gameObject.activeSelf));
            // Reuse the button strip without repeating the gear at the top of the pause artwork.
            var strip = NewRect("PauseActions", settingsArt);
            pauseActions = strip.gameObject;
            Region(strip, 0.10f, 0.778f, 0.80f, 0.204f);
            AddImage(strip, new Color32(110, 48, 9, 255), roundSprite, true).raycastTarget = false;
            var inset = NewRect("ActionPanel", strip);
            Region(inset, 0.008f, 0.014f, 0.984f, 0.962f);
            AddImage(inset, Color.white, roundSprite, true).raycastTarget = false;
            inset.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var row = NewRect("ActionArt", inset);
            Stretch(row);
            var art = row.gameObject.AddComponent<RawImage>();
            art.texture = Resources.Load<Texture2D>("Title/Pause");
            art.uvRect = new Rect(0.042f, 0.088f, 0.916f, 0.612f);
            art.raycastTarget = false;
            HitArea(strip, "Home", 0.035f, 0.07f, 0.3f, 0.76f, game.ResetRun);
            HitArea(strip, "Resume", 0.35f, 0.07f, 0.3f, 0.76f, game.ToggleMenu);
            HitArea(strip, "Quit", 0.665f, 0.07f, 0.3f, 0.76f, Quit);
            pauseActions.SetActive(false);
        }

        void IvoryCap(RectTransform knob)
        {
            AddImage(knob, Color.white, circleSprite, false).raycastTarget = false;
            knob.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var cap = NewRect("Ivory", knob);
            Stretch(cap);
            var art = cap.gameObject.AddComponent<RawImage>();
            art.texture = settingsArt.GetComponent<RawImage>().texture;
            art.uvRect = new Rect(456f / 720f, 1f - 877f / 1280f, 57f / 720f, 57f / 1280f);
            art.raycastTarget = false;
        }

        // Values are local to the menu. Audio and device vibration are intentionally unchanged.
        void BuildVolumeSlider(string name, float centerY, float initial)
        {
            var root = NewRect(name, settingsArt);
            Region(root, 326f / 720f, (centerY - 42f) / 1280f, 222f / 720f, 84f / 1280f);
            AddImage(root, new Color32(126, 54, 6, 255), circleSprite, true);

            RectTransform Layer(string label, float x, float y, float w, float h, Color32 color)
            {
                var part = NewRect(label, root);
                Region(part, x / 222f, y / 84f, w / 222f, h / 84f);
                AddImage(part, color, circleSprite, true).raycastTarget = false;
                return part;
            }
            Layer("Gold", 2, 2, 218, 78, new Color32(255, 181, 14, 255));
            Layer("Bevel", 5, 3, 212, 72, new Color32(255, 236, 102, 255));
            Layer("Inset", 9, 9, 204, 65, new Color32(117, 54, 16, 255));
            Layer("Track", 12, 14, 198, 57, new Color32(167, 81, 29, 255));
            var fill = NewRect("Level", root);
            AddImage(fill, Color.white, levelSprite, true).raycastTarget = false;
            var travel = NewRect("Travel", root);
            Region(travel, 41f / 222f, 12f / 84f, 140f / 222f, 58f / 84f);
            var thumb = NewRect("Thumb", travel);
            Stretch(thumb);
            var fit = thumb.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = 1;
            IvoryCap(thumb);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.transition = Selectable.Transition.None;
            slider.handleRect = thumb;
            slider.value = initial;
            void FitFill(float value)
            {
                Region(fill, 12f / 222f, 12f / 84f, (58f + 140f * value) / 222f, 58f / 84f);
            }
            slider.onValueChanged.AddListener(FitFill);
            FitFill(initial);
        }

        void UpdateTitle()
        {
            titleArt.gameObject.SetActive(!game.TitleSettingsOpen);
            float t = game.IntroTime;
            titleFade.blocksRaycasts = game.State == GameState.Ready;
            titleFade.alpha = 1f - Mathf.SmoothStep(0, 1, (t - 0.87f) / (GameManager.IntroDuration - 0.87f));
            float voice = t - GameManager.HonkAt;
            restingFace.enabled = voice < 0;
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
            if (shout.gameObject.activeSelf)
            {
                float t = Time.time - shoutStart;
                float enter = Mathf.Clamp01(t / 0.13f);
                shout.anchoredPosition = Vector2.left * (510f * (1f - enter) * (1f - enter));
                shout.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(45f * t) * 3f);
                shout.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(t * 32f));
                shoutFade.alpha = Mathf.Clamp01((1.05f - t) / 0.22f);
                float recoil = Mathf.Clamp01((t - 0.09f) / 0.18f);
                float shake = Mathf.Sin(62f * t) * (1f - Mathf.Clamp01(t));
                surprise.anchoredPosition = new Vector2(390f * (1f - recoil) * (1f - recoil), 14f * shake);
                surprise.localRotation = Quaternion.Euler(0, 0, -8f + shake * 13f);
                surprise.localScale = Vector3.one * (1f + 0.21f * Mathf.Sin(recoil * Mathf.PI) + 0.05f * shake);
                surpriseFade.alpha = shoutFade.alpha;
                if (t >= 1.05f)
                {
                    shout.gameObject.SetActive(false);
                    surprise.gameObject.SetActive(false);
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
        static Sprite MakeRoundSprite(int size, int radius, bool glossy = false)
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
                    Color pixel = Color.white;
                    if (glossy)
                    {
                        float t = py / size;
                        pixel = Color.Lerp(new Color32(52, 151, 0, 255), new Color32(202, 255, 12, 255), t);
                        pixel = Color.Lerp(pixel, Color.white, 0.48f * Mathf.Clamp01(1f - 18f * Mathf.Abs(t - 0.86f)));
                    }
                    pixel.a = a;
                    pixels[y * size + x] = pixel;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
