using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Honk
{
    /// <summary>
    /// 메인 화면, 시작 연출, 설정창, 소리/진동 설정.
    /// - 앱을 켜면 로고가 뜨고, 거위가 왼쪽에서 통통 뛰어 들어와 로고 위에서 꽥! 한 뒤 메인 화면 버튼이 나온다. (화면을 누르면 건너뜀)
    /// - 메인 화면: 큰 시작 버튼, 설정, 나가기
    /// - 시작 버튼을 누르면 3컷 만화가 클릭할 때마다 한 컷씩 나오고, 마지막 컷 다음 클릭에 게임이 시작된다.
    /// - 설정창: 효과음, 배경음악, 진동 스위치. 게임 중에 열면 아래에 이어하기 / 처음부터 / 처음 화면 버튼도 나온다.
    /// </summary>
    public partial class HonkHUD
    {
        const string SfxKey = "honk_sound_on";
        const string MusicKey = "honk_music_on";
        const string VibrateKey = "honk_vibrate_on";

        // 시작 연출 타이밍(초)
        const float IntroPopAt = 0.85f;   // 거위가 간판 뒤에서 갑자기 튀어나옴
        const float IntroPopTime = 0.26f;
        const float IntroQuackAt = 1.15f;
        const float IntroMenuIn = 1.7f;
        const float IntroEnd = 2.3f;
        const float PanelBorderScale = 0.7f; // 1보다 작을수록 나무 테두리가 두꺼워진다
        const float LogoY = -430f;
        const float LogoWidth = 800f;
        const float PlayWidth = 450f; // 아래 두 버튼(설정, 나가기)이 놓인 너비와 같게
        const float PerchX = -250f;

        static bool introPlayed; // 앱을 켠 뒤 한 번만

        // 에디터에서 '도메인 다시 불러오기'를 꺼 둔 경우에도 Play를 누를 때마다 연출이 나오게
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetIntroFlag()
        {
            introPlayed = false;
            comicSeen = false;
        }

        GameObject menuPanel;
        RectTransform menuContent;
        RectTransform menuLogo;
        RectTransform menuGooseIntro;
        RectTransform honkBurst;
        Image honkBurstImage;
        RectTransform menuFarmer;
        RectTransform menuGooseRun;
        RectTransform playButtonRect;
        CanvasGroup menuButtons;
        Image menuDustFarmer;
        Image menuDustGoose;
        bool gooseOnLogo;        // 거위가 로고 그림 안 정해진 자리에 붙어 있다
        bool menuCharsOnBackground; // 농부와 거위가 배경 그림 위 정해진 자리에 붙어 있다
        bool startAfterLoading;  // 만화 뒤 로딩이 끝나면 게임 시작
        float perchY;
        float menuClock; // 메인 화면이 뜬 뒤 흐른 시간(초). 한 프레임에 최대 0.1초만 더한다
        bool introRunning;
        bool honkPlayed;
        float nextIdleHonk;
        float idleHonkAt = -99f;

        // 시작 만화 (클릭할 때마다 한 컷씩)
        const float ComicPopTime = 0.38f;
        static bool comicSeen;
        GameObject comicPanel;
        readonly RectTransform[] comicCuts = new RectTransform[3];
        readonly CanvasGroup[] comicGroups = new CanvasGroup[3];
        readonly Vector2[] comicHome = new Vector2[3];
        readonly float[] comicShownAt = new float[3];
        static readonly float[] ComicTilt = { -1.5f, 1.2f, -0.8f };
        RectTransform comicTapHint;
        int comicCount;    // 그림이 들어 있는 컷 수
        int comicStep;     // 지금까지 보여 준 컷 수 (0 = 만화 닫힘)
        float comicStepAt;
        bool pendingStart; // 다음 프레임에 게임 시작

        GameObject settingsPanel;
        GameObject pauseButtons;
        bool menuSettingsOpen;
        readonly Image[] toggleImages = new Image[3];
        readonly float[] togglePunch = new float[3];
        bool sfxOn = true, musicOn = true, vibrateOn = true;
        AudioSource musicSource;
        AudioSource sfxSource;

        void Start()
        {
            if (game && game.input)
            {
                game.input.OnBack += HandleMenuBack;
                game.input.OnJump += HandleMenuJump;
            }
        }

        void OnDestroy()
        {
            ReleaseWardrobe();
            if (game && game.input)
            {
                game.input.OnBack -= HandleMenuBack;
                game.input.OnJump -= HandleMenuJump;
            }
        }

        // ---------------------------------------------------------------- 메인 화면

        void BuildMainMenu(RectTransform parent)
        {
            var panel = NewRect("MainMenu", parent);
            Stretch(panel);
            menuPanel = panel.gameObject;

            // 배경 (화면을 꽉 채우도록 비율 유지 확대). 누르면 시작 연출 건너뛰기
            var bg = NewRect("Background", panel);
            Stretch(bg);
            Image bgImage;
            if (art && art.menuBackground)
            {
                bgImage = AddImage(bg, Color.white, art.menuBackground, false);
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.menuBackground.rect.width / art.menuBackground.rect.height;
            }
            else
            {
                bgImage = AddImage(bg, new Color32(120, 190, 240, 255), null, false);
            }
            var skip = bg.gameObject.AddComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.targetGraphic = bgImage;
            skip.onClick.AddListener(SkipIntro);

            // 배경을 뺀 나머지는 안전 영역(노치, 홈 바 안쪽)에 맞춘다. 위치는 ApplySafeArea가 잡는다
            menuContent = NewRect("Content", panel);
            Stretch(menuContent);

            // 달리는 농부와 도망치는 거위
            menuCharsOnBackground = art && art.menuBackground && art.menuCharactersSeparate && art.menuFarmer && art.menuGoose;
            if (menuCharsOnBackground)
            {
                // 배경 그림 위 정해진 자리에 붙인다 (배경이 늘어나도 같이 늘어남). 좌우로 살짝 움직인다
                // 발밑 먼지: 캐릭터보다 먼저 만들어 뒤에 깔리게. 오른쪽 아래(발 쪽)를 기준으로 커지며 뒤로 흩어진다
                if (art.menuDustFarmer) menuDustFarmer = AreaPicture(bg, "DustFarmer", art.menuDustFarmer, art.menuDustFarmerArea, new Vector2(1f, 0f)).GetComponent<Image>();
                if (art.menuDustGoose) menuDustGoose = AreaPicture(bg, "DustGoose", art.menuDustGoose, art.menuDustGooseArea, new Vector2(1f, 0f)).GetComponent<Image>();
                menuFarmer = AreaPicture(bg, "Farmer", art.menuFarmer, art.menuFarmerArea, new Vector2(0.5f, 0f));
                menuGooseRun = AreaPicture(bg, "GooseRun", art.menuGoose, art.menuGooseArea, new Vector2(0.5f, 0f));
            }
            else
            {
                menuFarmer = PictureRect(menuContent, "Farmer", art ? art.menuFarmer : null, IconId.Farmer, 540f);
                Place(menuFarmer, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-250f, -1060f), menuFarmer.sizeDelta);
                menuGooseRun = PictureRect(menuContent, "GooseRun", art ? art.menuGoose : null, IconId.Goose, 400f);
                Place(menuGooseRun, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(250f, -1100f), menuGooseRun.sizeDelta);
                if (art && art.menuBackground)
                {
                    // 배경 그림만 쓴다
                    menuFarmer.gameObject.SetActive(false);
                    menuGooseRun.gameObject.SetActive(false);
                }
            }

            // 로고
            menuLogo = NewRect("Logo", menuContent);
            if (art && art.logo)
            {
                float h = LogoWidth * art.logo.rect.height / art.logo.rect.width;
                Place(menuLogo, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, LogoY), new Vector2(LogoWidth, h));
                var logoImage = AddImage(menuLogo, Color.white, art.logo, false);
                logoImage.preserveAspect = true;
                logoImage.raycastTarget = false;
            }
            else
            {
                Place(menuLogo, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, LogoY), new Vector2(920f, 300f));
                var title = NewText(menuLogo, "Title", "HONK!", 190, Orange, TextAnchor.MiddleCenter);
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            perchY = LogoY + menuLogo.sizeDelta.y * 0.5f - 40f; // 로고 윗변에 발이 살짝 걸치게

            // 시작 연출 거위: 로고 간판 왼쪽 위에 걸터앉은 자리. 아래 가운데 기준으로 쑥 튀어나온다
            var burstSprite = art ? art.honkBurst : null;
            gooseOnLogo = art && art.logo && art.introGoose;
            if (gooseOnLogo)
            {
                menuGooseIntro = AreaPicture(menuLogo, "IntroGoose", art.introGoose, art.logoGooseArea, new Vector2(0.5f, 0f));
                // 꽥! 효과선 (부리 위쪽). 왼쪽 아래 기준으로 퍼진다
                honkBurst = NewRect("HonkBurst", menuLogo);
                SetArea(honkBurst, art.logoBurstArea, new Vector2(0f, 0f));
            }
            else
            {
                menuGooseIntro = PictureRect(menuContent, "IntroGoose", art ? art.introGoose : null, IconId.Goose, 250f);
                Place(menuGooseIntro, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(PerchX, perchY), menuGooseIntro.sizeDelta);
                honkBurst = NewRect("HonkBurst", menuGooseIntro);
                float burstH = 120f;
                float burstW = burstSprite ? burstH * burstSprite.rect.width / burstSprite.rect.height : burstH;
                Place(honkBurst, new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(-6f, -55f), new Vector2(burstW, burstH));
            }
            if (burstSprite)
            {
                honkBurstImage = AddImage(honkBurst, Color.white, burstSprite, false);
                honkBurstImage.raycastTarget = false;
            }
            else
            {
                var t = NewText(honkBurst, "Burst", "!!", 110, Yellow, TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                honkBurstImage = null;
            }
            honkBurst.gameObject.SetActive(false);

            // 버튼들
            var buttons = NewRect("Buttons", menuContent);
            Stretch(buttons);
            menuButtons = buttons.gameObject.AddComponent<CanvasGroup>();

            playButtonRect = NewRect("PlayButton", buttons);
            Place(playButtonRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 385f), new Vector2(PlayWidth, PlayWidth * 0.39f));
            Image playTarget;
            bool playHasFrame = art && art.playButton && art.playButtonIncludesFrame;
            if (playHasFrame)
            {
                // 버튼 그림 하나로 끝 (나무 틀 포함)
                playButtonRect.sizeDelta = new Vector2(PlayWidth, PlayWidth * art.playButton.rect.height / art.playButton.rect.width);
                playTarget = AddImage(playButtonRect, Color.white, art.playButton, false);
            }
            else if (art && art.panelFrame)
            {
                var frameImg = AddImage(playButtonRect, Color.white, art.panelFrame, art.panelFrame.border != Vector4.zero);
                frameImg.pixelsPerUnitMultiplier = PanelBorderScale;
                playTarget = frameImg;
            }
            else
            {
                playTarget = AddImage(playButtonRect, new Color32(150, 90, 45, 255), roundSprite, true);
            }
            var pill = NewRect("Pill", playButtonRect);
            if (playHasFrame)
            {
                pill.gameObject.SetActive(false);
            }
            else if (art && art.playButton)
            {
                Place(pill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PlayWidth * 0.875f, PlayWidth * 0.875f * art.playButton.rect.height / art.playButton.rect.width));
                AddImage(pill, Color.white, art.playButton, false).raycastTarget = false;
            }
            else
            {
                Place(pill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PlayWidth * 0.84f, PlayWidth * 0.3f));
                AddImage(pill, Yellow, roundSprite, true).raycastTarget = false;
                var tri = NewRect("Icon", pill);
                Place(tri, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
                AddIcon(tri, IconId.Resume);
            }
            var play = playButtonRect.gameObject.AddComponent<Button>();
            play.targetGraphic = playTarget;
            play.onClick.AddListener(OnPlayPressed);
            playButtonRect.gameObject.AddComponent<HonkPressScale>();

            // 아래 한 줄: 설정, 옷장, 나가기 (셋을 합친 너비 = 시작 버튼 너비)
            RoundButton(buttons, new Vector2(0.5f, 0f), new Vector2(-150f, 170f), 150f, IconId.Settings, Dark, OpenMenuSettings);
            RoundButton(buttons, new Vector2(0.5f, 0f), new Vector2(150f, 170f), 150f, IconId.Exit, Dark, () => { if (game) game.QuitGame(); });
            if (art && art.wardrobeButton)
            {
                var wardrobe = NewRect("Button_Wardrobe", buttons);
                Place(wardrobe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(150f, 150f));
                var wardrobeImage = AddImage(wardrobe, Color.white, art.wardrobeButton, false);
                var wardrobeButton = wardrobe.gameObject.AddComponent<Button>();
                wardrobeButton.targetGraphic = wardrobeImage;
                wardrobeButton.onClick.AddListener(OpenWardrobe);
                wardrobe.gameObject.AddComponent<HonkPressScale>();
            }
            else
            {
                RoundButton(buttons, new Vector2(0.5f, 0f), new Vector2(0f, 170f), 150f, IconId.Farmer, Orange, OpenWardrobe);
            }

            menuPanel.SetActive(false);
        }

        /// <summary>그림 한 장을 비율에 맞게 담는 칸. 그림이 없으면 코드로 그린 아이콘.</summary>
        /// <summary>부모 그림 안의 정해진 자리(0~1)에 맞춰 놓는다. 부모가 늘어나면 같이 늘어난다.</summary>
        static void SetArea(RectTransform r, Rect area, Vector2 pivot)
        {
            r.anchorMin = new Vector2(area.xMin, area.yMin);
            r.anchorMax = new Vector2(area.xMax, area.yMax);
            r.pivot = pivot;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        RectTransform AreaPicture(RectTransform parent, string name, Sprite sprite, Rect area, Vector2 pivot)
        {
            var r = NewRect(name, parent);
            SetArea(r, area, pivot);
            AddImage(r, Color.white, sprite, false).raycastTarget = false;
            return r;
        }

        RectTransform PictureRect(RectTransform parent, string name, Sprite sprite, IconId fallback, float height)
        {
            var r = NewRect(name, parent);
            Image img;
            if (sprite)
            {
                img = AddImage(r, Color.white, sprite, false);
                img.preserveAspect = true;
                r.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
            }
            else
            {
                img = AddIcon(r, fallback);
                r.sizeDelta = new Vector2(height, height);
            }
            img.raycastTarget = false;
            return r;
        }

        void ShowMenu(bool show)
        {
            if (menuPanel.activeSelf == show) return;
            menuPanel.SetActive(show);
            if (!show)
            {
                menuSettingsOpen = false;
                CloseComic();
                CloseWardrobe();
                return;
            }
            if (!introPlayed)
            {
                introPlayed = true;
                introRunning = true;
                menuClock = 0f;
                honkPlayed = false;
                StartLoading();
            }
            else
            {
                introRunning = false;
                menuClock = IntroEnd + 1f;
                honkPlayed = true;
            }
            nextIdleHonk = Time.unscaledTime + 4.5f;
            ApplyMenuPose(menuClock);
        }

        void SkipIntro()
        {
            if (!introRunning || loadingActive) return; // 로딩 중에는 건너뛰지 않는다
            menuClock = Mathf.Max(menuClock, IntroEnd);
            honkPlayed = true;
        }

        void UpdateMenu()
        {
            float udt = Time.unscaledDeltaTime;
            for (int i = 0; i < toggleImages.Length; i++)
            {
                if (!toggleImages[i]) continue;
                togglePunch[i] = Mathf.MoveTowards(togglePunch[i], 0f, udt * 5f);
                toggleImages[i].rectTransform.localScale = Vector3.one * (1f + togglePunch[i] * 0.12f);
            }

            // 메인 화면이 떠 있는 동안 시작 키(Space, 위로 스와이프)는 여기서 처리한다 (HandleMenuJump)
            if (game) game.StartLocked = menuPanel && menuPanel.activeSelf;
            if (pendingStart)
            {
                pendingStart = false;
                if (game && game.State == GameState.Ready) game.StartRun();
            }
            UpdateWardrobe();
            bool loading = UpdateLoading(); // 만화 뒤 로딩은 게임이 시작된 뒤에도 마저 사라져야 해서 먼저 돌린다
            if (!menuPanel || !menuPanel.activeSelf) return;
            UpdateComic();
            if (loading) return; // 로딩이 끝난 뒤에 로고 연출이 시작된다

            menuClock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float t = menuClock;
            if (introRunning && t >= IntroEnd) introRunning = false;
            if (!honkPlayed && t >= IntroQuackAt)
            {
                honkPlayed = true;
                PlaySfx(art ? art.honkSound : null);
            }
            // 메인 화면에서도 가끔 꽥
            if (!introRunning && Time.unscaledTime >= nextIdleHonk)
            {
                idleHonkAt = Time.unscaledTime;
                nextIdleHonk = Time.unscaledTime + Random.Range(4f, 7f);
            }
            ApplyMenuPose(t);
        }

        void ApplyMenuPose(float t)
        {
            float now = Time.unscaledTime;

            // 로고: 톡 튀어나옴 → 꽥 할 때 흔들림
            float logoPop = t < 0.5f ? EaseOutBack(Mathf.Clamp01(t / 0.5f)) : 1f;
            float quack = QuackCurve(t - IntroQuackAt);
            float idleQuack = QuackCurve(now - idleHonkAt);
            menuLogo.localScale = Vector3.one * Mathf.Max(0.001f, logoPop) * (1f + 0.03f * Mathf.Sin(now * 2f));
            menuLogo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(quack * Mathf.PI * 6f) * 3f * quack);

            // 거위: 간판 뒤에서 갑자기 쑥 튀어나온다 (아래에서 위로 늘어나며 살짝 넘쳤다 돌아옴)
            float rot = 0f, sx = 1f, sy = 1f;
            float pop = Mathf.Clamp01((t - IntroPopAt) / IntroPopTime);
            if (pop < 1f)
            {
                float pe = pop <= 0f ? 0f : EaseOutBack(pop);
                sy = pe;
                sx = Mathf.LerpUnclamped(0.7f, 1f, pe);
                rot = (1f - pop) * 10f;
            }
            else
            {
                // 꽥: 몸을 쭉 펴며 커짐
                float q = Mathf.Max(quack, idleQuack);
                sx *= 1f + 0.14f * q;
                sy *= 1f + 0.22f * q;
                rot = -6f * q;
                // 평소: 살짝 숨쉬기
                sy *= 1f + 0.025f * Mathf.Sin(now * 3f);
            }
            if (!gooseOnLogo) menuGooseIntro.anchoredPosition = new Vector2(PerchX, perchY);
            menuGooseIntro.localRotation = Quaternion.Euler(0f, 0f, rot);
            menuGooseIntro.localScale = new Vector3(Mathf.Max(0.001f, sx), Mathf.Max(0.001f, sy), 1f);

            // 꽥 효과선
            float burst = Mathf.Max(quack, idleQuack);
            bool showBurst = burst > 0.01f;
            if (honkBurst.gameObject.activeSelf != showBurst) honkBurst.gameObject.SetActive(showBurst);
            if (showBurst)
            {
                honkBurst.localScale = Vector3.one * (0.6f + 0.6f * burst);
                if (honkBurstImage) SetAlpha(honkBurstImage, Mathf.Clamp01(burst * 2f));
            }

            // 메인 화면 요소 등장
            float k2 = Mathf.Clamp01((t - IntroMenuIn) / 0.55f);
            float e = EaseOutBack(k2);
            if (menuCharsOnBackground)
            {
                // 배경 위 제자리에서 좌우로 살짝 왔다 갔다 (농부가 다가가면 거위가 달아나는 느낌으로 조금 어긋나게)
                menuFarmer.anchoredPosition = new Vector2(Mathf.Sin(now * 1.7f) * 10f, Mathf.Abs(Mathf.Sin(now * 8f)) * 4f);
                menuFarmer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.7f) * -1.2f);
                menuGooseRun.anchoredPosition = new Vector2(Mathf.Sin(now * 1.7f - 0.9f) * 12f, Mathf.Abs(Mathf.Sin(now * 10f)) * 5f);
                menuGooseRun.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.7f - 0.9f) * -1.5f);
                AnimateDust(menuDustFarmer, now, 0f, menuFarmer.anchoredPosition.x);
                AnimateDust(menuDustGoose, now, 0.45f, menuGooseRun.anchoredPosition.x);
            }
            else
            {
                menuFarmer.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-900f, -250f, e), -1060f + Mathf.Sin(now * 10f) * 8f);
                menuFarmer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 10f) * 2.5f);
                menuGooseRun.anchoredPosition = new Vector2(Mathf.LerpUnclamped(900f, 250f, e), -1100f + Mathf.Abs(Mathf.Sin(now * 12f)) * 16f);
            }
            menuButtons.alpha = k2;
            menuButtons.interactable = k2 >= 1f;
            menuButtons.blocksRaycasts = k2 >= 1f;
            playButtonRect.localScale = Vector3.one * Mathf.Max(0.001f, e) * (1f + 0.035f * Mathf.Sin(now * 4f));
        }

        /// <summary>발밑 먼지: 작게 피어올라 커지면서 뒤(왼쪽)로 밀려나며 옅어지기를 되풀이한다.</summary>
        static void AnimateDust(Image dust, float now, float offset, float followX)
        {
            if (!dust) return;
            float p = Mathf.Repeat(now * 1.15f + offset, 1f);
            var rt = dust.rectTransform;
            rt.anchoredPosition = new Vector2(followX - p * 26f, p * 6f);
            rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.2f, p);
            var c = dust.color;
            c.a = Mathf.Clamp01(Mathf.Min(p * 6f, (1f - p) * 2.2f));
            dust.color = c;
        }

        /// <summary>꽥 한 번의 세기 (0 → 1 → 0, 0.6초)</summary>
        static float QuackCurve(float dt)
        {
            if (dt < 0f || dt > 0.6f) return 0f;
            return Mathf.Sin(dt / 0.6f * Mathf.PI);
        }

        static float EaseOutQuad(float x) => 1f - (1f - x) * (1f - x);

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float y = x - 1f;
            return 1f + c3 * y * y * y + c1 * y * y;
        }

        // ---------------------------------------------------------------- 설정창

        void BuildGearButton()
        {
            var gear = RoundButton(safeArea, new Vector2(1f, 1f), new Vector2(-80f, -76f), 120f, IconId.Settings, Dark, () => { if (game) game.Pause(); });
            settingsButton = gear.gameObject;
            settingsButton.SetActive(false);
        }

        void BuildSettingsWindow(RectTransform parent)
        {
            var panel = NewRect("SettingsWindow", parent);
            Stretch(panel);
            AddImage(panel, new Color(0f, 0f, 0f, 0.6f), null, false); // 뒤쪽 터치 막기
            settingsPanel = panel.gameObject;

            var box = NewRect("Box", panel);
            Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(840f, 800f));
            if (art && art.panelFrame)
                AddImage(box, Color.white, art.panelFrame, art.panelFrame.border != Vector4.zero).pixelsPerUnitMultiplier = PanelBorderScale;
            else
                AddImage(box, new Color32(250, 236, 205, 250), roundSprite, true);

            // 위쪽 가운데 톱니 (제목 대신)
            var head = NewRect("Header", box);
            if (art && art.settingsHeader)
            {
                // 나무 제목 판 (톱니 포함): 패널 위쪽 테두리에 걸쳐 놓는다
                Place(head, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(430f, 430f * art.settingsHeader.rect.height / art.settingsHeader.rect.width));
                AddImage(head, Color.white, art.settingsHeader, false).raycastTarget = false;
            }
            else
            {
                Place(head, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(200f, 200f));
                AddIcon(head, IconId.Settings);
            }

            BuildCloseButton(box, CloseSettings);

            var rows = new[] { IconId.Sfx, IconId.Music, IconId.Vibrate };
            for (int k = 0; k < rows.Length; k++)
            {
                int index = k;
                var row = NewRect("Row" + k, box);
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = new Vector2(1f, 1f);
                row.pivot = new Vector2(0.5f, 0.5f);
                row.offsetMin = new Vector2(80f, 0f);
                row.offsetMax = new Vector2(-80f, 0f);
                row.sizeDelta = new Vector2(row.sizeDelta.x, 160f);
                row.anchoredPosition = new Vector2(0f, -230f - k * 180f);
                if (art && art.settingsRow)
                    AddImage(row, Color.white, art.settingsRow, art.settingsRow.border != Vector4.zero).raycastTarget = false;
                else
                    AddImage(row, new Color(0.55f, 0.33f, 0.12f, 0.14f), roundSprite, true).raycastTarget = false;

                var icon = NewRect("Icon", row);
                Place(icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(120f, 0f), new Vector2(150f, 150f));
                AddIcon(icon, rows[k]);

                var toggle = NewRect("Toggle", row);
                Place(toggle, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(230f, 118f));
                toggleImages[k] = AddImage(toggle, Color.white, null, false);
                var tb = toggle.gameObject.AddComponent<Button>();
                tb.transition = Selectable.Transition.None;
                tb.targetGraphic = toggleImages[k];
                tb.onClick.AddListener(() => FlipSetting(index));
            }

            // 게임 중에 열었을 때만: 이어하기 / 처음부터 / 처음 화면
            var pause = NewRect("PauseButtons", panel);
            Place(pause, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -430f), new Vector2(800f, 200f));
            RoundButton(pause, new Vector2(0.5f, 0.5f), new Vector2(-240f, 0f), 190f, IconId.Resume, Green, () => { if (game) game.Resume(); });
            RoundButton(pause, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), 190f, IconId.Restart, Orange, () => { if (game) game.Restart(); });
            RoundButton(pause, new Vector2(0.5f, 0.5f), new Vector2(240f, 0f), 190f, IconId.Home, new Color32(58, 98, 168, 255), () => { if (game) game.ResetRun(); });
            pauseButtons = pause.gameObject;

            settingsPanel.SetActive(false);
        }

        void BuildCloseButton(RectTransform box, UnityAction onClose)
        {
            var close = NewRect("Close", box);
            Place(close, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(130f, 130f));
            bool picture = art && art.closeButton;
            if (picture) close.sizeDelta = new Vector2(144f, 144f);
            var ring = picture ? AddImage(close, Color.white, art.closeButton, false) : AddImage(close, Yellow, circleSprite, false);
            var b = close.gameObject.AddComponent<Button>();
            b.targetGraphic = ring;
            b.onClick.AddListener(onClose);
            close.gameObject.AddComponent<HonkPressScale>();
            if (picture) return; // 그림에 빨간 원과 X가 들어 있다
            var inner = NewRect("Red", close);
            Place(inner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 104f));
            AddImage(inner, Red, circleSprite, false).raycastTarget = false;
            foreach (float angle in new[] { 45f, -45f })
            {
                var bar = NewRect("X", inner);
                Place(bar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 17f));
                bar.localRotation = Quaternion.Euler(0f, 0f, angle);
                AddImage(bar, Color.white, null, false).raycastTarget = false;
            }
        }

        void RefreshSettingsPanel()
        {
            if (!settingsPanel || !game) return;
            bool paused = game.State == GameState.Paused;
            if (game.State != GameState.Ready) menuSettingsOpen = false;
            settingsPanel.SetActive(paused || menuSettingsOpen);
            pauseButtons.SetActive(paused);
        }

        void OpenMenuSettings()
        {
            if (introRunning || !game || game.State != GameState.Ready) return;
            menuSettingsOpen = true;
            RefreshSettingsPanel();
        }

        void CloseSettings()
        {
            if (!game) return;
            if (game.State == GameState.Paused)
            {
                game.Resume();
                return;
            }
            menuSettingsOpen = false;
            RefreshSettingsPanel();
        }

        void HandleMenuBack()
        {
            if (!game || game.State != GameState.Ready) return;
            if (comicStep > 0) CloseComic();          // 만화 보다가 ESC: 메인 화면으로
            else if (wardrobeOpen) CloseWardrobe();
            else if (menuSettingsOpen) CloseSettings();
            else SkipIntro();
        }

        /// <summary>메인 화면에서 Space / 위로 스와이프: 만화 중이면 다음 컷, 아니면 시작 버튼과 같다.</summary>
        void HandleMenuJump()
        {
            if (!game || game.State != GameState.Ready || !menuPanel || !menuPanel.activeSelf) return;
            if (comicStep > 0) AdvanceComic();
            else if (introRunning) SkipIntro();
            else if (!menuSettingsOpen && !wardrobeOpen && menuClock >= IntroEnd) OnPlayPressed();
        }

        // ---------------------------------------------------------------- 로딩 화면

        GameObject loadingPanel;
        CanvasGroup loadingGroup;
        Image loadingFillImage;
        RectTransform loadingRunway;
        RectTransform loadingFarmerRect;
        RectTransform loadingGooseRect;
        bool loadingActive;
        float loadingClock;
        const float LoadingFade = 0.35f;

        /// <summary>앱을 켜면 처음 한 번 보이는 로딩 화면: 막대가 차오르고 그 위로 작은 거위가 도망가고 농부가 쫓아간다.</summary>
        void BuildLoading(RectTransform parent)
        {
            if (!art || !art.loadingBackground) return;
            var panel = NewRect("Loading", parent);
            Stretch(panel);
            AddImage(panel, Color.black, null, false); // 뒤쪽 터치 막기
            loadingGroup = panel.gameObject.AddComponent<CanvasGroup>();
            loadingPanel = panel.gameObject;

            var bg = NewRect("Background", panel);
            Stretch(bg);
            AddImage(bg, Color.white, art.loadingBackground, false).raycastTarget = false;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = art.loadingBackground.rect.width / art.loadingBackground.rect.height;

            // 막대 틀 (아래쪽 가운데)
            const float trackWidth = 900f;
            float trackHeight = art.loadingTrack ? trackWidth * art.loadingTrack.rect.height / art.loadingTrack.rect.width : 110f;
            var track = NewRect("Track", panel);
            Place(track, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(trackWidth, trackHeight));
            if (art.loadingTrack) AddImage(track, Color.white, art.loadingTrack, false).raycastTarget = false;
            else AddImage(track, Dark, roundSprite, true).raycastTarget = false;

            // 채워지는 막대: 틀 안쪽 홈에 맞춘다
            var fill = NewRect("Fill", track);
            fill.anchorMin = new Vector2(0.055f, 0.27f);
            fill.anchorMax = new Vector2(0.945f, 0.73f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            loadingFillImage = AddImage(fill, art.loadingFill ? Color.white : Yellow, art.loadingFill ? art.loadingFill : roundSprite, false);
            loadingFillImage.type = Image.Type.Filled;
            loadingFillImage.fillMethod = Image.FillMethod.Horizontal;
            loadingFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            loadingFillImage.fillAmount = 0f;
            loadingFillImage.raycastTarget = false;

            // 막대 위를 달리는 농부와 거위
            loadingRunway = NewRect("Runway", track);
            loadingRunway.anchorMin = new Vector2(0.055f, 1f);
            loadingRunway.anchorMax = new Vector2(0.945f, 1f);
            loadingRunway.offsetMin = Vector2.zero;
            loadingRunway.offsetMax = Vector2.zero;
            loadingFarmerRect = PictureRect(loadingRunway, "Farmer", art.loadingFarmer, IconId.Farmer, 150f);
            loadingGooseRect = PictureRect(loadingRunway, "Goose", art.loadingGoose, IconId.Goose, 115f);
            loadingFarmerRect.pivot = loadingGooseRect.pivot = new Vector2(0.5f, 0f);

            loadingPanel.SetActive(false);
        }

        void StartLoading()
        {
            if (!loadingPanel) return;
            loadingActive = true;
            loadingClock = 0f;
            loadingGroup.alpha = 1f;
            loadingPanel.SetActive(true);
            ApplyLoading(0f);
        }

        /// <summary>로딩 화면이 떠 있는 동안 true (그동안 로고 연출은 기다린다).</summary>
        bool UpdateLoading()
        {
            if (!loadingActive) return false;
            float duration = config ? Mathf.Max(0.2f, config.loadingTime) : 2.5f;
            loadingClock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            ApplyLoading(Mathf.Clamp01(loadingClock / duration));
            float over = loadingClock - duration;
            if (over < 0f) return true;
            // 다 차면 서서히 사라지고 로고 연출 시작
            if (startAfterLoading)
            {
                // 만화 뒤 로딩: 다 차면 바로 게임 시작, 로딩 화면은 게임 위에서 사라진다
                startAfterLoading = false;
                pendingStart = true;
            }
            loadingGroup.alpha = 1f - Mathf.Clamp01(over / LoadingFade);
            if (over < LoadingFade) return true;
            loadingActive = false;
            loadingPanel.SetActive(false);
            return false;
        }

        void ApplyLoading(float progress)
        {
            // 처음엔 빠르게, 끝에서 살짝 느리게
            float p = 1f - (1f - progress) * (1f - progress);
            loadingFillImage.fillAmount = p;
            float now = Time.unscaledTime;
            // 거위는 막대가 찬 곳 바로 앞, 농부는 그 뒤를 쫓는다 (끝에 가까울수록 바짝)
            float gooseX = Mathf.Lerp(0.16f, 1f, p);
            float farmerX = gooseX - Mathf.Lerp(0.26f, 0.2f, p);
            SetRunner(loadingGooseRect, gooseX, Mathf.Abs(Mathf.Sin(now * 14f)) * 14f, Mathf.Sin(now * 14f) * 4f);
            SetRunner(loadingFarmerRect, farmerX, Mathf.Abs(Mathf.Sin(now * 11f)) * 10f, Mathf.Sin(now * 11f) * 3f);
        }

        static void SetRunner(RectTransform runner, float x, float hop, float tilt)
        {
            runner.anchorMin = runner.anchorMax = new Vector2(x, 0f);
            runner.anchoredPosition = new Vector2(0f, -18f + hop);
            runner.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        // ---------------------------------------------------------------- 시작 만화

        void BuildComic(RectTransform parent)
        {
            var panel = NewRect("Comic", parent);
            Stretch(panel);
            var back = AddImage(panel, new Color(0.09f, 0.06f, 0.04f, 0.94f), null, false);
            var next = panel.gameObject.AddComponent<Button>();
            next.transition = Selectable.Transition.None;
            next.targetGraphic = back;
            next.onClick.AddListener(AdvanceComic);
            comicPanel = panel.gameObject;

            var sprites = new Sprite[3];
            comicCount = 0;
            if (art)
            {
                foreach (var sprite in new[] { art.comicPanel1, art.comicPanel2, art.comicPanel3 })
                    if (sprite) sprites[comicCount++] = sprite;
            }

            // 세로로 차곡차곡 (원래 만화 배치 그대로), 화면 가운데 기준
            const float width = 980f, gap = 26f, border = 10f;
            float total = 0f;
            for (int i = 0; i < comicCount; i++) total += width * sprites[i].rect.height / sprites[i].rect.width + border * 2f;
            total += gap * Mathf.Max(0, comicCount - 1);
            float y = total * 0.5f;
            for (int i = 0; i < comicCount; i++)
            {
                float h = width * sprites[i].rect.height / sprites[i].rect.width + border * 2f;
                var cut = NewRect("Cut" + (i + 1), panel);
                comicHome[i] = new Vector2(0f, y - h * 0.5f);
                Place(cut, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), comicHome[i], new Vector2(width + border * 2f, h));
                AddImage(cut, Cream, roundSprite, true).raycastTarget = false; // 종이 테두리
                var picture = NewRect("Picture", cut);
                Stretch(picture);
                picture.offsetMin = new Vector2(border, border);
                picture.offsetMax = new Vector2(-border, -border);
                AddImage(picture, Color.white, sprites[i], false).raycastTarget = false;
                comicGroups[i] = cut.gameObject.AddComponent<CanvasGroup>();
                comicGroups[i].blocksRaycasts = false;
                comicGroups[i].interactable = false;
                comicGroups[i].alpha = 0f;
                comicCuts[i] = cut;
                y -= h + gap;
            }

            // 누르라는 표시 (손가락) : 오른쪽 아래
            comicTapHint = NewRect("TapHint", panel);
            Place(comicTapHint, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-120f, 92f), new Vector2(120f, 120f));
            AddIcon(comicTapHint, IconId.Tap);

            // 건너뛰기 : 오른쪽 위
            var skip = NewRect("Skip", panel);
            Place(skip, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-90f, -100f), new Vector2(120f, 120f));
            var skipBack = AddImage(skip, Dark, circleSprite, false);
            var skipButton = skip.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = skipBack;
            skipButton.onClick.AddListener(() => EndComic(true));
            skip.gameObject.AddComponent<HonkPressScale>();
            var skipMark = NewText(skip, "Mark", "\u00BB", 84, Cream, TextAnchor.MiddleCenter);
            skipMark.horizontalOverflow = HorizontalWrapMode.Overflow;

            comicPanel.SetActive(false);
        }

        /// <summary>시작 버튼: 만화가 있으면 만화부터, 없으면 바로 게임 시작.</summary>
        void OnPlayPressed()
        {
            if (!game || game.State != GameState.Ready || introRunning || menuSettingsOpen || comicStep > 0 || pendingStart || loadingActive || wardrobeOpen) return;
            bool showComic = comicCount > 0 && !(config && config.comicOncePerLaunch && comicSeen);
            if (!showComic)
            {
                pendingStart = true; // 다음 프레임에 시작 (같은 입력으로 농부가 바로 점프하지 않게)
                return;
            }
            comicSeen = true;
            for (int i = 0; i < comicCount; i++) comicGroups[i].alpha = 0f;
            comicPanel.SetActive(true);
            comicStep = 0;
            AdvanceComic(); // 첫 컷은 바로 나온다
        }

        /// <summary>다음 컷을 보여 준다. 마지막 컷까지 다 본 뒤 한 번 더 누르면 게임 시작.</summary>
        void AdvanceComic()
        {
            if (!comicPanel || !comicPanel.activeSelf) return;
            float now = Time.unscaledTime;
            if (comicStep > 0 && now - comicStepAt < 0.25f) return; // 연타로 컷이 건너뛰어지지 않게
            if (comicStep >= comicCount)
            {
                EndComic(true);
                return;
            }
            comicShownAt[comicStep] = now;
            comicStep++;
            comicStepAt = now;
            if (comicStep == 2) Vibrate(); // 거위가 뛰쳐나오는 컷
        }

        void EndComic(bool startGame)
        {
            CloseComic();
            if (!startGame) return;
            if (loadingPanel)
            {
                // 만화를 다 보면 로딩 화면이 한 번 더 나온 뒤 게임 시작
                startAfterLoading = true;
                StartLoading();
            }
            else pendingStart = true; // 같은 입력으로 농부가 바로 점프하지 않게 다음 프레임에 시작
        }

        void CloseComic()
        {
            comicStep = 0;
            if (comicPanel) comicPanel.SetActive(false);
        }

        void UpdateComic()
        {
            if (comicStep <= 0 || !comicPanel.activeSelf) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < comicCount; i++)
            {
                bool shown = i < comicStep;
                float age = shown ? now - comicShownAt[i] : 0f;
                float k = shown ? Mathf.Clamp01(age / ComicPopTime) : 0f;
                float e = EaseOutBack(k);
                comicGroups[i].alpha = Mathf.Clamp01(k * 2.5f);
                // 왼쪽, 오른쪽에서 번갈아 미끄러져 들어오며 톡 커진다
                float dir = i % 2 == 0 ? -1f : 1f;
                comicCuts[i].anchoredPosition = comicHome[i] + new Vector2(dir * (1f - e) * 420f, 0f);
                comicCuts[i].localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, e);
                // 등장 직후 흔들림 (둘째 컷은 크게)
                float shake = shown ? Mathf.Clamp01(1f - age / 0.55f) : 0f;
                float amp = i == 1 ? 5f : 2f;
                comicCuts[i].localRotation = Quaternion.Euler(0f, 0f, ComicTilt[i] + Mathf.Sin(age * 38f) * amp * shake);
            }
            comicTapHint.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(now * 6f));
        }

        // ---------------------------------------------------------------- 소리 / 진동

        void LoadSettings()
        {
            sfxOn = PlayerPrefs.GetInt(SfxKey, 1) == 1;
            musicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
            vibrateOn = PlayerPrefs.GetInt(VibrateKey, 1) == 1;
            ApplySettings();
        }

        void FlipSetting(int index)
        {
            switch (index)
            {
                case 0: sfxOn = !sfxOn; PlayerPrefs.SetInt(SfxKey, sfxOn ? 1 : 0); break;
                case 1: musicOn = !musicOn; PlayerPrefs.SetInt(MusicKey, musicOn ? 1 : 0); break;
                default:
                    vibrateOn = !vibrateOn;
                    PlayerPrefs.SetInt(VibrateKey, vibrateOn ? 1 : 0);
                    Vibrate();
                    break;
            }
            togglePunch[index] = 1f;
            ApplySettings();
        }

        void ApplySettings()
        {
            bool[] on = { sfxOn, musicOn, vibrateOn };
            for (int i = 0; i < toggleImages.Length; i++)
            {
                var img = toggleImages[i];
                if (!img) continue;
                var sprite = art ? (on[i] ? art.toggleOn : art.toggleOff) : null;
                if (sprite)
                {
                    img.sprite = sprite;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                else
                {
                    img.sprite = roundSprite;
                    img.type = Image.Type.Sliced;
                    img.color = on[i] ? Green : Disabled;
                }
            }

            AudioListener.volume = 1f; // 예전 버전의 '소리 끔'이 전체 볼륨을 0으로 둔 것을 되돌림
            if (!musicSource)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.ignoreListenerPause = true;
                musicSource.volume = 0.6f;
            }
            if (art && art.music && musicSource.clip != art.music) musicSource.clip = art.music;
            musicSource.mute = !musicOn;
            if (musicSource.clip && musicOn && !musicSource.isPlaying) musicSource.Play();
        }

        void PlaySfx(AudioClip clip)
        {
            if (!clip || !sfxOn) return;
            if (!sfxSource)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.ignoreListenerPause = true;
            }
            sfxSource.PlayOneShot(clip);
        }

        void Vibrate()
        {
            if (!vibrateOn) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        // ---------------------------------------------------------------- 공통 버튼

        /// <summary>동그란 버튼. 아트 세트에 버튼 모양까지 그려진 그림이 있으면 그 그림만 크게 쓴다.</summary>
        RectTransform RoundButton(RectTransform parent, Vector2 anchor, Vector2 pos, float size, IconId id, Color color, UnityAction onClick)
        {
            var b = NewRect("Button_" + id, parent);
            Place(b, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var bg = AddImage(b, color, circleSprite, false);
            var button = b.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(onClick);
            b.gameObject.AddComponent<HonkPressScale>();
            var icon = NewRect("Icon", b);
            Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.68f, size * 0.68f));
            AddIcon(icon, id);
            UseFullButton(bg, icon, id);
            return b;
        }
    }
}
