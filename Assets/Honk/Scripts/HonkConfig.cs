using UnityEngine;

namespace Honk
{
    /// <summary>게임 밸런스 수치를 한곳에 모은 설정 에셋. 플레이 중에도 인스펙터에서 바로 조정할 수 있다.</summary>
    [CreateAssetMenu(menuName = "Honk/Config", fileName = "HonkConfig")]
    public class HonkConfig : ScriptableObject
    {
        [Header("시작 로고")]
        [Tooltip("거위가 입을 여는 순간 재생할 효과음 (선택)")]
        public AudioClip introHonk;

        [Header("레인")]
        public float laneWidth = 2.5f;
        [Tooltip("레인 이동에 걸리는 시간(초)")]
        public float laneChangeTime = 0.15f;

        [Header("농부")]
        public float farmerSpeed = 12f;
        public float jumpHeight = 1.6f;
        public float jumpDuration = 0.6f;
        [Tooltip("장애물에 부딪혀 넘어져 있는 시간(초)")]
        public float stumbleTime = 0.7f;
        [Tooltip("진흙을 밟았을 때 속도 배율")]
        public float slowZoneMultiplier = 0.6f;
        public float slowZoneTime = 1f;

        [Header("거위")]
        public float gooseSpeed = 11.5f;
        [Tooltip("시간이 지날수록 초당 늘어나는 거위 속도. 아이템을 써야만 잡을 수 있게 만든다.")]
        public float gooseSpeedRamp = 0.02f;
        [Min(0f), Tooltip("피격 없이 이 시간이 지나면 거위가 가속합니다.")]
        public float breakawayDelay = 8f;
        [Min(0f), Tooltip("도주 중 농부의 기본 속도보다 빠른 최소 속도 차이")]
        public float breakawayLead = 3f;

        [Header("거위 전력 질주")]
        [Tooltip("질주 게이지가 비었다가 다 차는 시간(초)")]
        [Min(0.1f)] public float sprintInterval = 3.5f;
        [Tooltip("거위가 이 거리 이상 멀어지면 전력 질주 게이지가 차지 않는다.")]
        [Min(0f)] public float sprintMaxDistance = 50f;
        [Header("초보자 보호시간")]
        [Tooltip("조작이 시작된 뒤의 보호시간(초). 이 동안은 질주 게이지·무피격 가속·함정 가속이 없고 거위가 느리다.")]
        [Min(0f)] public float protectTime = 15f;
        [Tooltip("농부가 이 거리 안으로 붙으면 보호시간이 바로 끝난다. 끝날 때는 거위가 상태를 풀고 날아서 달아난다.")]
        [Min(0f)] public float protectEndDistance = 3f;
        [Tooltip("보호시간 동안 거위 기본 속도 배율")]
        [Range(0.5f, 1f)] public float protectSpeedScale = 0.93f;
        [Tooltip("보호시간에 장애물에 부딪혀도 거위가 덜 멀어지는 횟수")]
        [Min(0)] public int protectHits = 3;
        [Tooltip("그때 넘어져 있는 동안의 거위 속도 배율")]
        [Range(0f, 1f)] public float protectHitScale = 0.5f;
        [Tooltip("날아서 달아날 때 이 거리까지 벌어지면 내려앉는다.")]
        [Min(0f)] public float protectFleeDistance = 32f;
        [Tooltip("날 때 농부보다 빠른 속도 차이")]
        [Min(1f)] public float protectFleeLead = 14f;
        [Min(0f)] public float protectFleeHeight = 3.5f;
        [Tooltip("0이면 전력 질주를 끈다. 0보다 크면 게이지가 다 찰 때마다 질주한다.")]
        [Range(0f, 1f)] public float sprintChance = 1f;
        [Min(0.1f)] public float sprintDuration = 1.35f;
        [Min(0f)] public float sprintLead = 10f;

        [Header("거위 이동")]
        public float gooseLaneChangeInterval = 1.8f;
        public float gooseLookAhead = 7f;
        public float gooseHopHeight = 1.2f;
        public float gooseHopDuration = 0.5f;
        public float gooseHopTrigger = 2.5f;
        [Min(2.5f), Tooltip("수레 중심에서 거위가 뛰어오르는 높이")]
        public float cartJumpHeight = 2.9f;
        public float gooseVisualOffset = 1f;

