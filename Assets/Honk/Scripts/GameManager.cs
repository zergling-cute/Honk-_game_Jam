using System;
using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 게임 흐름(대기 → 플레이 → 포획/놓침)과 농부-거위 사이 추격 거리를 관리한다.
    /// 거리 = 이전 거리 + (거위 속도 - 농부 속도) × 시간. 0m가 되면 포획, escapeDistance를 넘으면 놓침.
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
        public const float IntroDuration = 1.15f;
        public float IntroTime { get; private set; }
        AudioSource introAudio;

        public float Elapsed { get; private set; }
        public int Stars { get; private set; }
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
            if (State == GameState.Intro)
            {
                float previous = IntroTime;
                IntroTime += Time.unscaledDeltaTime;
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
            if (introAudio) introAudio.Stop();
            farmer.ResetFarmer();
            track.ResetTrack();
            goose.ResetGoose();
            items.ResetItems();
            Distance = config.startDistance;
            Elapsed = 0f;
            Stars = 0;
            PlaceGoose();
            SetState(GameState.Ready);
        }

        public void BeginIntro()
        {
            if (State == GameState.Ready && !TitleSettingsOpen) SetState(GameState.Intro);
        }

        public void StartRun()
        {
            if (State != GameState.Ready && State != GameState.Intro) return;
            SetState(GameState.Playing);
            Notify("Honk! 거위가 도망쳤다!");
        }

        public void Notify(string message) => OnMessage?.Invoke(message);

        void LateUpdate()
        {
            if (IsPlaying)
            {
                float dt = Time.deltaTime;
                Elapsed += dt;
                Distance += (goose.CurrentSpeed - farmer.CurrentSpeed) * dt;

                if (Distance <= 0f)
                {
                    Distance = 0f;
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
            SetState(result);
        }

        void PlaceGoose()
        {
            goose.SetZ(farmer.transform.position.z + Distance + config.gooseVisualOffset);
        }

        void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(next);
        }
    }
}
