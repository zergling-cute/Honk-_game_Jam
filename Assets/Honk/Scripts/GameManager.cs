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
        public float Elapsed { get; private set; }
        public int Stars { get; private set; }
        public bool IsPlaying => State == GameState.Playing;

        public event Action<GameState> OnStateChanged;
        public event Action<string> OnMessage;

        void OnEnable()
        {
            if (input) input.OnJump += HandleStartKey;
        }

        void OnDisable()
        {
            if (input) input.OnJump -= HandleStartKey;
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            ResetRun();
        }

        void HandleStartKey()
        {
            if (State == GameState.Ready) StartRun();
        }

        public void ResetRun()
        {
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

        public void StartRun()
        {
            if (State != GameState.Ready) return;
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
