using System.Collections.Generic;

namespace Kkeutbal
{
    public enum OfferKind { Charm, Gild, Paint }

    /// <summary>장터 진열 상품 1개.</summary>
    public sealed class ShopOffer
    {
        public OfferKind Kind;
        public CharmData Charm;         // Kind == Charm
        public HwatuCard Target;        // Kind == Gild / Paint
        public int Price;
        public bool Sold;

        public int Rarity => Kind == OfferKind.Charm ? Charm.Rarity : 1;
        public CharmTag Tag => Kind == OfferKind.Charm ? Charm.Tag : CharmTag.None;

        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case OfferKind.Charm: return Charm.Name;
                    case OfferKind.Gild: return "금박 입히기";
                    default: return "덧칠하기";
                }
            }
        }

        public string Description
        {
            get
            {
                switch (Kind)
                {
                    case OfferKind.Charm:
                        return $"{Charm.Description}\n<color=#C9A66B>{CharmData.TagShortName(Charm.Tag)} 기운 · {Charm.RarityName}</color>";
                    case OfferKind.Gild:
                        return $"{Target.DisplayName}\n끗 +20 (영구)";
                    default:
                        return $"{Target.DisplayName}\n{HwatuCard.TypeShortName(Target.Type)} → {HwatuCard.TypeShortName(Target.Type + 1)} (영구)";
                }
            }
        }
    }

    public enum BuyResult { Success, SoldOut, NotEnoughCoins, SlotsFull }

    /// <summary>
    /// 도깨비 장터.
    /// 진열: 부적 3개 + 카드 강화 1개. 이미 가진 부적은 HashSet으로 걸러 중복 진열을 막습니다. [3강 Hash]
    /// </summary>
    public sealed class ShopManager
    {
        private const int CharmOffers = 3;

        private readonly List<ShopOffer> offers = new List<ShopOffer>();
        private readonly ShopRecommender recommender = new ShopRecommender();

        public IReadOnlyList<ShopOffer> Offers => offers;
        public int RerollCost { get; private set; } = 1;
        public int RecommendedIndex { get; private set; } = -1;

        public void Open(RunState run)
        {
            RerollCost = 1;
            Generate(run);
        }

        public bool Reroll(RunState run)
        {
            if (run.Coins < RerollCost) return false;
            run.Coins -= RerollCost;
            RerollCost++;
            Generate(run);
            return true;
        }

        private void Generate(RunState run)
        {
            offers.Clear();

            // 1) 아직 없는 부적만 후보로 (HashSet으로 O(1) 확인)
            HashSet<string> ownedKeys = new HashSet<string>();
            foreach (CharmData charm in run.Charms)
                ownedKeys.Add(charm.Key);

            List<CharmData> pool = new List<CharmData>();
            foreach (CharmData charm in CharmDatabase.All)
                if (!ownedKeys.Contains(charm.Key))
                    pool.Add(charm);

            // 2) 후보 중 3개를 겹치지 않게 무작위로 뽑기
            for (int i = 0; i < CharmOffers && pool.Count > 0; i++)
            {
                int pick = run.Deck.NextRandom(pool.Count);
                offers.Add(new ShopOffer { Kind = OfferKind.Charm, Charm = pool[pick], Price = pool[pick].Price });
                pool.RemoveAt(pick);
            }

            // 3) 카드 강화 1개: 금박 또는 덧칠
            bool paint = run.Deck.NextRandom(2) == 0;
            HwatuCard target = paint
                ? run.Deck.PickRandomOwned(card => card.CanPaint)
                : run.Deck.PickRandomOwned(card => card.GildBonus < 40);

            if (target != null)
            {
                OfferKind kind = paint ? OfferKind.Paint : OfferKind.Gild;
                int price = paint ? (target.Type == CardType.Yeol ? 6 : 4) : 3;
                offers.Add(new ShopOffer { Kind = kind, Target = target, Price = price });
            }

            UpdateRecommendation(run);
        }

        public void UpdateRecommendation(RunState run)
        {
            RecommendedIndex = recommender.Recommend(offers, run.Charms);
        }

        public BuyResult Buy(int index, RunState run)
        {
            if (index < 0 || index >= offers.Count) return BuyResult.SoldOut;
            ShopOffer offer = offers[index];

            if (offer.Sold) return BuyResult.SoldOut;
            if (run.Coins < offer.Price) return BuyResult.NotEnoughCoins;
            if (offer.Kind == OfferKind.Charm && run.CharmSlotsFull) return BuyResult.SlotsFull;

            run.Coins -= offer.Price;
            offer.Sold = true;

            switch (offer.Kind)
            {
                case OfferKind.Charm: run.Charms.Add(offer.Charm); break;
                case OfferKind.Gild: offer.Target.Gild(); break;
                case OfferKind.Paint: offer.Target.Paint(); break;
            }

            UpdateRecommendation(run);
            return BuyResult.Success;
        }

        public static int SellPrice(CharmData charm) => System.Math.Max(1, charm.Price / 2);

        public void Sell(CharmData charm, RunState run)
        {
            if (charm == null || !run.Charms.Remove(charm)) return;
            run.Coins += SellPrice(charm);
            UpdateRecommendation(run);
        }
    }

    /// <summary>
    /// 장터 추천.  [11강 주문 우선순위 - OrderScheduler 방식의 선형 탐색]
    /// 첫 상품을 임시 최선으로 두고 나머지와 하나씩 비교합니다.
    ///   1. 지금 가진 부적과 같은 기운이 더 많다 (시너지)
    ///   2. 같으면 등급이 더 높다
    ///   3. 같으면 더 싸다
    ///   4. 다 같으면 앞 칸 상품
    /// 시간 O(n), 공간 O(1)
    /// </summary>
    public sealed class ShopRecommender
    {
        public int Recommend(IReadOnlyList<ShopOffer> offers, IReadOnlyList<CharmData> owned)
        {
            if (offers == null || offers.Count == 0) return -1;

            int bestIndex = -1;

            for (int i = 0; i < offers.Count; i++)
            {
                ShopOffer candidate = offers[i];
                if (candidate.Sold) continue;

                if (bestIndex < 0)
                {
                    bestIndex = i;
                    continue;
                }

                ShopOffer best = offers[bestIndex];
                int candidateSynergy = SynergyMatch(candidate, owned);
                int bestSynergy = SynergyMatch(best, owned);

                bool better =
                    candidateSynergy > bestSynergy ||
                    (candidateSynergy == bestSynergy && candidate.Rarity > best.Rarity) ||
                    (candidateSynergy == bestSynergy && candidate.Rarity == best.Rarity && candidate.Price < best.Price);

                if (better) bestIndex = i;
            }

            return bestIndex;
        }

        /// <summary>이 상품과 같은 기운의 부적을 몇 개 가지고 있는지</summary>
        private static int SynergyMatch(ShopOffer offer, IReadOnlyList<CharmData> owned)
        {
            if (offer.Tag == CharmTag.None || owned == null) return 0;

            int count = 0;
            foreach (CharmData charm in owned)
                if (charm.Tag == offer.Tag)
                    count++;
            return count;
        }
    }
}
