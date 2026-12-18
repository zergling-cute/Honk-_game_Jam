using UnityEngine;

namespace Honk
{
    /// <summary>게임 밸런스 수치를 한곳에 모은 설정 에셋. 플레이 중에도 인스펙터에서 바로 조정할 수 있다.</summary>
    [CreateAssetMenu(menuName = "Honk/Config", fileName = "HonkConfig")]
    public class HonkConfig : ScriptableObject
    {
        /// <summary>설정 형식 버전. 씬 빌더가 예전 설정 에셋을 새 기본값으로 옮길 때 쓴다.</summary>
        [HideInInspector] public int dataVersion;
        public const int CurrentDataVersion = 7;

        [Header("레인 (5개)")]
        public float laneWidth = 2f;
        [Tooltip("레인 이동에 걸리는 시간(초)")]
        public float laneChangeTime = 0.15f;

        [Header("농부")]
        public float farmerSpeed = 12f;
        public float jumpHeight = 1.6f;
        public float jumpDuration = 0.6f;
        [Tooltip("장애물에 부딪혀 넘어져 있는 시간(초)")]
        public float stumbleTime = 0.7f;
        [Tooltip("진흙, 깃털 뭉치를 밟았을 때 속도 배율")]
        public float slowZoneMultiplier = 0.6f;
        public float slowZoneTime = 1f;

        [Header("거위 가속 (방해 안 당하면 확률로 잠깐 빨라짐)")]
        [Tooltip("거위 머리 위 게이지가 다 차는 시간(초). 아이템으로 이 시간 동안 방해를 안 당할 때마다 가속을 굴린다")]
        public float boostCheckTime = 40f;
        [Tooltip("가속이 걸릴 확률 (0.4 = 40%)")]
        [Range(0f, 1f)] public float boostChance = 0.4f;
        [Tooltip("가속 중 거위 속도 배율 (1.4 = 40% 빨라짐). 기본 속도에 한 번만 곱하고 겹치지 않는다")]
        public float boostSpeedMultiplier = 1.4f;
        [Tooltip("가속이 이어지는 시간(초). 끝나면 원래 속도로 돌아온다")]
        public float boostDuration = 2.5f;

        [Header("거위")]
        public float gooseSpeed = 12f;
        [Tooltip("시간이 지날수록 초당 늘어나는 거위 속도. 아이템을 써야만 잡을 수 있게 만든다.")]
        public float gooseSpeedRamp = 0f;
        [Tooltip("거위가 빨라졌다 느려졌다 해서 거리가 실제로 오가는 폭(± m)")]
        public float gooseSurgeDistance = 5f;
        [Tooltip("빨라졌다 느려지는 빠르기. 클수록 자주 바뀜")]
        public float gooseSurgeFrequency = 1.1f;
        public float gooseLaneChangeInterval = 1.8f;
        public float gooseLookAhead = 7f;
        public float gooseHopHeight = 1.2f;
        [Tooltip("수레를 날아 넘을 때 높이")]
        public float gooseHighHopHeight = 2.6f;
        public float gooseHopDuration = 0.5f;
        public float gooseHopTrigger = 2.5f;
        [Tooltip("수레를 푸드덕대며 날아 넘는 시간(초)")]
        public float gooseFlyDuration = 0.85f;
        [Tooltip("날개를 퍼덕이는 빠르기")]
        public float gooseFlapSpeed = 38f;
        [Tooltip("거위가 깃털 뭉치를 떨어뜨리는 간격(초)")]
        public float gooseDropInterval = 6f;
        public float gooseVisualOffset = 1f;

        [Header("추격 거리")]
        public float startDistance = 30f;
        public float escapeDistance = 60f;
        public float dangerDistance = 10f;
        [Tooltip("이 시간 안에 잡으면 별 하나 추가(초)")]
        public float parTime = 60f;

