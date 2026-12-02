namespace Kkeutbal
{
    /// <summary>화투 카드 종류. 숫자가 클수록 귀한 카드입니다.</summary>
    public enum CardType { Pi = 0, Tti = 1, Yeol = 2, Gwang = 3 }

    /// <summary>띠 카드의 종류 (홍단·청단·초단 족보 판정에 사용).</summary>
    public enum TtiKind { None, Hong, Cheong, Cho, Bi }

    /// <summary>계절: 1~3월 봄, 4~6월 여름, 7~9월 가을, 10~12월 겨울.</summary>
    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    /// <summary>
    /// 화투 카드 1장.
    /// 교수님 6강 CardData(rank, suit)를 화투에 맞게 바꾼 것입니다.
    ///   rank → Month(1~12월), suit → Type(광/열끗/띠/피)
    /// 장터에서 강화(금박, 덧칠)할 수 있도록 class로 만들었습니다.
    /// </summary>
    public sealed class HwatuCard
    {
        public static readonly string[] MonthNames =
        {
            "송학", "매조", "벚꽃", "흑싸리", "난초", "모란", "홍싸리", "공산", "국화", "단풍", "오동", "비"
        };

        public int Id { get; }                  // 0~47 (그림 번호와 같음)
        public int Month { get; }               // 1~12
        public CardType Type { get; private set; }
        public TtiKind Tti { get; private set; }
        public bool IsSsangPi { get; }          // 쌍피: 피 2장 값
        public int GildBonus { get; private set; }   // 금박 강화로 얻은 추가 끗
        public bool Painted { get; private set; }    // 덧칠 강화 여부

        public HwatuCard(int id, int month, CardType type, TtiKind tti, bool ssangPi)
        {
            Id = id;
            Month = month;
            Type = type;
            Tti = tti;
            IsSsangPi = ssangPi;
        }

        /// <summary>카드 종류별 기본 끗 (광 10, 열끗 7, 띠 5, 피 2).</summary>
        public static int BaseKkeut(CardType type)
        {
            switch (type)
            {
                case CardType.Gwang: return 10;
                case CardType.Yeol: return 7;
                case CardType.Tti: return 5;
                default: return 2;
            }
        }

        /// <summary>이 카드를 냈을 때 더해지는 끗. 쌍피는 피 2장 값.</summary>
        public int Kkeut => BaseKkeut(Type) * (IsSsangPi && Type == CardType.Pi ? 2 : 1) + GildBonus;

        public Season Season => (Season)((Month - 1) / 3);

        public string MonthName => MonthNames[Month - 1];

        public string TypeName
        {
            get
            {
                switch (Type)
                {
                    case CardType.Gwang: return "광";
                    case CardType.Yeol: return "열끗";
                    case CardType.Tti: return TtiName(Tti);
                    default: return IsSsangPi ? "쌍피" : "피";
                }
            }
        }

        public string DisplayName => $"{Month}월 {MonthName} {TypeName}";

        public static string TtiName(TtiKind kind)
        {
            switch (kind)
            {
                case TtiKind.Hong: return "홍단";
                case TtiKind.Cheong: return "청단";
                case TtiKind.Cho: return "초단";
                case TtiKind.Bi: return "비띠";
                default: return "띠";
            }
        }

        public static string TypeShortName(CardType type)
        {
            switch (type)
            {
                case CardType.Gwang: return "광";
                case CardType.Yeol: return "열끗";
                case CardType.Tti: return "띠";
                default: return "피";
            }
        }

        // ------------------------------------------------------------ 장터 강화

        /// <summary>금박: 이 카드의 끗 +20.</summary>
        public void Gild() => GildBonus += 20;

        public bool CanPaint => Type != CardType.Gwang;

        /// <summary>덧칠: 카드 종류를 한 단계 올립니다. 피 → 띠 → 열끗 → 광</summary>
        public bool Paint()
        {
            if (!CanPaint) return false;
            Type = Type + 1;
            Tti = TtiKind.None;     // 덧칠한 띠는 단(홍·청·초) 족보에는 들어가지 않습니다.
            Painted = true;
            return true;
        }
    }
}
