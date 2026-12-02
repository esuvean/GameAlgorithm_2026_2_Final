using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>훈수 결과: 추천 카드 위치, 예상 점수, 살펴본 조합 수.</summary>
    public sealed class HunsuResult
    {
        public readonly List<int> Indices = new List<int>();
        public ScoreBreakdown Best;
        public int Explored;
    }

    public interface IHunsuAdvisor
    {
        HunsuResult FindBest(IReadOnlyList<HwatuCard> hand, ScoreContext context);
    }

    /// <summary>
    /// 훈수꾼.  [7강 백트래킹 / 9강 BestHandAdvisor]
    /// 손패 8장 중 1~5장을 고르는 모든 조합을 재귀로 탐색합니다.
    ///   고르기(Add) → 다음 카드부터 재귀 → 되돌리기(RemoveAt)
    /// 5장을 골랐으면 더 깊이 들어가지 않습니다 (가지치기).
    /// 조합 수 = 8C1 + 8C2 + 8C3 + 8C4 + 8C5 = 8 + 28 + 56 + 70 + 56 = 218가지
    /// 부적·도깨비 규칙까지 넣은 "실제 점수"로 비교하므로 족보만 보는 것보다 정확합니다.
    /// </summary>
    public sealed class HunsuAdvisor : IHunsuAdvisor
    {
        private const int MaxPlay = 5;
        private readonly ScoreCalculator calculator;

        private IReadOnlyList<HwatuCard> hand;
        private ScoreContext context;
        private HunsuResult result;
        private long bestTotal;
        private readonly List<int> selectedIndices = new List<int>();
        private readonly List<HwatuCard> selectedCards = new List<HwatuCard>();

        public HunsuAdvisor(ScoreCalculator calculator)
        {
            this.calculator = calculator;
        }

        public HunsuResult FindBest(IReadOnlyList<HwatuCard> targetHand, ScoreContext targetContext)
        {
            // 1) 상태 초기화
            hand = targetHand;
            context = targetContext;
            result = new HunsuResult();
            bestTotal = -1;
            selectedIndices.Clear();
            selectedCards.Clear();

            if (hand == null || hand.Count == 0) return result;

            // 2) 0번 카드부터 탐색 시작
            Search(0);
            return result;
        }

        private void Search(int start)
        {
            // 지금까지 고른 카드가 있으면 점수를 계산해 최고 기록과 비교
            if (selectedCards.Count > 0)
            {
                result.Explored++;
                ScoreBreakdown score = calculator.Calculate(selectedCards, context);

                // 점수가 더 높거나, 같으면 더 적은 카드로 만든 조합을 고릅니다.
                if (score.Total > bestTotal ||
                    (score.Total == bestTotal && selectedCards.Count < result.Indices.Count))
                {
                    bestTotal = score.Total;
                    result.Best = score;
                    result.Indices.Clear();
                    result.Indices.AddRange(selectedIndices);
                }
            }

            // 가지치기: 5장을 다 골랐으면 더 내려가지 않습니다.
            if (selectedCards.Count == MaxPlay) return;

            for (int i = start; i < hand.Count; i++)
            {
                // 고르기
                selectedIndices.Add(i);
                selectedCards.Add(hand[i]);

                // 다음 카드부터 재귀 탐색
                Search(i + 1);

                // 되돌리기 (백트래킹)
                selectedIndices.RemoveAt(selectedIndices.Count - 1);
                selectedCards.RemoveAt(selectedCards.Count - 1);
            }
        }
    }
}
