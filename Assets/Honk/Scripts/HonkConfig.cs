using UnityEngine;

namespace Honk
{
    /// <summary>게임 밸런스 수치를 한곳에 모은 설정 에셋. 플레이 중에도 인스펙터에서 바로 조정할 수 있다.</summary>
    [CreateAssetMenu(menuName = "Honk/Config", fileName = "HonkConfig")]
    public class HonkConfig : ScriptableObject
    {
        /// <summary>설정 형식 버전. 씬 빌더가 예전 설정 에셋을 새 기본값으로 옮길 때 쓴다.</summary>
        [HideInInspector] public int dataVersion;
        public const int CurrentDataVersion = 11;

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

        [Header("거위 도주와 전력 질주 (honk-prototype 브랜치 방식)")]
        [Min(0f), Tooltip("아이템에 안 맞고 이 시간(초)이 지나면 거위가 도주 속도로 달린다")]
        public float breakawayDelay = 8f;
        [Min(0f), Tooltip("도주 중 농부 속도보다 빠른 최소 속도 차이(m/s)")]
        public float breakawayLead = 3f;
        [Tooltip("거위 위 질주 게이지가 비었다가 다 차는 시간(초). 방해받는 동안은 차지 않고, 아이템에 맞으면 처음부터 다시 찬다")]
        [Min(0.1f)] public float sprintInterval = 6f;
        [Tooltip("0이면 전력 질주를 끈다. 0보다 크면 게이지가 다 찰 때마다 질주한다")]
        [Range(0f, 1f)] public float sprintChance = 1f;
        [Tooltip("전력 질주가 이어지는 시간(초)")]
        [Min(0.1f)] public float sprintDuration = 1.35f;
        [Tooltip("전력 질주 중 농부 속도보다 빠른 속도 차이(m/s)")]
        [Min(0f)] public float sprintLead = 10f;

        [Header("거위 회피 (honk-prototype 브랜치 방식)")]
        [Tooltip("추격 거리가 이 이하이고 농부와 같은 칸이면 옆 칸으로 피한다")]
        [Min(0f)] public float dodgeDistance = 8f;
        [Tooltip("피할지 다시 정하는 간격(초)")]
        [Min(0.1f)] public float dodgeInterval = 0.6f;
        [Tooltip("간격마다 실제로 피할 확률. 0이면 끈다")]
        [Range(0f, 1f)] public float dodgeChance = 0.6f;

        [Header("거위 가속 단계 (예전 방식. boostChance가 0이면 꺼짐)")]
        [Tooltip("거위 머리 위 게이지가 다 차는 시간(초). 아이템으로 이 시간 동안 방해를 안 당할 때마다 가속을 굴린다")]
        public float boostCheckTime = 2f;
        [Tooltip("게이지가 찰 때 가속 단계가 하나 오를 확률 (0.4 = 40%). 거위가 가까이 있을 때의 값이고, 멀수록 줄어든다")]
        [Range(0f, 1f)] public float boostChance = 0f;
        [Tooltip("가속 단계가 끝까지 쌓였을 때 거위 속도 배율 (1.4 = 40% 빨라짐). 단계마다 고르게 나눠 오른다")]
        public float boostSpeedMultiplier = 1.4f;
        [Tooltip("(더 이상 쓰지 않음) 예전 방식의 가속 지속 시간")]
        public float boostDuration = 2.5f;
        [Tooltip("가속 단계 수. 방해 없이 이만큼 쌓이면 최대 속도")]
        public int boostMaxLevel = 3;
        [Tooltip("고무줄 효과: 거위가 이 거리(m)보다 가까우면 가속 확률이 그대로")]
        public float boostNearDistance = 10f;
        [Tooltip("고무줄 효과: 거위가 이 거리(m)까지 멀어지면 가속 확률이 가장 낮아지고, 쌓인 단계도 게이지가 찰 때마다 하나씩 줄어든다")]
        public float boostFarDistance = 45f;
        [Tooltip("가장 멀 때 가속 확률에 곱하는 값 (0.1 = 10분의 1)")]
        [Range(0f, 1f)] public float boostFarChanceFactor = 0.1f;

        [Header("아이템 상자 종류 (거위와의 거리에 따라)")]
        [Tooltip("거위가 멀수록 확성기(화면 전체 공격)가 잘 나온다: 가장 멀 때 확성기가 나올 비중 (옥수수 = 1)")]
        public float pickupFarMegaphoneWeight = 3f;
        [Tooltip("거위가 가까울수록 투망(맞히기 어려움)이 잘 나온다: 가장 가까울 때 투망이 나올 비중 (옥수수 = 1)")]
        public float pickupNearNetWeight = 3f;
        [Tooltip("덜 나오는 쪽의 비중 (멀 때의 투망, 가까울 때의 확성기)")]
        public float pickupRareWeight = 0.5f;

