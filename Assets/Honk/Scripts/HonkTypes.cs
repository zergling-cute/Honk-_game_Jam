namespace Honk
{
    public enum ItemType { Net = 0, Megaphone = 1, Corn = 2 }

    /// <summary>Jump: 점프로 넘는 장애물, Block: 레인을 바꿔 피하는 장애물, Slow: 밟으면 느려지는 바닥.</summary>
    public enum ObstacleKind { Jump, Block, Slow }

    /// <summary>밟으면 느려지는 바닥의 종류(HUD 그림용). Auto는 오브젝트 이름으로 판단한다.</summary>
    public enum SlowSurface { Auto, Mud, Feathers }

    /// <summary>Paused: 설정창이 열려 멈춘 상태, Resuming: 설정창을 닫고 3, 2, 1을 세는 중.</summary>
    public enum GameState { Ready, Playing, Caught, Escaped, Paused, Resuming }

    /// <summary>HUD에 그림으로 띄우는 알림 종류. 화면에는 글자 없이 아이콘, 숫자, 기호로만 표시된다.</summary>
    public enum CueType
    {
        RunStart,
        Pickup,
        ItemFull,
        ItemEmpty,
        ItemNotReady,
        NetHit,
        NetMiss,
        MegaphoneHit,
        CornThrown,
        CornLure,
        FarmerStumble,
        FarmerMud,
        FarmerFeathers,
        GooseCrash,
        FeatherDrop,
        GooseBoost,
    }

    public struct HudCue
    {
        public CueType type;
        public ItemType item;
        public int value;

        public HudCue(CueType type, ItemType item = ItemType.Net, int value = 0)
        {
            this.type = type;
            this.item = item;
            this.value = value;
        }
    }

    public static class HonkLanes
    {
        public const int Count = 5;
        public const int Center = Count / 2;

        /// <summary>레인 번호(0=맨 왼쪽 … 4=맨 오른쪽)를 월드 X 좌표로 바꾼다.</summary>
        public static float X(int lane, float laneWidth) => (lane - Center) * laneWidth;
    }
}
