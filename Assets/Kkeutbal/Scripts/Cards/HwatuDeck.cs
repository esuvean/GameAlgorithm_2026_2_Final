using System;
using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>
    /// 화투 덱.  [2강 Stack]
    /// 교수님 6강 PokerDeck(List + drawIndex)을 Stack으로 바꿨습니다.
    ///   - 뽑을 더미(drawPile): 섞은 카드를 Push → 맨 위부터 Pop  (LIFO)
    ///   - 버린 더미(discardPile): 낸 카드/버린 카드를 Push
    /// 판이 끝나면 내가 가진 카드 전체(owned)를 다시 섞어서 새로 쌓습니다.
    /// </summary>
    public sealed class HwatuDeck
    {
        private readonly List<HwatuCard> owned = new List<HwatuCard>();       // 강화된 카드까지 포함한 내 카드 전체
        private readonly Stack<HwatuCard> drawPile = new Stack<HwatuCard>();
        private readonly Stack<HwatuCard> discardPile = new Stack<HwatuCard>();
        private readonly Random random;

        public IReadOnlyList<HwatuCard> Owned => owned;
        public int DrawCount => drawPile.Count;
        public int DiscardCount => discardPile.Count;
        public int TotalCount => owned.Count;

        public HwatuDeck(int seed)
        {
            random = new Random(seed);
            owned.AddRange(CardDatabase.CreateFullDeck());
        }

        /// <summary>판 시작: 버린 더미를 비우고 전체 카드를 섞어 뽑을 더미에 쌓습니다.</summary>
        public void ResetForRound()
        {
            drawPile.Clear();
            discardPile.Clear();

            List<HwatuCard> shuffled = new List<HwatuCard>(owned);

            // Fisher–Yates 셔플: 아직 섞지 않은 범위에서 하나를 골라 뒤와 교환 - O(n)
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            foreach (HwatuCard card in shuffled)
                drawPile.Push(card);
        }

        /// <summary>맨 위 카드 1장 뽑기 - O(1)</summary>
        public bool TryDraw(out HwatuCard card)
        {
            if (drawPile.Count == 0)
            {
                card = null;
                return false;
            }

            card = drawPile.Pop();
            return true;
        }

        /// <summary>낸 카드·버린 카드를 버린 더미 위에 쌓기 - O(1)</summary>
        public void Discard(HwatuCard card)
        {
            if (card != null)
                discardPile.Push(card);
        }

        /// <summary>덱 보기 화면용: 아직 뽑을 더미에 남은 카드들 (HashSet으로 O(1) 확인)</summary>
        public HashSet<HwatuCard> GetDrawPileSet() => new HashSet<HwatuCard>(drawPile);

        /// <summary>조건에 맞는 내 카드 중 하나를 무작위로 고릅니다. (장터 강화 상품용)</summary>
        public HwatuCard PickRandomOwned(Func<HwatuCard, bool> filter)
        {
            List<HwatuCard> candidates = new List<HwatuCard>();
            foreach (HwatuCard card in owned)
                if (filter == null || filter(card))
                    candidates.Add(card);

            return candidates.Count == 0 ? null : candidates[random.Next(candidates.Count)];
        }

        public int NextRandom(int maxExclusive) => random.Next(maxExclusive);
    }
}