        [Header("추격 거리")]
        public float startDistance = 30f;
        public float escapeDistance = 60f;
        [Header("거위 회피")]
        [Tooltip("추격 거리가 이 이하이고 농부와 같은 차선이면 옆 차선으로 피한다.")]
        [Min(0f)] public float dodgeDistance = 8f;
        [Tooltip("회피할지 다시 정하는 간격(초)")]
        [Min(0.1f)] public float dodgeInterval = 0.6f;
        [Tooltip("간격마다 실제로 피할 확률. 0이면 끈다.")]
        [Range(0f, 1f)] public float dodgeChance = 0.6f;
        [Header("거위 함정 가속")]
        [Tooltip("건초나 수레를 하나 넘을 때마다 더해지는 속도. 0이면 끈다.")]
        [Min(0f)] public float hurdleSpeedBonus = 0.2f;
        [Tooltip("함정 가속의 최댓값. 아이템에 맞으면 쌓인 가속은 0으로 돌아간다.")]
        [Min(0f)] public float hurdleSpeedMax = 3f;
        [Header("시작 만화와 끝 연출")]
        [Tooltip("시작 버튼을 누르면 만화 세 컷을 먼저 보여 준다.")]
        public bool showComic = true;
        [Tooltip("만화를 누르지 않으면 이 시간(초)마다 다음 컷으로 넘어간다. 0이면 자동으로 넘기지 않는다.")]
        [Min(0f)] public float comicAutoTime = 2f;
        [Tooltip("놓쳤을 때 3D 연출 시간(초). 0이면 바로 결과창")]
        [Min(0f)] public float escapeSceneTime = 2.4f;
        [Min(0f)] public float escapeSceneHold = 0.6f;
        public float escapeSceneFrom = 1.2f;
        public float escapeSceneTo = 7.5f;
        [Tooltip("잡았을 때 3D 연출 시간(초). 0이면 바로 결과창")]
        [Min(0f)] public float catchSceneTime = 1.3f;
        [Min(0f)] public float catchSceneHold = 1.2f;
        public float catchSceneGap = 0.3f;
        [Tooltip("결과 그림이 뜬 뒤 팝업이 나오기까지(초)")]
        [Min(0f)] public float resultPopupDelay = 1f;
        [Header("시작 연출")]
        [Tooltip("게임 시작 때 거위가 농부 앞에서 startDistance까지 달아나는 시간(초). 0이면 끈다.")]
        [Min(0f)] public float getawayDuration = 2.5f;
        [Tooltip("달아나기 시작하는 추격 거리")]
        [Min(1.2f)] public float getawayFrom = 3.5f;
        public float dangerDistance = 10f;
        [Tooltip("이 시간 안에 잡으면 별 하나 추가(초)")]
        public float parTime = 60f;

        [Header("아이템 공통")]
        [Min(0f), Tooltip("명중 시점부터 모든 아이템 사용 잠금 시간(초)")]
        public float itemHitLockTime = 3f;

        [Header("투망")]
        public float netSpeedMultiplier = 0.5f;
        public float netDuration = 2f;
        public float netCooldown = 1f;

        [Header("확성기")]
        public float megaphoneStunTime = 0.75f;
        public float megaphoneCooldown = 6f;

        [Header("옥수수")]
        public float cornEatTime = 0.5f;
        [Tooltip("옥수수 레인에 머무르는 시간(초)")]
        public float cornLureTime = 2.5f;
        public float cornCooldown = 1f;

        [Header("막판 아이템 강화 (러버 밴딩)")]
        [Tooltip("추격 거리가 이 값을 넘으면 아이템 지속 시간이 늘기 시작한다. 놓치는 거리에서 최대")]
        public float rubberBandStart = 55f;
        [Tooltip("놓치기 직전의 최대 증가 비율. 0.5면 1.5배, 0이면 끔")]
        [Min(0f)] public float rubberBandBonus = 1f;

        [Header("아이템 공통")]
        public int startingCharges = 1;
        public int maxCharges = 3;
        public float projectileFlightTime = 0.6f;
        public float projectileArc = 3f;

        [Header("트랙 생성")]
        public float chunkLength = 20f;
        public float spawnAhead = 130f;
        public float despawnBehind = 20f;
        public float safeStartLength = 35f;
        public float rowSpacingMin = 9f;
        public float rowSpacingMax = 14f;
        [Range(0f, 1f)] public float obstacleChance = 0.45f;
        [Range(0f, 1f)] public float pickupChance = 0.22f;
        [Range(0f, 1f)] public float jumpWeight = 0.45f;
        [Range(0f, 1f)] public float blockWeight = 0.35f;
    }
}
