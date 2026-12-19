using System;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 게임 흐름(대기 → 플레이 → 포획/놓침)과 농부-거위 사이 추격 거리를 관리한다.
    /// 거리 = 이전 거리 + (거위 속도 - 농부 속도) × 시간. 거위에게 몸이 닿으면 포획, escapeDistance를 넘으면 놓침.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public HonkConfig config;
        public FarmerController farmer;
        public GooseAI goose;
        public TrackSpawner track;
        public ItemSystem items;
        public SwipeInput input;

        public GameState State { get; private set; } = GameState.Ready;
        public float Distance { get; private set; }
        public const float HonkAt = 0.15f;
        // 스타트 후: 꽥 연출(0~LoadingStart) → 로딩창(LoadingDuration) → 플레이.
        public const float LoadingStart = 1.15f;
        public const float LoadingDuration = 1.4f;
        public const float IntroDuration = LoadingStart + LoadingDuration;
        public float IntroTime { get; private set; }
        // 꽥 연출 뒤 만화를 보는 동안에는 로딩 직전(ComicAt)에서 기다린다.
        public const float ComicAt = LoadingStart - 0.25f;
        public bool ComicPending { get; set; }
        AudioSource introAudio;

        public float Elapsed { get; private set; }
        float getawayTime;
        float sceneTime;
        bool Ended => State == GameState.Caught || State == GameState.Escaped;
        float SceneLength => State == GameState.Caught ? config.catchSceneTime : config.escapeSceneTime;
        float SceneHold => State == GameState.Caught ? config.catchSceneHold : config.escapeSceneHold;
        /// <summary>끝난 판에 3D 끝 연출과 결과 그림이 있는지.</summary>
        public bool HasEndScene => Ended && SceneLength > 0f;
        /// <summary>끝 연출이 아직 도는 중. 끝나야 결과창이 뜬다.</summary>
        public bool SceneRunning => HasEndScene && sceneTime < SceneLength + SceneHold;
        public float SceneProgress => HasEndScene ? Mathf.Clamp01(sceneTime / SceneLength) : 0f;
        /// <summary>잡은 거위를 붙들고 기뻐하는 중.</summary>
        public bool Celebrating => HasEndScene && State == GameState.Caught;
        /// <summary>시작 직후 거위가 농부 앞에서 달아나는 중. 조작·장애물·시간·아이템·잡기는 아직이다.</summary>
        public bool Escaping => State == GameState.Playing && getawayTime < config.getawayDuration;
        public int Stars { get; private set; }
        /// <summary>이번 판에 농부가 달린 거리(m). 결과 팝업에 쓴다.</summary>
        public float RunDistance { get; private set; }
        public bool IsPlaying => State == GameState.Playing && !Frozen;
        public bool Frozen => MenuOpen || Countdown > 0f;
        public bool TitleSettingsOpen { get; private set; }
        public void ToggleTitleSettings()
        {
            if (State == GameState.Ready) TitleSettingsOpen = !TitleSettingsOpen;
        }

        public bool MenuOpen { get; private set; }
        public float Countdown { get; private set; }
        float previousScale;

        public event Action<GameState> OnStateChanged;
        public event Action<string> OnMessage;

        void OnEnable()
        {
            if (input) input.Bind(this);
        }

        void OnDisable()
        {
            if (Frozen) Unfreeze();
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            ResetRun();
        }

        // 이 거리 안이면 가로로 나란히 달리는 것으로 본다. (화면에서 두 몸이 앞뒤로 겹치는 정도)
        const float RowReach = 1f;
        public bool SideBySide => State == GameState.Playing && Distance <= RowReach;

        // 나란한 상태에서 좌우로도 겹치면 몸이 닿은 것이다.
        bool Touching => SideBySide &&
            Mathf.Abs(goose.transform.position.x - farmer.transform.position.x) < config.laneWidth * 0.5f;

        public void ToggleMenu()
        {
            if (State != GameState.Playing) return;
            if (!Frozen) previousScale = Time.timeScale;
            MenuOpen = !MenuOpen;
            Countdown = MenuOpen ? 0f : 3f;
            Time.timeScale = 0f;
        }

        public void RestartFromMenu()
        {
            if (!MenuOpen && State != GameState.Caught && State != GameState.Escaped) return;
            ResetRun();
            StartRun();
            previousScale = Time.timeScale;
            Time.timeScale = 0f;
            Countdown = 3f;
        }

        void Unfreeze()
        {
            Time.timeScale = previousScale;
            MenuOpen = false;
            Countdown = 0f;
        }

        void Update()
        {
            if (Ended) sceneTime += Time.deltaTime;
            if (State == GameState.Intro)
            {
                float previous = IntroTime;
                IntroTime += Time.unscaledDeltaTime;
                if (ComicPending) IntroTime = Mathf.Min(IntroTime, ComicAt);
                if (previous < HonkAt && IntroTime >= HonkAt && config.introHonk)
                {
                    if (!introAudio) introAudio = gameObject.AddComponent<AudioSource>();
                    introAudio.PlayOneShot(config.introHonk);
                }
                if (IntroTime >= IntroDuration) StartRun();
                return;
            }
            if (Countdown <= 0f) return;
            Countdown -= Time.unscaledDeltaTime;
            if (Countdown <= 0f) Unfreeze();
        }

        public void ResetRun()
        {
            if (Frozen) Unfreeze();
            TitleSettingsOpen = false;
            IntroTime = 0f;
            ComicPending = false;
            if (introAudio) introAudio.Stop();
            farmer.ResetFarmer();
            track.ResetTrack();
            goose.ResetGoose();
            items.ResetItems();
            Distance = config.startDistance;
            Elapsed = 0f;
            RunDistance = 0f;
            getawayTime = 0f;
            Stars = 0;
            PlaceGoose();
            SetState(GameState.Ready);
        }

        public void BeginIntro()
        {
            if (State == GameState.Ready && !TitleSettingsOpen) SetState(GameState.Intro);
        }

        /// <summary>만화가 끝나면(또는 건너뛰면) 로딩부터 이어 간다.</summary>
        public void BeginLoading()
        {
            ComicPending = false;
            BeginIntro();
            if (State == GameState.Intro) IntroTime = LoadingStart;
        }

        public void ApplySkins()
        {
            HonkSkins.Apply(farmer.visual, false);
            HonkSkins.Apply(goose.visual, true);
        }

        /// <summary>옷장에서 맵을 바꾸면 메인 화면 뒤의 길도 새로 깐다.</summary>
        public void ApplyMapSkin()
        {
            if (State != GameState.Ready) return;
            track.ApplyMap();
            track.ResetTrack();
        }

        public void StartRun()
        {
            if (State != GameState.Ready && State != GameState.Intro) return;
            ComicPending = false;
            getawayTime = 0f;
            if (config.getawayDuration > 0f)
            {
                Distance = config.getawayFrom;
                track.HoldRows();
            }
            SetState(GameState.Playing);
            PlaceGoose();
            Notify("Honk! 거위가 도망쳤다!");
        }

        public void Notify(string message) => OnMessage?.Invoke(message);

        void LateUpdate()
        {
            if (IsPlaying && Escaping)
            {
                getawayTime += Time.deltaTime;
                // 천천히 출발해 점점 멀어지다가 시작 위치에서 부드럽게 자리 잡는다.
                float progress = Mathf.SmoothStep(0f, 1f, getawayTime / config.getawayDuration);
                Distance = Mathf.Lerp(config.getawayFrom, config.startDistance, progress);
                if (!Escaping) track.ResumeRows();
            }
            else if (IsPlaying)
            {
                float dt = Time.deltaTime;
                Elapsed += dt;
            RunDistance += farmer.CurrentSpeed * dt;
                Distance += (goose.CurrentSpeed - farmer.CurrentSpeed) * dt;

                // 나란히 달리기만 해서는 잡히지 않는다. 옆 차선에서 따라붙으면 그 자리에 머물고, 몸이 닿아야 잡힌다.
                Distance = Mathf.Max(Distance, 0f);
                if (Touching)
                {
                    Finish(GameState.Caught);
                }
                else if (Distance >= config.escapeDistance)
                {
                    Distance = config.escapeDistance;
                    Finish(GameState.Escaped);
                }
            }
            PlaceGoose();
        }

        void Finish(GameState result)
        {
            if (result == GameState.Caught)
            {
                Stars = 1;
                if (Elapsed <= config.parTime) Stars++;
                if (farmer.HitCount == 0) Stars++;
            }
            sceneTime = 0f;
            SetState(result);
            if (!HasEndScene) return;
            // 연출 자리를 비우고 거위를 농부의 차선으로 데려온다.
            track.ClearForScene();
            goose.BeginEnding(farmer.Lane);
        }

        void PlaceGoose()
        {
            float gap = Distance;
            if (HasEndScene)
                gap = State == GameState.Caught ? config.catchSceneGap :
                    Mathf.Lerp(config.escapeSceneFrom, config.escapeSceneTo, Mathf.SmoothStep(0f, 1f, SceneProgress));
            goose.SetZ(farmer.transform.position.z + gap + config.gooseVisualOffset);
        }

        void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(next);
        }
    }
}