        [Header("거위")]
        public float gooseSpeed = 11.5f;
        [Tooltip("시간이 지날수록 초당 늘어나는 거위 속도. 아이템을 써야만 잡을 수 있게 만든다.")]
        public float gooseSpeedRamp = 0.02f;
        [Tooltip("거위 속도 최대치(m/s). 가속, 장애물 가속, 속도 출렁임이 겹쳐도 이보다 빨라지지 않는다. 0이면 제한 없음 (제한이 없으면 최대 약 33)")]
        public float gooseMaxSpeed = 0f;
        [Tooltip("투망에 맞으면 속도가 0이 됐다가, 이 시간(초)에 걸쳐 처음부터 다시 빨라진다 (다른 아이템은 아래 비율에서부터 회복)")]
        public float gooseAccelTime = 0f;
        [Tooltip("확성기, 옥수수에 맞았을 때 속도가 이 비율로 조금만 줄었다가 회복한다 (1이면 줄지 않음, 0이면 투망처럼 0부터)")]
        [Range(0f, 1f)] public float gooseHitSlowFactor = 1f;
        [Tooltip("거위가 빨라졌다 느려졌다 해서 거리가 실제로 오가는 폭(± m)")]
        public float gooseSurgeDistance = 0f;
        [Tooltip("빨라졌다 느려지는 빠르기. 클수록 자주 바뀜")]
        public float gooseSurgeFrequency = 1.1f;
        public float gooseLaneChangeInterval = 1.8f;
        [Tooltip("농부가 이 거리(m) 안으로 따라붙으면 '잡히기 직전'으로 보고, 거위가 농부와 다른 칸으로 달아나려 한다")]
        public float gooseEvadeDistance = 8f;
        [Tooltip("거위가 장애물을 뛰어넘을 때마다 잠깐 빨라지는 배율 (1이면 가속 없음)")]
        public float gooseHopBoostMultiplier = 1f;
        [Tooltip("장애물을 넘은 뒤 빨라져 있는 시간(초)")]
        public float gooseHopBoostTime = 1.2f;
        [Tooltip("잡히기 직전에 칸을 옮길 때, 농부와 다른 칸(농부에게서 멀어지는 쪽)을 고를 확률 (0~1)")]
        [Range(0f, 1f)] public float gooseEvadeChance = 0.85f;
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

        [Header("시작 연출 (농부는 가만히 있고 거위가 빠르게 도망가서 자리를 잡는다)")]
        [Tooltip("연출 시간(초). 0이면 연출 없이 바로 시작")]
        public float startDashTime = 2f;
        [Tooltip("연출을 시작할 때 거위와 농부 사이 거리(m). 여기서 Start Distance까지 도망간다")]
        public float startDashFrom = 3f;

        [Header("놓쳤을 때 연출")]
        [Tooltip("거위를 놓쳤을 때 연출 길이(초). 농부가 넘어지고 거위가 달려 나가며 카메라가 앞으로 돌아간다. 0이면 연출 없이 바로 결과")]
        public float escapeSceneTime = 2.4f;
        [Tooltip("연출이 끝난 뒤 그 구도로 멈춰 있는 시간(초). 그 다음 결과 그림이 뜬다")]
        public float escapeSceneHold = 0.6f;
        [Tooltip("연출 시작 때 농부와 거위 사이 거리(m). 거의 붙어 있다")]
        public float escapeSceneFrom = 1.2f;
        [Tooltip("연출 끝에 거위가 멈추는 거리(m)")]
        public float escapeSceneTo = 7.5f;

        [Header("결과창")]
        [Tooltip("놓쳤을 때: 그림이 뜬 뒤 결과 팝업(시간, 거리, 버튼)이 나올 때까지 시간(초)")]
        public float resultPopupDelay = 2.2f;
        [Tooltip("잡았을 때: 결과 팝업이 나올 때까지 시간(초). 그동안 농부가 기뻐하는 장면이 보인다")]
        public float resultPopupDelayCaught = 1.2f;

        [Header("잡았을 때 연출")]
        [Tooltip("거위를 잡았을 때 카메라가 앞으로 돌아가는 시간(초). 농부가 거위를 붙잡고 기뻐서 폴짝폴짝 뛴다. 0이면 연출 없이 바로 결과")]
        public float catchSceneTime = 1.3f;
        [Tooltip("카메라가 멈춘 뒤 결과창이 뜨기까지 시간(초)")]
        public float catchSceneHold = 1.2f;
        [Tooltip("연출 중 농부와 거위 사이 거리(m)")]
        public float catchSceneGap = 0.3f;

