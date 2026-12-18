using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Honk
{
    /// <summary>
    /// 세로 화면 HUD를 실행 시 코드로 만든다. 뜻이 있는 글자는 쓰지 않고 그림(HonkIcons), 숫자, 기호로만 표현한다.
    /// - 위: 시간, 거리 게이지(농부 아이콘이 거위 쪽으로 다가감), 요동치는 거리 숫자, 무충돌 게이지
    /// - 왼쪽 위: 확성기를 쓰면 화난 농부 팝업(#$@#!!)
    /// - 오른쪽 아래: 아이템 버튼과 슬롯 3칸
    /// - 가운데: 그림 알림, 시작/결과 화면
    /// </summary>
    public partial class HonkHUD : MonoBehaviour
    {
        public GameManager game;
        public ItemSystem items;
        public HonkConfig config;
        public HonkArtSet art;

        static readonly Color Cream = new Color32(255, 246, 224, 255);
        static readonly Color Orange = new Color32(242, 140, 40, 255);
        static readonly Color Red = new Color32(224, 60, 49, 255);
        static readonly Color Green = new Color32(90, 164, 60, 255);
        static readonly Color Yellow = new Color32(255, 210, 63, 255);
        static readonly Color Dark = new Color(0.12f, 0.09f, 0.06f, 0.85f);
        static readonly Color Disabled = new Color(0.45f, 0.4f, 0.35f, 1f);
        static readonly Color StarOff = new Color(0.25f, 0.22f, 0.2f, 0.6f);

        const float ToastTime = 1.3f;
        const float RagePopupTime = 1.7f;

        Font font;
        Sprite roundSprite;
        Sprite circleSprite;

        RectTransform safeArea;
        CanvasGroup hudGroup;
        RectTransform frame;
        RectTransform frameBack;
        RectTransform canvasRoot;
        RectTransform pillarLeft;
        RectTransform pillarRight;
        CanvasScaler canvasScaler;
        Rect appliedSafeArea;
        Vector2Int appliedScreen;

        // 위쪽
        Text timeText;
        RectTransform barRect;
        RectTransform farmerMarker;
        RectTransform gooseMarker;
        // 빠르게 움직이는 쪽 아이콘 뒤에 붙는 흰 속도선 3개
        RectTransform farmerLines;
        RectTransform gooseLines;
        readonly Image[] farmerLineImages = new Image[3];
        readonly Image[] gooseLineImages = new Image[3];
        float lastDistance;
        float distanceRate; // 거리 변화 속도(m/s). +면 거위가 멀어지는 중
        // 거위가 가속할 때 머리 위에서 차례로 반짝이는 파란 화살표
        readonly Text[] boostChevrons = new Text[3];
        // 거위 머리 위 상태 표시: 투망(아래를 가리키는 파란 화살표), 확성기(빙글빙글 별), 옥수수(하트)
        readonly Text[] slowChevrons = new Text[2];
        readonly Image[] stunStars = new Image[3];
        readonly Image[] heartImages = new Image[3];
        float heartsUntil = -99f;
        // 따라잡았을 때 거위 둘레에서 반짝이는 표시 ("이 레인으로 와서 잡아라")
        RectTransform catchArrow;

        // 상황 그림: 원래 뜨던 자리(왼쪽 위 = 농부, 오른쪽 위 = 거위)에 스티커처럼 척 붙었다가 떨어진다.
        // 연달아 뜨면 앞의 것은 사라지고 가장 최근 것만 보인다.
        const int StickerMax = 5;
        const float StickerLife = 2.1f;
        const float StickerPeel = 0.5f;
        readonly Image[] farmerStickers = new Image[StickerMax];
        readonly Image[] gooseStickers = new Image[StickerMax];
        readonly float[] farmerStickerAt = new float[StickerMax];
        readonly float[] gooseStickerAt = new float[StickerMax];
        readonly Vector3[] farmerStickerPose = new Vector3[StickerMax]; // x, y = 어긋남, z = 기울기
        readonly Vector3[] gooseStickerPose = new Vector3[StickerMax];
        int farmerStickerNext;
        int gooseStickerNext;
        static readonly Vector2 FarmerStickerHome = new Vector2(164f, -490f);
        static readonly Vector2 GooseStickerHome = new Vector2(-164f, -490f);
        const float HeartsTime = 1.6f;
        static readonly Color BoostBlue = new Color32(70, 165, 255, 255);

        // 거위 머리 위에 붙어 다니는 가속 게이지 (모래시계 + 막대)
        RectTransform gooseGauge;
        RectTransform streakFill;
        Image streakFillImage;
        static readonly Color GaugeGreen = new Color32(88, 214, 72, 255);
        const float GaugeWorldHeight = 2.75f; // 거위 발에서 이만큼 위(m)
        const float GaugeLaneRatio = 0.55f;   // 게이지 길이 = 레인 한 칸 너비의 이만큼

        // 아이템
        readonly Image[] slotImages = new Image[3];
        readonly Image[] slotIcons = new Image[3];
        readonly Image[] slotCooldowns = new Image[3];
        readonly Image[] slotStatus = new Image[3]; // 쿨타임 중 = 모래시계, 다 떨어짐 = X
        readonly Image[] slotBadges = new Image[3];
        readonly Text[] slotCounts = new Text[3];
        readonly RectTransform[] slotRects = new RectTransform[3];
        readonly float[] slotPunch = new float[3];

        // 알림
        RectTransform toastRect;
        readonly Image[] toastIcons = new Image[3];
        Text toastText;
        float toastUntil;
        float toastShownAt;

        // 화난 농부
        RectTransform ragePopup;
        CanvasGroup rageGroup;
        float rageShownAt = -99f;
        Image farmerPortrait;
        Image farmerPopupBack;
        GameObject farmerBubble;
        Text farmerBubbleText;
        string curseText = "#$@#!!";

        // 거위 반응 (오른쪽 위): 놀람 + 느낌표 / 군침
        RectTransform reactPopup;
        CanvasGroup reactGroup;
        Image reactFace;
        Text reactMark;
        float reactShownAt = -99f;
        const float ReactPopupTime = 1.5f;

        // 시작 / 결과
        // 농부가 부딪혔을 때 빨간 화면
        Image hitFlash;
        float hitFlashAt = -99f;
        const float HitFlashTime = 0.6f;

        // 설정창 / 돌아오기 카운트다운
        GameObject settingsButton;
        GameObject countdownPanel;
        Text countdownText;
        int countdownShown = -1;
        float countdownPunch;

        GameObject resultPanel;
        // 놓쳤을 때 화면 가득 띄우는 그림
        RectTransform resultPictureRect;
        Image resultPicture;
        AspectRatioFitter resultPictureFit;
        Image resultDim;
        Image resultShadeImage;
        RectTransform resultPopup;
        bool resultOverPicture;
        Text resultDistance;
        bool resultUnitIsPicture;
        RectTransform resultRestart;
        RectTransform resultHome;
        float resultShownAt;
        Image resultIconA;
        Image resultIconB;
        Image resultMark;
        Text resultTime;

        void Awake()
        {
            if (art) HonkIcons.SetArt(art);
            font = art && art.numberFont ? art.numberFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
                game.OnCue += ShowCue;
            }
            if (items)
            {
                items.OnChanged += RefreshItems;
                items.OnMegaphoneUsed += ShowRage;
            }
        }

        void OnDisable()
        {
            if (game)
            {
                game.OnStateChanged -= HandleState;
                game.OnCue -= ShowCue;
            }
            if (items)
            {
                items.OnChanged -= RefreshItems;
                items.OnMegaphoneUsed -= ShowRage;
            }
        }

        // ---------------------------------------------------------------- 매 프레임

        void Update()
        {
            if (safeArea && (Screen.safeArea != appliedSafeArea || Screen.width != appliedScreen.x || Screen.height != appliedScreen.y)) ApplySafeArea();
            UpdateMenu();
            if (!game || !config) return;

            float dt = Time.deltaTime;
            float now = Time.time;
            float d = game.Distance;

            // 거리 표시 (실제 값): 가운데에서 양쪽으로 같은 만큼 벌어진다
            float half = Mathf.Clamp01(d / config.escapeDistance) * 0.5f;
            farmerMarker.anchorMin = farmerMarker.anchorMax = new Vector2(0.5f - half, 0.5f);
            gooseMarker.anchorMin = gooseMarker.anchorMax = new Vector2(0.5f + half, 0.5f);
            // 거의 잡을 만큼 가까우면 농부 아이콘이 두근거린다
            bool danger = game.IsPlaying && d <= config.dangerDistance;
            farmerMarker.localScale = Vector3.one * (danger ? 1f + Mathf.Abs(Mathf.Sin(now * 9f)) * 0.18f : 1f);

            // 달리는 느낌: 두 아이콘이 좌우로 흔들흔들
            float sway = game.IsPlaying ? 10f : 0f;
            farmerMarker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 9f) * sway);
            gooseMarker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 11f + 1.3f) * sway);

            // 속도선: 거리가 벌어지는 중이면 거위 뒤에, 좁혀지는 중이면 농부 뒤에
            if (game.IsPlaying && dt > 0f)
                distanceRate = Mathf.Lerp(distanceRate, (d - lastDistance) / dt, 1f - Mathf.Exp(-6f * dt));
            else if (!game.IsPlaying && !game.IsPaused)
                distanceRate = 0f;
            lastDistance = d;
            AnimateSpeedLines(gooseLines, gooseLineImages, 0.5f + half, Mathf.Clamp01((distanceRate - 1f) / 4f), now);
            AnimateSpeedLines(farmerLines, farmerLineImages, 0.5f - half, Mathf.Clamp01((-distanceRate - 1f) / 4f), now);

            UpdateGooseGauge(now);
            UpdateResult();
            timeText.text = FormatTime(game.Elapsed);

            if (items)
            {
                for (int i = 0; i < slotCooldowns.Length; i++)
                {
                    float wait = items.Cooldown01((ItemType)i);
                    slotCooldowns[i].fillAmount = wait;
                    // 칸 위 표시: 하나도 없으면 X, 쿨타임 중이면 모래시계(까딱까딱)
                    bool empty = items.GetCharges((ItemType)i) <= 0;
                    bool waiting = !empty && wait > 0.01f;
                    var status = slotStatus[i];
                    if (status.gameObject.activeSelf != (empty || waiting)) status.gameObject.SetActive(empty || waiting);
                    if (empty || waiting)
                    {
                        var statusSprite = HonkIcons.Get(empty ? IconId.Cross : IconId.Hourglass);
                        if (status.sprite != statusSprite) status.sprite = statusSprite;
                        status.rectTransform.localRotation = waiting ? Quaternion.Euler(0f, 0f, Mathf.Sin(now * 6f) * 12f) : Quaternion.identity;
                    }
                    slotPunch[i] = Mathf.MoveTowards(slotPunch[i], 0f, dt * 5f);
                    slotRects[i].localScale = Vector3.one * (1f + slotPunch[i] * 0.15f);
                }
            }

            UpdateStickers(farmerStickers, farmerStickerAt, farmerStickerPose, FarmerStickerHome, now, -1f);
            UpdateStickers(gooseStickers, gooseStickerAt, gooseStickerPose, GooseStickerHome, now, 1f);
            UpdateToast(now);
            UpdateRage(now);
            UpdateReaction(now);
            UpdateHitFlash(now);
            UpdateCountdown();

        }

        /// <summary>
        /// 거위 머리 위 가속 게이지. 방해를 안 당하는 동안 차오르고(다 차면 확률로 가속),
        /// 가속 중에는 번개 아이콘으로 바뀌어 빨갛게 깜빡이며 줄어든다. 3D 거위의 화면 위치를 따라다닌다.
        /// </summary>
        void UpdateGooseGauge(float now)
        {
            // 놓쳤을 때 연출 중에는 조작 UI를 감춘다 (3D 장면만 보이게)
            if (hudGroup) hudGroup.alpha = game.IsEnding ? Mathf.MoveTowards(hudGroup.alpha, 0f, Time.unscaledDeltaTime * 5f) : 1f;
            bool show = game.goose && (game.IsPlaying || game.IsPaused) && !game.IsEnding;
            var cam = show ? Camera.main : null;
            Vector3 screen = Vector3.zero;
            if (cam) screen = cam.WorldToScreenPoint(game.goose.transform.position + Vector3.up * GaugeWorldHeight);
            if (!cam || screen.z <= 0f) show = false;

            if (gooseGauge.gameObject.activeSelf != show) gooseGauge.gameObject.SetActive(show);
            if (!show) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(frameBack, screen, null, out Vector2 local))
            {
                // 화면 밖으로 나가거나 위쪽 거리 막대를 가리지 않게
                Rect area = frameBack.rect;
                local.x = Mathf.Clamp(local.x, area.xMin + 130f, area.xMax - 130f);
                local.y = Mathf.Min(local.y, area.yMax - 300f);
                gooseGauge.anchoredPosition = local;
            }
            // 멀어지면 조금 작게
            float gaugeScale = Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(8f, 55f, game.Distance));
            gooseGauge.localScale = Vector3.one * gaugeScale;
            // 게이지 길이: 화면에 보이는 레인 한 칸 너비보다 짧게 (GaugeLaneRatio배)
            float barWidth = 60f;
            Vector3 laneEdge = cam.WorldToScreenPoint(game.goose.transform.position + Vector3.up * GaugeWorldHeight + Vector3.right * config.laneWidth);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(frameBack, laneEdge, null, out Vector2 edgeLocal)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(frameBack, screen, null, out Vector2 centerLocal))
                barWidth = Mathf.Clamp(Mathf.Abs(edgeLocal.x - centerLocal.x) * GaugeLaneRatio, 22f, 90f);
            gooseGauge.sizeDelta = new Vector2(barWidth / gaugeScale, 12f);

            // 가속 표시: 게이지 가속이거나, 장애물을 넘고 잠깐 빨라진 동안
            bool boosting = game.Boosting || game.goose.IsHopBoosting;
            float gauge = game.BoostGauge;
            streakFill.anchorMax = new Vector2(gauge, 1f);
            // 가속 중: 파란 화살표가 아래에서 위로 차례로 반짝
            int lit = Mathf.FloorToInt(Mathf.Repeat(now * 7f, boostChevrons.Length + 1f));
            for (int i = 0; i < boostChevrons.Length; i++)
            {
                var chevron = boostChevrons[i];
                // 쌓인 가속 단계만큼 화살표가 켜진다 (장애물을 넘고 잠깐 빨라진 동안은 모두)
                bool on = game.goose.IsHopBoosting || i < Mathf.CeilToInt(game.BoostLevel * boostChevrons.Length / (float)game.BoostMaxLevel);
                if (chevron.gameObject.activeSelf != on) chevron.gameObject.SetActive(on);
                if (!on) continue;
                bool bright = i == lit;
                SetAlpha(chevron, bright ? 1f : 0.3f);
                chevron.rectTransform.localScale = Vector3.one * (bright ? 1.25f : 1f);
            }

            UpdateGooseStatus(now);

            // 늘 초록. 가속 중에는 밝은 연두색으로 깜빡인다
            streakFillImage.color = boosting
                ? Color.Lerp(GaugeGreen, new Color32(215, 255, 150, 255), Mathf.PingPong(now * 6f, 1f))
                : GaugeGreen;
        }

        // ---------------------------------------------------------------- 스티커

        void BuildStickers()
        {
            var left = NewRect("FarmerStickers", safeArea);
            Place(left, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var right = NewRect("GooseStickers", safeArea);
            Place(right, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < StickerMax; i++)
            {
                var f = NewRect("Sticker" + i, left);
                Place(f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FarmerStickerHome, new Vector2(290f, 290f));
                farmerStickers[i] = AddIcon(f, IconId.Farmer);
                f.gameObject.SetActive(false);

                var g = NewRect("Sticker" + i, right);
                Place(g, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), GooseStickerHome, new Vector2(280f, 280f));
                gooseStickers[i] = AddIcon(g, IconId.Goose);
                g.gameObject.SetActive(false);
            }
        }

        /// <summary>새 스티커를 원래 자리에 붙인다. 이미 붙어 있는 것 위에 조금 어긋나게 겹친다.</summary>
        static void PushSticker(Image[] slots, float[] bornAt, Vector3[] pose, ref int next, Sprite sprite)
        {
            // 가장 최근 것만 보인다: 붙어 있던 것은 바로 치운다 (겹쳐 쌓지 않음)
            for (int k = 0; k < slots.Length; k++) slots[k].gameObject.SetActive(false);
            int i = next;
            next = (next + 1) % StickerMax;
            slots[i].sprite = sprite;
            bornAt[i] = Time.time;
            pose[i] = new Vector3(0f, 0f, Random.Range(-9f, 9f)); // 제자리, 기울기만 조금씩 다르게
            slots[i].transform.SetAsLastSibling(); // 새것이 맨 위
            slots[i].gameObject.SetActive(true);
        }

        void ClearStickers()
        {
            for (int i = 0; i < StickerMax; i++)
            {
                farmerStickers[i].gameObject.SetActive(false);
                gooseStickers[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 척 붙고(크게 날아와 눌림) → 얄밉게 까딱까딱 → 한쪽 귀퉁이부터 떨어지며 아래로 사라진다.
        /// outward: 떨어질 때 쏠리는 방향 (-1 = 왼쪽, 1 = 오른쪽)
        /// </summary>
        static void UpdateStickers(Image[] slots, float[] bornAt, Vector3[] pose, Vector2 home, float now, float outward)
        {
            for (int i = 0; i < StickerMax; i++)
            {
                if (!slots[i].gameObject.activeSelf) continue;
                float age = now - bornAt[i];
                if (age >= StickerLife)
                {
                    slots[i].gameObject.SetActive(false);
                    continue;
                }
                var rt = slots[i].rectTransform;
                Vector2 pos = home + new Vector2(pose[i].x, pose[i].y);
                float rot = pose[i].z + Mathf.Sin(age * 10f) * 10f;
                float scale, alpha = 1f;
                if (age < 0.12f) scale = Mathf.Lerp(1.9f, 0.9f, age / 0.12f);            // 날아와서 척
                else if (age < 0.24f) scale = Mathf.Lerp(0.9f, 1f, (age - 0.12f) / 0.12f); // 눌렸다 펴짐
                else scale = 1f;

                float peel = Mathf.InverseLerp(StickerLife - StickerPeel, StickerLife, age);
                if (peel > 0f)
                {
                    // 떨어짐: 기울며 아래로
                    rot += outward * peel * 70f;
                    pos += new Vector2(outward * peel * 60f, -peel * peel * 320f);
                    alpha = 1f - peel * peel;
                    scale *= 1f - peel * 0.15f;
                }
                rt.anchoredPosition = pos;
                rt.localRotation = Quaternion.Euler(0f, 0f, rot);
                rt.localScale = Vector3.one * scale;
                SetAlpha(slots[i], alpha);
            }
        }

        /// <summary>3D 거위 머리 위 상태 표시 (게이지를 따라다닌다).</summary>
        void UpdateGooseStatus(float now)
        {
            var goose = game.goose;

            // 투망에 걸림: 아래를 가리키는 파란 화살표 2개가 번갈아 깜빡 (느려짐)
            bool slowed = goose.IsSlowed;
            int slowLit = Mathf.FloorToInt(Mathf.Repeat(now * 5f, slowChevrons.Length));
            for (int i = 0; i < slowChevrons.Length; i++)
            {
                var chevron = slowChevrons[i];
                if (chevron.gameObject.activeSelf != slowed) chevron.gameObject.SetActive(slowed);
                if (slowed) SetAlpha(chevron, i == slowLit ? 1f : 0.3f);
            }

            // 확성기에 놀라 기절: 별 3개가 머리 위에서 원을 그리며 돈다
            bool stunned = goose.IsStunned;
            for (int i = 0; i < stunStars.Length; i++)
            {
                var star = stunStars[i];
                if (star.gameObject.activeSelf != stunned) star.gameObject.SetActive(stunned);
                if (!stunned) continue;
                float angle = now * 6f + i * Mathf.PI * 2f / stunStars.Length;
                float depth = Mathf.Sin(angle); // +면 뒤쪽
                star.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle) * 62f, 44f + depth * 16f);
                star.rectTransform.localScale = Vector3.one * (1f - depth * 0.25f);
                SetAlpha(star, depth > 0f ? 0.65f : 1f);
            }

            // 따라잡았다: 큰 화살표가 거위를 콕콕 가리킨다 (테두리 빛은 GooseGlow가 3D 모델에 직접 그림)
            bool ready = game.CatchReady;
            if (catchArrow.gameObject.activeSelf != ready) catchArrow.gameObject.SetActive(ready);
            if (ready)
            {
                float bounce = Mathf.Abs(Mathf.Sin(now * 8f));
                catchArrow.anchoredPosition = new Vector2(0f, 40f + bounce * 34f);
                catchArrow.localScale = Vector3.one * (1f + (1f - bounce) * 0.18f);
            }

            // 옥수수를 먹음: 하트가 퐁퐁 떠오른다
            if (goose.IsEating) heartsUntil = now + HeartsTime * 0.7f;
            bool hearts = now < heartsUntil;
            for (int i = 0; i < heartImages.Length; i++)
            {
                var heart = heartImages[i];
                if (heart.gameObject.activeSelf != hearts) heart.gameObject.SetActive(hearts);
                if (!hearts) continue;
                float phase = Mathf.Repeat(now * 1.5f + i / 3f, 1f);
                heart.rectTransform.anchoredPosition = new Vector2((i - 1) * 42f + Mathf.Sin((phase + i) * 6f) * 8f, 26f + phase * 90f);
                heart.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.1f, Mathf.Clamp01(phase * 3f));
                SetAlpha(heart, Mathf.Clamp01((1f - phase) * 2f));
            }
        }

        /// <summary>아이콘 왼쪽(뒤쪽)에서 흰 선 3개가 뒤로 흘러가며 사라진다. strength 0이면 안 보임.</summary>
        void AnimateSpeedLines(RectTransform holder, Image[] lines, float anchorX, float strength, float now)
        {
            bool on = strength > 0.02f;
            if (holder.gameObject.activeSelf != on) holder.gameObject.SetActive(on);
            if (!on) return;
            holder.anchorMin = holder.anchorMax = new Vector2(anchorX, 0.5f);
            for (int i = 0; i < lines.Length; i++)
            {
                float phase = Mathf.Repeat(now * 3.2f + i * 0.37f, 1f);
                var rt = lines[i].rectTransform;
                rt.anchoredPosition = new Vector2(-58f - phase * 46f, (i - 1) * 24f);
                rt.sizeDelta = new Vector2(Mathf.Lerp(46f, 18f, phase), 6f);
                SetAlpha(lines[i], strength * (1f - phase));
            }
        }

        void UpdateToast(float now)
        {
            if (!toastRect.gameObject.activeSelf) return;
            float left = toastUntil - now;
            if (left <= 0f)
            {
                toastRect.gameObject.SetActive(false);
                return;
            }
            float age = now - toastShownAt;
            float pop = age < 0.12f ? Mathf.Lerp(0.6f, 1.15f, age / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((age - 0.12f) / 0.1f));
            toastRect.localScale = Vector3.one * pop;
            float alpha = Mathf.Clamp01(left / 0.3f);
            foreach (var icon in toastIcons) SetAlpha(icon, alpha);
            SetAlpha(toastText, alpha);
        }

        void UpdateCountdown()
        {
            if (!countdownPanel.activeSelf) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(game.ResumeRemaining));
            if (n != countdownShown)
            {
                countdownShown = n;
                countdownText.text = n.ToString();
                countdownPunch = 1f;
            }
            // 게임이 멈춰 있으므로 실제 시간 기준으로 움직인다
            countdownPunch = Mathf.MoveTowards(countdownPunch, 0f, Time.unscaledDeltaTime * 3f);
            countdownText.rectTransform.localScale = Vector3.one * (1f + countdownPunch * 0.5f);
            var c = countdownText.color;
            c.a = 0.4f + 0.6f * Mathf.Clamp01(countdownPunch * 2f + 0.3f);
            countdownText.color = c;
        }

        void UpdateHitFlash(float now)
        {
            float age = now - hitFlashAt;
            bool on = age >= 0f && age < HitFlashTime;
            if (hitFlash.enabled != on) hitFlash.enabled = on;
            if (!on) return;
            // 확 켜졌다가 서서히 사라짐
            float k = age < 0.06f ? age / 0.06f : 1f - (age - 0.06f) / (HitFlashTime - 0.06f);
            hitFlash.color = new Color(0.9f, 0.05f, 0.05f, 0.75f * Mathf.Clamp01(k));
        }

        void UpdateRage(float now)
        {
            float age = now - rageShownAt;
            bool visible = age >= 0f && age < RagePopupTime;
            if (ragePopup.gameObject.activeSelf != visible) ragePopup.gameObject.SetActive(visible);
            if (!visible) return;

            float pop = age < 0.15f ? Mathf.Lerp(0.3f, 1.2f, age / 0.15f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((age - 0.15f) / 0.15f));
            ragePopup.localScale = Vector3.one * pop;
            // 얄밉게 좌우로 까딱까딱
            ragePopup.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 11f) * 11f);
            rageGroup.alpha = Mathf.Clamp01((RagePopupTime - age) / 0.3f);
        }

        // ---------------------------------------------------------------- 이벤트

        void ShowRage()
        {
            ShowFarmerPopup(IconId.AngryFarmer, curseText, new Color(1f, 0.9f, 0.75f, 0.92f));
        }

        /// <summary>왼쪽 위 농부 그림 팝업. bubble이 비어 있으면 말풍선 없이 그림만.</summary>
        void ShowFarmerPopup(IconId picture, string bubble, Color back)
        {
            farmerPortrait.sprite = HonkIcons.Get(picture);
            PushSticker(farmerStickers, farmerStickerAt, farmerStickerPose, ref farmerStickerNext, farmerPortrait.sprite);
            farmerPopupBack.color = back;
            bool hasBubble = !string.IsNullOrEmpty(bubble);
            farmerBubble.SetActive(hasBubble);
            if (hasBubble) farmerBubbleText.text = bubble;
            rageShownAt = Time.time;
        }

        void HandleState(GameState state)
        {
            ShowMenu(state == GameState.Ready);
            resultPanel.SetActive(state == GameState.Caught || state == GameState.Escaped);
            settingsButton.SetActive(state == GameState.Playing);
            RefreshSettingsPanel();
            countdownPanel.SetActive(state == GameState.Resuming);
            countdownShown = -1;
            if (state == GameState.Paused || state == GameState.Resuming) return;
            toastRect.gameObject.SetActive(false);
            if (state == GameState.Ready) ClearStickers();
            rageShownAt = -99f;
            reactShownAt = -99f;

            if (state == GameState.Caught || state == GameState.Escaped)
                LayoutResult(state);

            if (state == GameState.Caught)
            {
                resultIconA.sprite = HonkIcons.Get(IconId.Farmer);
                resultIconB.sprite = HonkIcons.Get(IconId.Goose);
                resultMark.sprite = HonkIcons.Get(IconId.Check);
            }
            else if (state == GameState.Escaped)
            {
                resultIconA.sprite = HonkIcons.Get(IconId.Farmer);
                resultIconB.sprite = HonkIcons.Get(IconId.Goose);
                resultMark.sprite = HonkIcons.Get(IconId.Cross);
            }
            resultTime.text = FormatTime(game.Elapsed);
            resultDistance.text = Mathf.RoundToInt(game.RunDistance) + (resultUnitIsPicture ? "" : "m");
            RefreshItems();
        }

        void RefreshItems()
        {
            if (!items) return;
            for (int i = 0; i < slotImages.Length; i++)
            {
                int count = items.GetCharges((ItemType)i);
                slotCounts[i].text = count.ToString();
                slotBadges[i].color = count > 0 ? Red : Disabled;
                slotIcons[i].color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                slotImages[i].color = i == items.Selected ? Orange : Dark;
            }
        }

        void ShowCue(HudCue cue)
        {
            var item = HonkIcons.For(cue.item);
            switch (cue.type)
            {
                case CueType.RunStart: SetToast("!!", IconId.Goose); break;
                case CueType.Pickup:
                    SetToast("+" + cue.value, item);
                    slotPunch[(int)cue.item] = 1f;
                    break;
                case CueType.ItemFull: SetToast(cue.value + "/" + config.maxCharges, item); break;
                case CueType.ItemEmpty: SetToast("0", item, IconId.Cross); break;
                case CueType.ItemNotReady: SetToast("", item, IconId.Hourglass); break;
                case CueType.NetHit: ShowReaction(IconId.GooseNetted, ""); break;
                case CueType.NetMiss: ShowReaction(IconId.GooseMock, ""); break;
                case CueType.MegaphoneHit: ShowReaction(IconId.GooseSurprised, "!"); break;
                case CueType.CornThrown: ShowReaction(IconId.GooseDrool, ""); break;
                case CueType.CornLure: break;
                case CueType.FarmerStumble:
                    ShowFarmerPopup(IconId.FarmerDizzy, "", new Color(1f, 0.85f, 0.8f, 0.92f));
                    hitFlashAt = Time.time;
                    Vibrate();
                    break;
                case CueType.FarmerMud:
                    ShowFarmerPopup(IconId.FarmerMud, "!?", new Color(0.93f, 0.85f, 0.72f, 0.92f));
                    break;
                case CueType.FarmerFeathers:
                    ShowFarmerPopup(IconId.FarmerFeathers, "", new Color(0.85f, 0.92f, 1f, 0.92f));
                    break;
                case CueType.GooseCrash: SetToast("", IconId.Goose, IconId.Star); break;
                case CueType.FeatherDrop: ShowReaction(IconId.GooseFeatherDrop, ""); break;
                case CueType.GooseBoost: ShowReaction(IconId.GooseBoost, "\u00BB"); break;
            }
        }

        void SetToast(string symbols, params IconId[] icons)
        {
            for (int i = 0; i < toastIcons.Length; i++)
            {
                bool on = i < icons.Length;
                toastIcons[i].gameObject.SetActive(on);
                if (on) toastIcons[i].sprite = HonkIcons.Get(icons[i]);
            }
            toastText.text = symbols;
            toastText.gameObject.SetActive(!string.IsNullOrEmpty(symbols));
            toastRect.gameObject.SetActive(true);
            toastShownAt = Time.time;
            toastUntil = Time.time + ToastTime;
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

            canvasScaler = scaler;
            canvasRoot = root;
            // frame: 세로 9:16 화면 영역 (가로로 넓은 화면에서는 가운데만 쓰고 양옆은 검은 띠)
            frameBack = NewRect("PortraitBack", root); // HUD 아래 (빨간 화면 효과)
            Stretch(frameBack);
            safeArea = NewRect("SafeArea", root);
            Stretch(safeArea);
            hudGroup = safeArea.gameObject.AddComponent<CanvasGroup>();
            frame = NewRect("PortraitFrame", root);   // HUD 위 (메인 화면, 설정창, 결과)
            Stretch(frame);
            BuildPillarbox(root);
            ApplySafeArea();

            BuildTop();
            BuildItems();
            BuildToast();
            BuildStickers();
            BuildRagePopup();
            BuildReactionPopup();
            BuildHitFlash(frameBack);
            BuildGooseGauge(frameBack);
            BuildResultPanel(frame);
            BuildGearButton();
            BuildMainMenu(frame);
            BuildWardrobe(frame);
            BuildComic(frame);
            BuildLoading(frame);
            BuildSettingsWindow(frame);
            BuildCountdown(frame);
            pillarLeft.transform.SetAsLastSibling();
            pillarRight.transform.SetAsLastSibling();
            ApplySafeArea(); // 메인 화면까지 만든 뒤 한 번 더 (안전 영역 반영)
            LoadSettings();
        }

        void BuildTop()
        {
            timeText = NewText(safeArea, "Time", "00:00", 40, Cream, TextAnchor.MiddleCenter);
            Place(timeText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(400f, 56f));

            // 거리 표시: 가운데를 기준으로 농부는 왼쪽, 거위는 오른쪽. 둘 사이 간격이 실제 거리다 (잡으면 가운데서 만난다)
            barRect = NewRect("DistanceTrack", safeArea);
            barRect.anchorMin = new Vector2(0.17f, 1f);
            barRect.anchorMax = new Vector2(0.83f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = new Vector2(0f, -128f);
            barRect.sizeDelta = new Vector2(0f, 12f);
            AddImage(barRect, new Color(0f, 0f, 0f, 0.35f), roundSprite, true).raycastTarget = false;

            // 흰 눈금: 가운데가 가장 길고, 양쪽으로 6칸씩 (한 칸 = 거리 10m)
            const int ticksPerSide = 6;
            for (int i = -ticksPerSide; i <= ticksPerSide; i++)
            {
                bool middle = i == 0;
                bool big = i % 2 == 0;
                var tick = NewRect("Tick" + (i + ticksPerSide), barRect);
                Place(tick, new Vector2(0.5f + i / (ticksPerSide * 2f), 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(middle ? 8f : 5f, middle ? 40f : big ? 28f : 18f));
                AddImage(tick, new Color(1f, 1f, 1f, middle ? 0.9f : 0.65f), null, false).raycastTarget = false;
            }

            gooseLines = BuildSpeedLines("GooseLines", gooseLineImages);
            farmerLines = BuildSpeedLines("FarmerLines", farmerLineImages);

            gooseMarker = NewRect("GooseMarker", barRect);
            gooseMarker.pivot = new Vector2(0.5f, 0.5f);
            gooseMarker.sizeDelta = new Vector2(100f, 100f);
            gooseMarker.anchoredPosition = Vector2.zero;
            AddIcon(gooseMarker, IconId.Goose);

            farmerMarker = NewRect("FarmerMarker", barRect);
            farmerMarker.pivot = new Vector2(0.5f, 0.5f);
            farmerMarker.sizeDelta = new Vector2(100f, 100f);
            farmerMarker.anchoredPosition = Vector2.zero;
            AddIcon(farmerMarker, IconId.Farmer);
        }

        RectTransform BuildSpeedLines(string name, Image[] lines)
        {
            var holder = NewRect(name, barRect);
            Place(holder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = NewRect("Line" + i, holder);
                Place(line, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(40f, 6f));
                lines[i] = AddImage(line, Color.white, roundSprite, true);
                lines[i].raycastTarget = false;
            }
            holder.gameObject.SetActive(false);
            return holder;
        }

        /// <summary>거위 머리 위 가속 게이지 (위치는 UpdateGooseGauge가 매 프레임 거위에 맞춘다)</summary>
        void BuildGooseGauge(RectTransform parent)
        {
            gooseGauge = NewRect("GooseGauge", parent);
            // 체력바 모양: 어두운 테두리 안에 초록 막대 (아이콘 없음)
            // 눈에 거슬리지 않게 얇고 짧게
            Place(gooseGauge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(120f, 16f));
            AddImage(gooseGauge, new Color32(24, 92, 30, 215), roundSprite, true).raycastTarget = false; // 빈 부분도 어두운 초록

            var bar = NewRect("Bar", gooseGauge);
            Stretch(bar);
            bar.offsetMin = new Vector2(3f, 3f);
            bar.offsetMax = new Vector2(-3f, -3f);
            AddImage(bar, new Color(0.25f, 0.08f, 0.06f, 0.9f), roundSprite, true).raycastTarget = false;
            streakFill = NewRect("Fill", bar);
            streakFill.anchorMin = Vector2.zero;
            streakFill.anchorMax = new Vector2(0f, 1f);
            streakFill.offsetMin = Vector2.zero;
            streakFill.offsetMax = Vector2.zero;
            streakFillImage = AddImage(streakFill, GaugeGreen, roundSprite, true);
            streakFillImage.raycastTarget = false;

            // 가속 표시: 게이지 위에 앞쪽(화면 위)을 가리키는 파란 화살표 3개. 아래에서 위로 차례로 반짝인다
            for (int i = 0; i < boostChevrons.Length; i++)
            {
                var chevron = NewText(gooseGauge, "Boost" + i, ">", 64, BoostBlue, TextAnchor.MiddleCenter);
                chevron.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(chevron.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f + i * 26f), new Vector2(60f, 60f));
                chevron.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                chevron.gameObject.SetActive(false);
                boostChevrons[i] = chevron;
            }

            // 투망: 아래를 가리키는 파란 화살표
            for (int i = 0; i < slowChevrons.Length; i++)
            {
                var chevron = NewText(gooseGauge, "Slow" + i, ">", 64, BoostBlue, TextAnchor.MiddleCenter);
                chevron.horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(chevron.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f - i * 26f), new Vector2(60f, 60f));
                chevron.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                chevron.gameObject.SetActive(false);
                slowChevrons[i] = chevron;
            }
            // 따라잡았을 때: 거위를 가리키는 큰 노란 화살표 (굵은 검정 테두리)
            if (art && art.catchArrow)
            {
                // 화살표 그림 (아래를 가리킴)
                catchArrow = NewRect("CatchArrow", gooseGauge);
                Place(catchArrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));
                var arrowImage = AddImage(catchArrow, Color.white, art.catchArrow, false);
                arrowImage.preserveAspect = true;
                arrowImage.raycastTarget = false;
            }
            else
            {
                var arrow = NewText(gooseGauge, "CatchArrow", ">", 190, Yellow, TextAnchor.MiddleCenter);
                arrow.fontStyle = FontStyle.Bold;
                arrow.horizontalOverflow = HorizontalWrapMode.Overflow;
                arrow.verticalOverflow = VerticalWrapMode.Overflow;
                var arrowEdge = arrow.GetComponent<Outline>();
                arrowEdge.effectColor = new Color(0.1f, 0.06f, 0f, 1f);
                arrowEdge.effectDistance = new Vector2(7f, -7f);
                catchArrow = arrow.rectTransform;
                Place(catchArrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
                catchArrow.localRotation = Quaternion.Euler(0f, 0f, -90f);
            }
            catchArrow.gameObject.SetActive(false);

            // 확성기: 별, 옥수수: 하트
            for (int i = 0; i < stunStars.Length; i++)
            {
                var star = NewRect("StunStar" + i, gooseGauge);
                Place(star, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
                stunStars[i] = AddIcon(star, IconId.Star);
                star.gameObject.SetActive(false);
            }
            for (int i = 0; i < heartImages.Length; i++)
            {
                var heart = NewRect("Heart" + i, gooseGauge);
                Place(heart, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
                heartImages[i] = AddIcon(heart, IconId.Heart);
                heart.gameObject.SetActive(false);
            }

            gooseGauge.gameObject.SetActive(false);
        }

        /// <summary>아래쪽 가운데 아이템 3칸. 칸마다 개수(빨간 동그라미)와 단축키(1, 2, 3)를 따로 보여 준다.
        /// 칸을 누르거나 1, 2, 3 키를 누르면 그 아이템을 바로 던진다.</summary>
        void BuildItems()
        {
            const float size = 190f, gap = 40f;
            for (int i = 0; i < slotImages.Length; i++)
            {
                int index = i;
                var slot = NewRect("Slot" + i, safeArea);
                Place(slot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((i - 1) * (size + gap), 60f), new Vector2(size, size));
                slotRects[i] = slot;
                slotImages[i] = AddImage(slot, Dark, circleSprite, false);
                var slotButton = slot.gameObject.AddComponent<Button>();
                slotButton.targetGraphic = slotImages[i];
                slotButton.onClick.AddListener(() => { if (items) items.SelectAndUse(index); });

                var icon = NewRect("Icon", slot);
                Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
                slotIcons[i] = AddIcon(icon, HonkIcons.For((ItemType)i));

                var cd = NewRect("Cooldown", slot);
                Stretch(cd);
                slotCooldowns[i] = AddImage(cd, new Color(0f, 0f, 0f, 0.55f), circleSprite, false);
                slotCooldowns[i].type = Image.Type.Filled;
                slotCooldowns[i].fillMethod = Image.FillMethod.Radial360;
                slotCooldowns[i].fillOrigin = (int)Image.Origin360.Top;
                slotCooldowns[i].fillClockwise = false;
                slotCooldowns[i].fillAmount = 0f;
                slotCooldowns[i].raycastTarget = false;

                var status = NewRect("Status", slot);
                Place(status, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
                slotStatus[i] = AddIcon(status, IconId.Cross);
                slotStatus[i].raycastTarget = false;
                status.gameObject.SetActive(false);

                // 개수: 오른쪽 위 빨간 동그라미
                var badge = NewRect("Count", slot);
                Place(badge, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -18f), new Vector2(76f, 76f));
                slotBadges[i] = AddImage(badge, Red, circleSprite, false);
                slotBadges[i].raycastTarget = false;
                slotCounts[i] = NewText(badge, "Number", "0", 46, Color.white, TextAnchor.MiddleCenter);

                // 단축키: 왼쪽 아래 키캡
                var key = NewRect("Key", slot);
                Place(key, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(18f, 18f), new Vector2(62f, 62f));
                var keyBack = AddImage(key, Cream, roundSprite, true);
                keyBack.raycastTarget = false;
                var keyText = NewText(key, "Label", (i + 1).ToString(), 40, new Color32(92, 44, 18, 255), TextAnchor.MiddleCenter);
                keyText.GetComponent<Outline>().enabled = false;
            }
        }

        void BuildToast()
        {
            toastRect = NewRect("Toast", safeArea);
            Place(toastRect, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 170f));
            var layout = toastRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 18f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            for (int i = 0; i < toastIcons.Length; i++)
            {
                var r = NewRect("Icon" + i, toastRect);
                r.sizeDelta = new Vector2(150f, 150f);
                toastIcons[i] = AddIcon(r, IconId.Goose);
            }
            toastText = NewText(toastRect, "Symbols", "", 96, Color.white, TextAnchor.MiddleCenter);
            toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            toastText.rectTransform.sizeDelta = new Vector2(220f, 150f);
            toastRect.gameObject.SetActive(false);
        }

        void ShowReaction(IconId face, string mark)
        {
            reactFace.sprite = HonkIcons.Get(face);
            PushSticker(gooseStickers, gooseStickerAt, gooseStickerPose, ref gooseStickerNext, reactFace.sprite);
            reactMark.text = mark;
            reactMark.gameObject.SetActive(!string.IsNullOrEmpty(mark));
            reactShownAt = Time.time;
        }

        void UpdateReaction(float now)
        {
            float age = now - reactShownAt;
            bool visible = age >= 0f && age < ReactPopupTime;
            if (reactPopup.gameObject.activeSelf != visible) reactPopup.gameObject.SetActive(visible);
            if (!visible) return;
            float pop = age < 0.15f ? Mathf.Lerp(0.3f, 1.2f, age / 0.15f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((age - 0.15f) / 0.15f));
            reactPopup.localScale = Vector3.one * pop;
            reactPopup.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 12f + 1f) * 12f);
            reactGroup.alpha = Mathf.Clamp01((ReactPopupTime - age) / 0.3f);
            // 느낌표는 따로 통통 튄다
            reactMark.rectTransform.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(age * 12f)) * 0.25f);
        }

        void BuildReactionPopup()
        {
            reactPopup = NewRect("GooseReaction", safeArea);
            Place(reactPopup, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -350f), new Vector2(380f, 290f));
            reactGroup = reactPopup.gameObject.AddComponent<CanvasGroup>();
            reactGroup.blocksRaycasts = false;
            reactGroup.interactable = false;

            var back = NewRect("Back", reactPopup);
            Place(back, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(280f, 280f));
            AddImage(back, new Color(0.75f, 0.9f, 1f, 0.92f), circleSprite, false).enabled = false; // 색 원 없앰
            var face = NewRect("Face", back);
            Place(face, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250f, 250f));
            reactFace = AddIcon(face, IconId.GooseSurprised);
            reactFace.enabled = false;

            reactMark = NewText(reactPopup, "Mark", "!", 190, new Color32(232, 60, 40, 255), TextAnchor.MiddleCenter);
            Place(reactMark.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(60f, -110f), new Vector2(120f, 220f));
            reactMark.horizontalOverflow = HorizontalWrapMode.Overflow;
            reactMark.GetComponent<Outline>().effectDistance = new Vector2(5f, -5f);

            reactPopup.gameObject.SetActive(false);
        }

        void BuildRagePopup()
        {
            ragePopup = NewRect("AngryFarmer", safeArea);
            Place(ragePopup, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -350f), new Vector2(560f, 300f));
            rageGroup = ragePopup.gameObject.AddComponent<CanvasGroup>();
            rageGroup.blocksRaycasts = false;
            rageGroup.interactable = false;

            var back = NewRect("Back", ragePopup);
            Place(back, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(280f, 280f));
            farmerPopupBack = AddImage(back, new Color(1f, 0.9f, 0.75f, 0.92f), circleSprite, false);
            var portrait = NewRect("Portrait", back);
            Place(portrait, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));
            farmerPortrait = AddIcon(portrait, IconId.AngryFarmer);
            // 그림은 스티커가 대신 보여 준다. 여기서는 말풍선만 쓴다 (뒤의 색 원도 없앰)
            farmerPortrait.enabled = false;
            farmerPopupBack.enabled = false;

            // 말풍선 (#$@#!!)
            var bubble = NewRect("Bubble", ragePopup);
            Place(bubble, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290f, -40f), new Vector2(260f, 120f));
            var tail = NewRect("Tail", bubble);
            Place(tail, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(4f, -10f), new Vector2(40f, 40f));
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
            AddImage(tail, Color.white, null, false);
            AddImage(bubble, Color.white, roundSprite, true);
            if (art && !string.IsNullOrEmpty(art.curseText)) curseText = art.curseText;
            farmerBubbleText = NewText(bubble, "Curse", curseText, 64, new Color32(200, 30, 30, 255), TextAnchor.MiddleCenter);
            farmerBubbleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            farmerBubbleText.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.25f);
            farmerBubble = bubble.gameObject;

            ragePopup.gameObject.SetActive(false);
        }

        void BuildResultPanel(RectTransform root)
        {
            var result = NewRect("ResultPanel", root);
            Stretch(result);
            // 뒤쪽 터치 막기 + 팝업이 뜰 때 반투명 검정으로 어두워진다
            resultDim = AddImage(result, new Color(0f, 0f, 0f, 0f), null, false);

            // 놓쳤을 때 / 잡았을 때: 그림을 화면 가득 (그림은 LayoutResult에서 고른다)
            if (art && (art.escapedPicture || art.caughtPicture))
            {
                resultPictureRect = NewRect("ResultPicture", result);
                Stretch(resultPictureRect);
                resultPicture = AddImage(resultPictureRect, Color.white, art.escapedPicture ? art.escapedPicture : art.caughtPicture, false);
                resultPicture.raycastTarget = false;
                resultPictureFit = resultPictureRect.gameObject.AddComponent<AspectRatioFitter>();
                resultPictureFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                resultPictureFit.aspectRatio = resultPicture.sprite.rect.width / resultPicture.sprite.rect.height;
                resultPictureRect.gameObject.SetActive(false);
            }

            // 그림(또는 3D 장면)을 잠깐 보여 준 뒤, 어두운 막 위로 뜨는 팝업 (설정창과 같은 나무 패널)
            var shade = NewRect("Shade", result);
            Stretch(shade);
            resultShadeImage = AddImage(shade, new Color(0f, 0f, 0f, 0f), null, false);
            resultShadeImage.raycastTarget = false;

            resultPopup = NewRect("Popup", result);
            Place(resultPopup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(800f, 760f));
            if (art && art.panelFrame)
                AddImage(resultPopup, Color.white, art.panelFrame, art.panelFrame.border != Vector4.zero).pixelsPerUnitMultiplier = PanelBorderScale;
            else
                AddImage(resultPopup, new Color32(250, 236, 205, 250), roundSprite, true);

            // 위: 농부 [✓/✗] 거위
            var a = NewRect("IconA", resultPopup);
            Place(a, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-190f, -170f), new Vector2(210f, 210f));
            resultIconA = AddIcon(a, IconId.Farmer);
            var b = NewRect("IconB", resultPopup);
            Place(b, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(190f, -170f), new Vector2(210f, 210f));
            resultIconB = AddIcon(b, IconId.Goose);
            var mark = NewRect("Mark", resultPopup);
            Place(mark, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(130f, 130f));
            resultMark = AddIcon(mark, IconId.Check);

            // 가운데: 시간, 달린 거리 (숫자)
            var ink = new Color32(92, 44, 18, 255);
            resultTime = ResultRow(resultPopup, "Time", -360f, IconId.Hourglass, ink);
            resultDistance = ResultRow(resultPopup, "Distance", -490f, IconId.ArrowUp, ink);
            resultUnitIsPicture = art && art.footprintIcon;
            if (resultUnitIsPicture)
            {
                // 단위(m) 대신 거위 발바닥: 숫자 오른쪽
                var foot = NewRect("Footprint", (RectTransform)resultDistance.transform.parent);
                Place(foot, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-84f, 0f), new Vector2(84f, 84f));
                var footImage = AddImage(foot, Color.white, art.footprintIcon, false);
                footImage.preserveAspect = true;
                footImage.raycastTarget = false;
                resultDistance.rectTransform.offsetMax = new Vector2(-120f, 0f);
            }

            // 아래: 다시 하기, 처음 화면
            resultRestart = RoundButton(resultPopup, new Vector2(0.5f, 0f), new Vector2(-130f, 60f), 200f, IconId.Restart, Green, () => { if (game) game.Restart(); });
            resultHome = RoundButton(resultPopup, new Vector2(0.5f, 0f), new Vector2(130f, 60f), 200f, IconId.Home, new Color32(58, 98, 168, 255), () => { if (game) game.ResetRun(); });

            resultPopup.gameObject.SetActive(false);
            resultPanel = result.gameObject;
            resultPanel.SetActive(false);
        }

        /// <summary>결과 팝업의 한 줄: [아이콘] 숫자</summary>
        Text ResultRow(RectTransform parent, string name, float y, IconId icon, Color ink)
        {
            var row = NewRect(name, parent);
            Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(560f, 116f));
            if (art && art.settingsRow)
                AddImage(row, Color.white, art.settingsRow, art.settingsRow.border != Vector4.zero).raycastTarget = false;
            else
                AddImage(row, new Color(0.55f, 0.33f, 0.12f, 0.14f), roundSprite, true).raycastTarget = false;
            var pic = NewRect("Icon", row);
            Place(pic, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(86f, 0f), new Vector2(92f, 92f));
            var picImage = AddIcon(pic, icon);
            if (!HonkIcons.HasCustom(icon)) picImage.color = ink; // 기본 흰 아이콘은 밝은 판 위에서 안 보여서
            var text = NewText(row, "Number", "", 68, ink, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.GetComponent<Outline>().enabled = false;
            text.rectTransform.offsetMin = new Vector2(120f, 0f);
            return text;
        }

        /// <summary>결과 화면 시작. 처음엔 그림(놓쳤을 때) 또는 3D 장면(잡았을 때)만 보이고, 팝업은 잠시 뒤에 뜬다.</summary>
        void LayoutResult(GameState state)
        {
            Sprite picture = !art ? null : state == GameState.Escaped ? art.escapedPicture : state == GameState.Caught ? art.caughtPicture : null;
            bool overPicture = resultPictureRect && picture;
            if (overPicture)
            {
                resultPicture.sprite = picture;
                resultPictureFit.aspectRatio = picture.rect.width / picture.rect.height;
            }
            if (resultPictureRect) resultPictureRect.gameObject.SetActive(overPicture);
            resultPopup.gameObject.SetActive(false);
            SetAlpha(resultShadeImage, 0f);
            resultShownAt = Time.unscaledTime;
            resultOverPicture = overPicture;
        }

        void UpdateResult()
        {
            if (!resultPanel || !resultPanel.activeSelf) return;
            float t = Time.unscaledTime - resultShownAt;
            if (resultPictureRect && resultPictureRect.gameObject.activeSelf)
            {
                float k = Mathf.Clamp01(t / 0.6f);
                float ease = 1f - (1f - k) * (1f - k);
                resultPictureRect.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, ease);
                SetAlpha(resultPicture, Mathf.Clamp01(k * 3f));
            }

            // 몇 초 뒤: 반투명 검정 막 + 팝업이 톡 튀어나옴
            float delay = config ? Mathf.Max(0f, resultOverPicture ? config.resultPopupDelay : config.resultPopupDelayCaught) : 2f;
            float p = Mathf.Clamp01((t - delay) / 0.35f);
            bool show = t >= delay;
            if (resultPopup.gameObject.activeSelf != show) resultPopup.gameObject.SetActive(show);
            SetAlpha(resultShadeImage, p * 0.6f);
            if (show) resultPopup.localScale = Vector3.one * Mathf.Max(0.001f, EaseOutBack(p));
        }


        /// <summary>아래쪽이 진하고 위로 갈수록 투명해지는 세로 그라데이션</summary>
        static Sprite MakeBottomShadeSprite()
        {
            const int h = 64;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[h];
            for (int y = 0; y < h; y++)
            {
                float a = Mathf.SmoothStep(0f, 1f, 1f - y / (h - 1f)); // y = 0이 아래쪽
                pixels[y] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f);
        }

        // ---------------------------------------------------------------- 도우미

        void ApplySafeArea()
        {
            appliedSafeArea = Screen.safeArea;
            appliedScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect view = PortraitRect();
            float sw = Screen.width, sh = Screen.height;

            // 9:16보다 넓으면 높이에 맞추고(가운데 세로 영역), 더 길쭉하면 폭에 맞춘다
            if (canvasScaler) canvasScaler.matchWidthOrHeight = sw / sh >= PortraitAspect ? 1f : 0f;

            SetAnchorsPx(frame, view, sw, sh);
            SetAnchorsPx(frameBack, view, sw, sh);
            Rect safe = Rect.MinMaxRect(Mathf.Max(view.xMin, appliedSafeArea.xMin), Mathf.Max(view.yMin, appliedSafeArea.yMin),
                Mathf.Min(view.xMax, appliedSafeArea.xMax), Mathf.Min(view.yMax, appliedSafeArea.yMax));
            SetAnchorsPx(safeArea, safe, sw, sh);
            if (menuContent && view.width > 0f && view.height > 0f)
            {
                // 메인 화면 내용물: 세로 영역(frame) 안에서 안전 영역만큼 안쪽으로
                menuContent.anchorMin = new Vector2((safe.xMin - view.xMin) / view.width, (safe.yMin - view.yMin) / view.height);
                menuContent.anchorMax = new Vector2((safe.xMax - view.xMin) / view.width, (safe.yMax - view.yMin) / view.height);
                menuContent.offsetMin = Vector2.zero;
                menuContent.offsetMax = Vector2.zero;
            }

            bool bars = view.width < sw - 1f;
            if (pillarLeft)
            {
                pillarLeft.gameObject.SetActive(bars);
                pillarRight.gameObject.SetActive(bars);
                SetAnchorsPx(pillarLeft, Rect.MinMaxRect(0f, 0f, view.xMin, sh), sw, sh);
                SetAnchorsPx(pillarRight, Rect.MinMaxRect(view.xMax, 0f, sw, sh), sw, sh);
            }

            // 3D 카메라도 세로 영역에만 그린다
            var cam = Camera.main;
            if (cam) cam.rect = new Rect(view.x / sw, view.y / sh, view.width / sw, view.height / sh);
        }

        const float PortraitAspect = 9f / 16f;

        /// <summary>화면 안에서 쓸 세로(최대 9:16) 영역. 휴대폰처럼 길쭉한 화면은 전체를 쓴다.</summary>
        static Rect PortraitRect()
        {
            float sw = Screen.width, sh = Screen.height;
            if (sw / sh <= PortraitAspect + 0.001f) return new Rect(0f, 0f, sw, sh);
            float w = sh * PortraitAspect;
            return new Rect((sw - w) * 0.5f, 0f, w, sh);
        }

        static void SetAnchorsPx(RectTransform rt, Rect px, float sw, float sh)
        {
            if (!rt) return;
            rt.anchorMin = new Vector2(px.xMin / sw, px.yMin / sh);
            rt.anchorMax = new Vector2(px.xMax / sw, px.yMax / sh);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void BuildPillarbox(RectTransform root)
        {
            pillarLeft = NewRect("PillarLeft", root);
            pillarRight = NewRect("PillarRight", root);
            AddImage(pillarLeft, Color.black, null, false);
            AddImage(pillarRight, Color.black, null, false);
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

        static void SetAlpha(Graphic g, float a)
        {
            if (!g) return;
            var c = g.color;
            c.a = a;
            g.color = c;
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

        static Image AddIcon(RectTransform rt, IconId id)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = HonkIcons.Get(id);
            img.preserveAspect = true;
            img.raycastTarget = false;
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
            outline.effectDistance = new Vector2(3f, -3f);
            return t;
        }

        /// <summary>버튼 모양까지 그려진 그림이면 뒤쪽 색 원은 숨기고(터치는 유지) 그림을 버튼 크기로 키움</summary>
        void UseFullButton(Image background, RectTransform icon, IconId id)
        {
            if (!HonkIcons.IsFullButton(id)) return;
            background.color = new Color(1f, 1f, 1f, 0f);
            icon.anchorMin = Vector2.zero;
            icon.anchorMax = Vector2.one;
            icon.sizeDelta = Vector2.zero;
            icon.anchoredPosition = Vector2.zero;
        }

        void BuildCountdown(RectTransform root)
        {
            var panel = NewRect("ResumeCountdown", root);
            Stretch(panel);
            AddImage(panel, new Color(0f, 0f, 0f, 0.55f), null, false); // 반투명 검정, 터치도 막음
            countdownText = NewText(panel, "Number", "3", 340, Color.white, TextAnchor.MiddleCenter);
            countdownText.horizontalOverflow = HorizontalWrapMode.Overflow;
            countdownText.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);
            countdownPanel = panel.gameObject;
            countdownPanel.SetActive(false);
        }

        void BuildHitFlash(RectTransform root)
        {
            var r = NewRect("HitFlash", root);
            Stretch(r);
            hitFlash = AddImage(r, new Color(0.9f, 0.05f, 0.05f, 0f), MakeVignetteSprite(256), false);
            hitFlash.raycastTarget = false;
            hitFlash.enabled = false;
            // 게임 화면 위, HUD(버튼, 숫자)보다 아래에 깔아서 HUD는 또렷하게 보이게
            r.SetSiblingIndex(0);
        }

        /// <summary>가운데는 투명하고 가장자리로 갈수록 진해지는 비네트(테두리 붉어짐용).</summary>
        static Sprite MakeVignetteSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * 0.8f + v * v * 0.8f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.15f, d));
                    a = Mathf.Max(a, 0.12f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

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
