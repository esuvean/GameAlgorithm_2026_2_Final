using System.Collections.Generic;
using System.Linq;

namespace Kkeutbal
{
    public interface IJokboEvaluator
    {
        JokboResult Evaluate(IReadOnlyList<HwatuCard> cards);
    }

    /// <summary>
    /// 족보 판정기.  [9강 포커 족보 판정 → 화투 족보]
    /// 교수님 PokerHandEvaluator 와 같은 구조입니다.
    ///   1) BuildMonthCounts : 달별 장수 세기 (Dictionary)       ← BuildRankCounts
    ///   2) BuildTypeCounts  : 종류별 장수 세기 (Dictionary)       ← 무늬 세기
    ///   3) IsYeondal        : 이어지는 달 5장인지                  ← IsStraight
    ///   4) IsModum          : 같은 종류 5장인지                    ← IsFlush
    ///   5) DetermineJokbo   : 강한 족보부터 순서대로 검사           ← DetermineRank
    /// 낸 카드는 최대 5장이므로 시간 복잡도는 O(n), n ≤ 5 입니다.
    /// </summary>
    public sealed class JokboEvaluator : IJokboEvaluator
    {
        // 고도리에 필요한 열끗의 달
        private static readonly int[] GodoriMonths = { 2, 4, 8 };

        public JokboResult Evaluate(IReadOnlyList<HwatuCard> cards)
        {
            List<HwatuCard> safeCards = cards == null ? new List<HwatuCard>() : cards.Where(card => card != null).ToList();

            Dictionary<int, int> monthCounts = BuildMonthCounts(safeCards);
            Dictionary<CardType, int> typeCounts = BuildTypeCounts(safeCards);

            int gwangCount = typeCounts.TryGetValue(CardType.Gwang, out int g) ? g : 0;
            int maxSameMonth = monthCounts.Count == 0 ? 0 : monthCounts.Values.Max();
            int pairCount = monthCounts.Values.Count(value => value == 2);
            TtiKind dan = FindDan(safeCards);

            JokboType type = DetermineJokbo(
                safeCards.Count,
                gwangCount,
                maxSameMonth,
                pairCount,
                IsYeondal(safeCards),
                IsGodori(safeCards),
                dan != TtiKind.None,
                IsModum(safeCards));

            JokboInfo.GetBase(type, out int baseKkeut, out int baseBae);

            return new JokboResult
            {
                Type = type,
                BaseKkeut = baseKkeut,
                BaseBae = baseBae,
                Detail = type == JokboType.Dan ? HwatuCard.TtiName(dan) : "",
                Cards = safeCards
            };
        }

        /// <summary>달(Key) → 장수(Value)</summary>
        private Dictionary<int, int> BuildMonthCounts(List<HwatuCard> cards)
        {
            Dictionary<int, int> counts = new Dictionary<int, int>();

            foreach (HwatuCard card in cards)
            {
                if (counts.ContainsKey(card.Month))
                    counts[card.Month]++;
                else
                    counts.Add(card.Month, 1);
            }

            return counts;
        }

        /// <summary>종류(Key) → 장수(Value)</summary>
        private Dictionary<CardType, int> BuildTypeCounts(List<HwatuCard> cards)
        {
            Dictionary<CardType, int> counts = new Dictionary<CardType, int>();

            foreach (HwatuCard card in cards)
            {
                counts.TryGetValue(card.Type, out int current);
                counts[card.Type] = current + 1;
            }

            return counts;
        }

        /// <summary>연달: 서로 다른 달 5장이 1씩 이어지는지 (예: 3,4,5,6,7)</summary>
        private bool IsYeondal(List<HwatuCard> cards)
        {
            if (cards.Count != 5) return false;

            // 중복 제거 후 오름차순 정렬
            List<int> months = cards.Select(card => card.Month).Distinct().OrderBy(month => month).ToList();
            if (months.Count != 5) return false;

            for (int i = 0; i < months.Count; i++)
            {
                if (months[i] != months[0] + i)
                    return false;
            }

            return true;
        }

        /// <summary>고도리: 2·4·8월 열끗이 모두 있는지 (HashSet으로 O(1) 확인)</summary>
        private bool IsGodori(List<HwatuCard> cards)
        {
            HashSet<int> yeolMonths = new HashSet<int>();

            foreach (HwatuCard card in cards)
                if (card.Type == CardType.Yeol)
                    yeolMonths.Add(card.Month);

            return GodoriMonths.All(month => yeolMonths.Contains(month));
        }

        /// <summary>단: 같은 종류의 띠(홍단/청단/초단)가 서로 다른 달 3장이면 그 종류를 돌려줍니다.</summary>
        private TtiKind FindDan(List<HwatuCard> cards)
        {
            Dictionary<TtiKind, HashSet<int>> monthsByKind = new Dictionary<TtiKind, HashSet<int>>();

            foreach (HwatuCard card in cards)
            {
                if (card.Type != CardType.Tti) continue;
                if (card.Tti != TtiKind.Hong && card.Tti != TtiKind.Cheong && card.Tti != TtiKind.Cho) continue;

                if (!monthsByKind.TryGetValue(card.Tti, out HashSet<int> months))
                {
                    months = new HashSet<int>();
                    monthsByKind.Add(card.Tti, months);
                }

                months.Add(card.Month);
            }

            foreach (KeyValuePair<TtiKind, HashSet<int>> pair in monthsByKind)
                if (pair.Value.Count >= 3)
                    return pair.Key;

            return TtiKind.None;
        }

        /// <summary>모둠: 5장이 모두 같은 종류인지</summary>
        private bool IsModum(List<HwatuCard> cards)
        {
            if (cards.Count != 5) return false;
            CardType type = cards[0].Type;
            return cards.All(card => card.Type == type);
        }

        /// <summary>강한 족보부터 순서대로 검사합니다. 먼저 맞는 족보가 정답입니다.</summary>
        private JokboType DetermineJokbo(
            int count,
            int gwang,
            int maxSameMonth,
            int pairs,
            bool yeondal,
            bool godori,
            bool dan,
            bool modum)
        {
            if (count == 0) return JokboType.Kkeut;
            if (gwang >= 5) return JokboType.Ogwang;
            if (maxSameMonth >= 4) return JokboType.Chongtong;
            if (gwang == 4) return JokboType.Sagwang;
            if (yeondal) return JokboType.Yeondal;
            if (gwang == 3) return JokboType.Samgwang;
            if (godori) return JokboType.Godori;
            if (dan) return JokboType.Dan;
            if (modum) return JokboType.Modum;
            if (maxSameMonth == 3) return JokboType.Ppeok;
            if (pairs >= 2) return JokboType.DuJjak;
            if (pairs == 1) return JokboType.Jjak;

            return JokboType.Kkeut;
        }
    }
}
