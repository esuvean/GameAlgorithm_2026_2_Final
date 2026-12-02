using System.Collections.Generic;

namespace Kkeutbal
{
    public enum BossType { None, OneEye, Prankster, Chief }

    /// <summary>
    /// 도깨비 보스 규칙.
    /// 고개마다 세 번째 판(도깨비 판)에서 판 규칙을 하나 비틉니다.
    /// </summary>
    public static class BossRule
    {
        public static BossType ForAnte(int ante)
        {
            switch (ante)
            {
                case 1: return BossType.OneEye;
                case 2: return BossType.Prankster;
                default: return BossType.Chief;
            }
        }

        public static string Name(BossType boss)
        {
            switch (boss)
            {
                case BossType.OneEye: return "외눈 도깨비";
                case BossType.Prankster: return "장난꾸러기 도깨비";
                case BossType.Chief: return "대장 도깨비";
                default: return "";
            }
        }

        public static string Description(BossType boss)
        {
            switch (boss)
            {
                case BossType.OneEye: return "광이 눈부셔서 싫대요. 광 카드 끗이 0이 됩니다.";
                case BossType.Prankster: return "버리기를 숨겨버렸어요. 버리기 0번, 대신 내기 5번.";
                case BossType.Chief: return "가장 강한 부적 1개를 봉인하고, 내기마다 손패 1장을 뒤집습니다.";
                default: return "";
            }
        }

        public static string ArtKey(BossType boss)
        {
            switch (boss)
            {
                case BossType.OneEye: return "boss_oneeye";
                case BossType.Prankster: return "boss_prankster";
                default: return "boss_chief";
            }
        }

        /// <summary>
        /// 대장 도깨비가 봉인할 부적 고르기.  [11강 우선순위 선형 탐색 - BottleneckAnalyzer 방식]
        /// 목록을 한 번 훑으면서 지금까지의 "가장 강한 부적"을 갱신합니다.
        ///   1. 가격이 더 높다
        ///   2. 가격이 같으면 같은 기운 부적이 더 많다(시너지에 많이 걸림)
        ///   3. 그래도 같으면 앞 칸에 있는 부적 (먼저 본 것을 유지)
        /// 시간 O(n), 공간 O(1)
        /// </summary>
        public static CharmData SelectSealTarget(IReadOnlyList<CharmData> charms, CharmSynergyResult synergy)
        {
            if (charms == null || charms.Count == 0) return null;

            CharmData best = null;

            foreach (CharmData charm in charms)
            {
                if (charm == null) continue;

                if (best == null ||
                    charm.Price > best.Price ||
                    (charm.Price == best.Price && synergy.Count(charm.Tag) > synergy.Count(best.Tag)))
                {
                    best = charm;
                }
            }

            return best;
        }
    }
}