        [Header("추격 거리")]
        public float startDistance = 30f;
        public float escapeDistance = 60f;
        public float dangerDistance = 10f;
        [Tooltip("이 시간 안에 잡으면 별 하나 추가(초)")]
        public float parTime = 60f;

        [Header("투망 (확성기와 쿨타임 공유)")]
        [Tooltip("걸렸을 때 거위 속도 배율 (클수록 덜 느려짐)")]
        public float netSpeedMultiplier = 0.5f;
        [Tooltip("느려지는 시간(초)")]
        public float netDuration = 3f;
        public float netCooldown = 1f;
        [Min(0f), Tooltip("아이템이 거위에게 맞은 순간부터 모든 아이템을 못 쓰는 시간(초)")]
        public float itemHitLockTime = 3f;

        [Header("확성기 (투망과 쿨타임 공유, 날아가는 물건 없음)")]
        public float megaphoneStunTime = 0.75f;
        public float megaphoneCooldown = 6f;
        [Tooltip("화난 농부가 뜬 뒤 거위가 놀라기까지 걸리는 시간(초)")]
        public float megaphoneReactionDelay = 0.45f;

        [Header("옥수수 (쿨타임 따로, 거위를 옥수수 쪽으로 한 레인 당김)")]
        public float cornEatTime = 0.6f;
        [Tooltip("옥수수 레인에 붙잡혀 장애물을 피하지 않는 시간(초)")]
        public float cornLureTime = 2.5f;
        public float cornCooldown = 1f;

        [Header("아이템 명중 보상")]
        [Tooltip("아이템이 거위에게 맞으면 이 시간(초) 동안 농부가 장애물을 무시한다 (부딪혀도 안 넘어지고, 진흙과 깃털에도 안 느려짐). 0이면 끔")]
        public float hitIgnoreObstacleTime = 3f;

        [Header("아이템 공통")]
        public int startingCharges = 1;
        public int maxCharges = 3;
        public float projectileFlightTime = 0.6f;
        public float projectileArc = 3f;

        [Header("로딩 화면")]
        [Tooltip("로딩 막대가 다 차는 데 걸리는 시간(초)")]
        public float loadingTime = 2.5f;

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
        [Range(0f, 1f)] public float pickupChance = 0.22f;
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
            if (dataVersion < 8)
            {
                // v8: 거위를 잡기 어렵게. 옥수수로 멈추는 시간을 줄이고, 아이템 효과와 아이템 상자를 조금씩 줄이고, 거위를 조금 빠르게
                cornEatTime = 0.3f;
                megaphoneStunTime = 1.2f;
                netDuration = 1.7f;
                netSpeedMultiplier = 0.72f;
                pickupChance = 0.12f;
                gooseSpeed = 12.3f;
            }
            if (dataVersion < 9)
            {
                // v9: 옥수수로 멈추는 시간 절반(칸 옮기는 0.15초 + 먹는 시간 0.3 → 0.08초), 확성기 멈칫 1.2 → 0.8초, 거위 칸 옮기기 2초마다
                cornEatTime = 0.08f;
                megaphoneStunTime = 0.8f;
                gooseLaneChangeInterval = 2f;
            }
            if (dataVersion < 10)
            {
                // v10: 거위 위 게이지가 2초마다 찬다 (찰 때마다 boostChance 확률로 가속)
                boostCheckTime = 2f;
            }
            if (dataVersion < 11)
            {
                // v11: honk-prototype 브랜치의 거위 속도와 아이템 수치를 가져옴.
                // 거위: 기본 11.5 + 초당 0.02, 8초 안 맞으면 도주(+3), 6초마다 전력 질주(+10, 1.35초), 가까우면 옆 칸으로 회피
                gooseSpeed = 11.5f;
                gooseSpeedRamp = 0.02f;
                gooseLaneChangeInterval = 1.8f;
                // 이쪽에서 쓰던 가속 방식은 끈다 (단계 가속, 장애물 가속, 속도 출렁임, 최대치, 맞은 뒤 재가속)
                boostChance = 0f;
                gooseHopBoostMultiplier = 1f;
                gooseSurgeDistance = 0f;
                gooseMaxSpeed = 0f;
                gooseAccelTime = 0f;
                gooseHitSlowFactor = 1f;
                // 아이템
                netSpeedMultiplier = 0.5f;
                netDuration = 3f;
                netCooldown = 1f;
                megaphoneStunTime = 0.75f;
                megaphoneCooldown = 6f;
                cornEatTime = 0.6f;
                cornLureTime = 2.5f;
                cornCooldown = 1f;
                startingCharges = 1;
                maxCharges = 3;
                pickupChance = 0.22f;
            }
            dataVersion = CurrentDataVersion;
            return true;
        }
    }
}
