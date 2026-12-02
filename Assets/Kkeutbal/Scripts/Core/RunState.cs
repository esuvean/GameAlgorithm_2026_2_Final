using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>
    /// 한 번의 도전(1고개 ~ 3고개) 동안 유지되는 모든 상태.
    /// 화면(UI)과 분리해 두어서 규칙만 따로 확인하기 쉽습니다.
    /// </summary>
    public sealed class RunState
    {
        public int Ante = 1;                // 고개 1~3
        public int Blind;                   // 0 작은 판, 1 큰 판, 2 도깨비 판
        public int Coins = GameConfig.StartCoins;
        public readonly HwatuDeck Deck;
        public readonly List<CharmData> Charms = new List<CharmData>();
        public CharmData SealedCharm;

        // 판 상태
        public int HandsLeft;
        public int DiscardsLeft;
        public int HunsuLeft;
        public long RoundScore;
        public int Target;
        public BossType Boss;

        // 기록
        public long BestHandScore;
        public string BestHandName = "-";
        public int RoundsWon;
        public int HandsPlayed;
        public readonly Dictionary<JokboType, int> JokboPlayCount = new Dictionary<JokboType, int>();

        public RunState(int seed)
        {
            Deck = new HwatuDeck(seed);
        }

        public bool IsBossBlind => Blind == GameConfig.BlindsPerAnte - 1;
        public bool IsFinalBlind => Ante == GameConfig.Antes && IsBossBlind;
        public bool HasCharm(string key) => Charms.Exists(charm => charm.Key == key);
        public bool CharmSlotsFull => Charms.Count >= GameConfig.CharmSlots;

        /// <summary>판 시작 준비.</summary>
        public void BeginRound()
        {
            Target = GameConfig.Target(Ante, Blind);
            Boss = IsBossBlind ? BossRule.ForAnte(Ante) : BossType.None;
            HandsLeft = GameConfig.Hands;
            DiscardsLeft = GameConfig.Discards;
            HunsuLeft = GameConfig.HunsuPerRound;
            RoundScore = 0;
            SealedCharm = null;

            if (Boss == BossType.Prankster)
            {
                HandsLeft = 5;
                DiscardsLeft = 0;
            }

            if (Boss == BossType.Chief)
            {
                CharmSynergyResult synergy = new CharmSynergyCalculator().Calculate(Charms, null);
                SealedCharm = BossRule.SelectSealTarget(Charms, synergy);
            }

            Deck.ResetForRound();
        }

        /// <summary>다음 판으로 이동. 도깨비 판 다음은 다음 고개.</summary>
        public void AdvanceBlind()
        {
            SealedCharm = null;
            Blind++;
            if (Blind >= GameConfig.BlindsPerAnte)
            {
                Blind = 0;
                Ante++;
            }
        }

        public void RecordJokbo(JokboType type, long score, string name)
        {
            JokboPlayCount.TryGetValue(type, out int count);
            JokboPlayCount[type] = count + 1;
            HandsPlayed++;

            if (score > BestHandScore)
            {
                BestHandScore = score;
                BestHandName = name;
            }
        }
    }
}
