namespace Honk
{
    public enum ItemType { Net = 0, Megaphone = 1, Corn = 2 }

    /// <summary>Jump: 점프로 넘는 장애물, Block: 레인을 바꿔 피하는 장애물, Slow: 밟으면 느려지는 바닥.</summary>
    public enum ObstacleKind { Jump, Block, Slow }

    public enum GameState { Ready, Playing, Caught, Escaped }

    public static class HonkLanes
    {
        public const int Count = 3;

        /// <summary>레인 번호(0=왼쪽, 1=가운데, 2=오른쪽)를 월드 X 좌표로 바꾼다.</summary>
        public static float X(int lane, float laneWidth) => (lane - 1) * laneWidth;
    }
}
