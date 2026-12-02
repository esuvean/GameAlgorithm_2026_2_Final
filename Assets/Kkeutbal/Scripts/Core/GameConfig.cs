using System;

namespace Kkeutbal
{
    /// <summary>게임 규칙 숫자를 한곳에 모아 둡니다. 밸런스 조절은 여기서 합니다.</summary>
    public static class GameConfig
    {
        public const int HandSize = 8;          // 손패
        public const int MaxPlay = 5;           // 한 번에 낼 수 있는 카드
        public const int Hands = 4;             // 판마다 내기 횟수
        public const int Discards = 3;          // 판마다 버리기 횟수
        public const int HunsuPerRound = 1;     // 판마다 훈수 횟수
        public const int CharmSlots = 5;        // 부적 칸
        public const int Antes = 3;             // 고개 수
        public const int BlindsPerAnte = 3;     // 고개마다 판 수
        public const int StartCoins = 4;
        public const int MaxInterest = 5;

        private static readonly int[] BaseTargets = { 300, 450, 600 };
        private const double AnteScale = 2.0;

        /// <summary>목표 끗: 1고개 300·450·600, 고개마다 ×2 (25 단위로 반올림)</summary>
        public static int Target(int ante, int blind)
        {
            double value = BaseTargets[blind] * Math.Pow(AnteScale, ante - 1);
            return (int)(Math.Round(value / 25.0) * 25);
        }

        public static string BlindName(int blind)
        {
            switch (blind)
            {
                case 0: return "작은 판";
                case 1: return "큰 판";
                default: return "도깨비 판";
            }
        }

        /// <summary>판 승리 기본 엽전: 작은 판 3, 큰 판 4, 도깨비 판 5</summary>
        public static int BaseReward(int blind) => 3 + blind;

        /// <summary>이자: 가진 엽전 5개당 1개, 최대 5개</summary>
        public static int Interest(int coins) => Math.Min(coins / 5, MaxInterest);
    }
}
