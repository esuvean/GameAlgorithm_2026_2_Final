using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>
    /// 부적 기운(오방색). 부적 12종이 4가지 기운에 3개씩 나뉩니다.
    /// 같은 기운 부적이 모이면 시너지가 켜집니다.
    /// </summary>
    public enum CharmTag { None, Cheong, Jeok, Hwang, Heuk }

    /// <summary>부적 효과 종류.</summary>
    public enum CharmEffect
    {
        GwangBae,        // 달맞이: 광 1장마다 배 +2
        TtiKkeut,        // 붉은 댕기: 띠 1장마다 끗 +15
        GodoriDouble,    // 새 모이: 고도리면 배 ×2
        PiKkeut,         // 빗자루: 피 1장마다 끗 +4 (피 2 → 6)
        SeasonKkeut,     // 계절 부적: 그 계절 카드 1장마다 끗 +10
        BaeMultiply,     // 방망이: 배 ×1.5
        PairBae,         // 쌍가락지: 짝·두짝이면 배 +4
        WinCoins,        // 복주머니: 판 승리 시 엽전 +3
        LastHandTriple   // 깨진 거울: 마지막 내기에서 배 ×3
    }

    /// <summary>부적 1종의 정보. (원작의 조커)</summary>
    public sealed class CharmData
    {
        public string Key;
        public string Name;
        public string Hanja;
        public CharmTag Tag;
        public CharmEffect Effect;
        public Season Season;       // SeasonKkeut 전용
        public float Amount;        // 효과 수치
        public int Price;
        public int Rarity;          // 1 일반, 2 희귀
        public string Description;

        public string RarityName => Rarity >= 2 ? "희귀" : "일반";

        public static string TagName(CharmTag tag)
        {
            switch (tag)
            {
                case CharmTag.Cheong: return "청(푸른 기운)";
                case CharmTag.Jeok: return "적(붉은 기운)";
                case CharmTag.Hwang: return "황(누런 기운)";
                case CharmTag.Heuk: return "흑(검은 기운)";
                default: return "없음";
            }
        }

        public static string TagShortName(CharmTag tag)
        {
            switch (tag)
            {
                case CharmTag.Cheong: return "청";
                case CharmTag.Jeok: return "적";
                case CharmTag.Hwang: return "황";
                case CharmTag.Heuk: return "흑";
                default: return "";
            }
        }

        public bool IsSeasonCharm => Effect == CharmEffect.SeasonKkeut;
    }

    /// <summary>
    /// 부적 12종 도감.  [3강 Dictionary]
    /// 이름(Key) → 부적 정보(Value) 로 O(1)에 찾습니다.
    /// </summary>
    public static class CharmDatabase
    {
        private static readonly Dictionary<string, CharmData> byKey = new Dictionary<string, CharmData>();
        private static readonly List<CharmData> all = new List<CharmData>();

        public static IReadOnlyList<CharmData> All => all;

        static CharmDatabase()
        {
            // 청(푸른 기운): 자연
            AddSeason("spring", "봄바람 부채", "春", CharmTag.Cheong, Season.Spring, "1~3월 카드 1장마다 끗 +10");
            AddSeason("summer", "여름 모기장", "夏", CharmTag.Cheong, Season.Summer, "4~6월 카드 1장마다 끗 +10");
            Add("bird", "새 모이 주머니", "鳥", CharmTag.Cheong, CharmEffect.GodoriDouble, 2, 7, 2, "고도리를 완성하면 배 ×2");
            // 적(붉은 기운): 정열
            Add("ribbon", "붉은 댕기", "紅", CharmTag.Jeok, CharmEffect.TtiKkeut, 15, 5, 1, "낸 띠 1장마다 끗 +15");
            AddSeason("autumn", "가을 단풍잎", "秋", CharmTag.Jeok, Season.Autumn, "7~9월 카드 1장마다 끗 +10");
            Add("rings", "쌍가락지", "雙", CharmTag.Jeok, CharmEffect.PairBae, 4, 5, 1, "짝·두짝일 때 배 +4");
            // 황(누런 기운): 재물
            Add("moon", "달맞이 부적", "月", CharmTag.Hwang, CharmEffect.GwangBae, 2, 6, 2, "낸 광 1장마다 배 +2");
            Add("pouch", "복주머니", "福", CharmTag.Hwang, CharmEffect.WinCoins, 3, 6, 1, "판을 이길 때 엽전 +3");
            Add("broom", "싹쓸이 빗자루", "掃", CharmTag.Hwang, CharmEffect.PiKkeut, 4, 4, 1, "낸 피 1장마다 끗 +4");
            // 흑(검은 기운): 도깨비
            Add("club", "도깨비 방망이", "鬼", CharmTag.Heuk, CharmEffect.BaeMultiply, 1.5f, 8, 2, "배 ×1.5");
            Add("mirror", "깨진 거울", "鏡", CharmTag.Heuk, CharmEffect.LastHandTriple, 3, 7, 2, "마지막 내기에서 배 ×3");
            AddSeason("winter", "겨울 화로", "冬", CharmTag.Heuk, Season.Winter, "10~12월 카드 1장마다 끗 +10");
        }

        private static void Add(string key, string name, string hanja, CharmTag tag, CharmEffect effect,
            float amount, int price, int rarity, string description)
        {
            CharmData data = new CharmData
            {
                Key = key, Name = name, Hanja = hanja, Tag = tag, Effect = effect,
                Amount = amount, Price = price, Rarity = rarity, Description = description
            };
            byKey.Add(key, data);
            all.Add(data);
        }

        private static void AddSeason(string key, string name, string hanja, CharmTag tag, Season season, string description)
        {
            Add(key, name, hanja, tag, CharmEffect.SeasonKkeut, 10, 4, 1, description);
            byKey[key].Season = season;
        }

        public static CharmData Get(string key) => byKey.TryGetValue(key, out CharmData data) ? data : null;
    }
}