        [Header("투망 (확성기와 쿨타임 공유)")]
        [Tooltip("걸렸을 때 거위 속도 배율 (클수록 덜 느려짐)")]
        public float netSpeedMultiplier = 0.65f;
        [Tooltip("느려지는 시간(초)")]
        public float netDuration = 2f;
        public float netCooldown = 1f;

        [Header("확성기 (투망과 쿨타임 공유, 날아가는 물건 없음)")]
        public float megaphoneStunTime = 1.5f;
        public float megaphoneCooldown = 6f;
        [Tooltip("화난 농부가 뜬 뒤 거위가 놀라기까지 걸리는 시간(초)")]
        public float megaphoneReactionDelay = 0.45f;

        [Header("옥수수 (쿨타임 따로, 거위를 옥수수 쪽으로 한 레인 당김)")]
        public float cornEatTime = 0.6f;
        [Tooltip("옥수수 레인에 붙잡혀 장애물을 피하지 않는 시간(초)")]
        public float cornLureTime = 2.5f;
        public float cornCooldown = 1f;

        [Header("아이템 공통")]
        public int startingCharges = 1;
        public int maxCharges = 3;
        public float projectileFlightTime = 0.6f;
        public float projectileArc = 3f;

        [Header("시작 만화 (시작 버튼을 누르면 한 컷씩)")]
        [Tooltip("켜면 앱을 켠 뒤 처음 한 번만 보여 준다. 끄면 메인 화면에서 시작할 때마다 보여 준다")]
        public bool comicOncePerLaunch = false;

        [Header("설정창")]
        [Tooltip("설정창에서 돌아올 때 세는 숫자 (3이면 3, 2, 1)")]
        public int resumeCountdown = 3;

        [Header("트랙 생성")]
        public float chunkLength = 20f;
        public float spawnAhead = 130f;
        public float despawnBehind = 20f;
        public float safeStartLength = 35f;
        public float rowSpacingMin = 9f;
        public float rowSpacingMax = 14f;
        [Range(0f, 1f)] public float obstacleChance = 0.32f;
        [Range(0f, 1f)] public float pickupChance = 0.14f;
        [Range(0f, 1f)] public float jumpWeight = 0.45f;
        [Range(0f, 1f)] public float blockWeight = 0.35f;

        /// <summary>예전 버전 설정 에셋의 값을 새 기본값으로 옮긴다. 바뀐 게 있으면 true.</summary>
        public bool Migrate()
        {
            if (dataVersion >= CurrentDataVersion) return false;
            if (dataVersion < 2)
            {
                // v2: 레인 3개 → 5개. 화면에 다 들어오도록 레인 폭과 장애물 빈도를 줄인다.
                laneWidth = 2f;
                obstacleChance = 0.32f;
                pickupChance = 0.14f;
            }
            // v3: (거리 숫자 요동 설정. 거리 숫자를 없애면서 항목도 삭제)
            if (dataVersion < 4)
            {
                // v4: 가짜 숫자 흔들림 대신 거위가 실제로 빨라졌다 느려졌다 한다.
                // 아이템을 못 맞히면 멀어지는 규칙에 맞게 기본 속도를 농부와 같게.
                gooseSpeed = 12f;
                gooseSpeedRamp = 0f;
            }
            if (dataVersion < 5)
            {
                // v5: 투망 너프 (더 짧고 덜 느려짐)
                netDuration = 2f;
                netSpeedMultiplier = 0.65f;
            }
            if (dataVersion < 6)
            {
                // v6: '못 맞히면 멀어짐' 대신 '4초마다 40% 확률로 잠깐 가속'
                boostCheckTime = 4f;
                boostChance = 0.4f;
                boostSpeedMultiplier = 1.4f;
                boostDuration = 2.5f;
            }
            if (dataVersion < 7)
            {
                // v7: 가속 게이지가 차는 시간 4초 → 40초
                boostCheckTime = 40f;
            }
            dataVersion = CurrentDataVersion;
            return true;
        }
    }
}
