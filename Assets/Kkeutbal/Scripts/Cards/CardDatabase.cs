using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>
    /// 화투 48장 정의서.  [3강 Dictionary &amp; Hash]
    /// 카드 번호(Key)로 카드 정보(Value)를 O(1)에 찾을 수 있도록 Dictionary에 보관합니다.
    /// 번호 순서: 1월부터 12월까지, 각 달은 광 → 열끗 → 띠 → 피 순서입니다.
    /// (그림 파일 card_00 ~ card_47 과 같은 순서)
    /// </summary>
    public static class CardDatabase
    {
        private readonly struct CardDef
        {
            public readonly int month;
            public readonly CardType type;
            public readonly TtiKind tti;
            public readonly bool ssangPi;

            public CardDef(int month, CardType type, TtiKind tti, bool ssangPi)
            {
                this.month = month; this.type = type; this.tti = tti; this.ssangPi = ssangPi;
            }
        }

        // 광이 있는 달, 열끗이 있는 달, 달별 띠 종류
        private static readonly HashSet<int> GwangMonths = new HashSet<int> { 1, 3, 8, 11, 12 };
        private static readonly HashSet<int> YeolMonths = new HashSet<int> { 2, 4, 5, 6, 7, 8, 9, 10, 12 };
        private static readonly Dictionary<int, TtiKind> TtiMonths = new Dictionary<int, TtiKind>
        {
            { 1, TtiKind.Hong }, { 2, TtiKind.Hong }, { 3, TtiKind.Hong },
            { 4, TtiKind.Cho }, { 5, TtiKind.Cho }, { 7, TtiKind.Cho },
            { 6, TtiKind.Cheong }, { 9, TtiKind.Cheong }, { 10, TtiKind.Cheong },
            { 12, TtiKind.Bi },
        };

        private static readonly Dictionary<int, CardDef> defs = Build();

        public static int Count => defs.Count;

        private static Dictionary<int, CardDef> Build()
        {
            Dictionary<int, CardDef> result = new Dictionary<int, CardDef>();
            int id = 0;

            for (int month = 1; month <= 12; month++)
            {
                List<CardDef> monthCards = new List<CardDef>();

                if (GwangMonths.Contains(month))
                    monthCards.Add(new CardDef(month, CardType.Gwang, TtiKind.None, false));

                if (YeolMonths.Contains(month))
                    monthCards.Add(new CardDef(month, CardType.Yeol, TtiKind.None, false));

                if (TtiMonths.TryGetValue(month, out TtiKind tti))
                    monthCards.Add(new CardDef(month, CardType.Tti, tti, false));

                // 한 달은 항상 4장 - 남은 자리는 피로 채웁니다.
                while (monthCards.Count < 4)
                {
                    int slot = monthCards.Count;
                    bool ssang = (month == 11 && slot == 3) || month == 12;
                    monthCards.Add(new CardDef(month, CardType.Pi, TtiKind.None, ssang));
                }

                foreach (CardDef def in monthCards)
                    result.Add(id++, def);
            }

            return result;
        }

        public static HwatuCard Create(int id)
        {
            CardDef def = defs[id];
            return new HwatuCard(id, def.month, def.type, def.tti, def.ssangPi);
        }

        /// <summary>새 게임용 48장 한 벌.</summary>
        public static List<HwatuCard> CreateFullDeck()
        {
            List<HwatuCard> deck = new List<HwatuCard>(defs.Count);
            foreach (int id in defs.Keys)
                deck.Add(Create(id));
            return deck;
        }
    }
}
