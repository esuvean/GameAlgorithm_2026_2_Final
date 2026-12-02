using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>부적 시너지 계산 결과.</summary>
    public sealed class CharmSynergyResult
    {
        public readonly Dictionary<CharmTag, int> TagCounts = new Dictionary<CharmTag, int>();
        public bool FourSeasons;

        public int Count(CharmTag tag) => TagCounts.TryGetValue(tag, out int count) ? count : 0;

        /// <summary>같은 기운 2개 이상이면 그 기운 부적 효과 1.5배.</summary>
        public float EffectScale(CharmTag tag) => tag != CharmTag.None && Count(tag) >= 2 ? 1.5f : 1f;

        /// <summary>같은 태그 3개 이상인 태그 목록 (각각 배 ×2).</summary>
        public List<CharmTag> TripleTags()
        {
            List<CharmTag> tags = new List<CharmTag>();
            foreach (KeyValuePair<CharmTag, int> pair in TagCounts)
                if (pair.Key != CharmTag.None && pair.Value >= 3)
                    tags.Add(pair.Key);
            return tags;
        }

        /// <summary>화면에 보여줄 시너지 설명.</summary>
        public string Summary()
        {
            List<string> parts = new List<string>();

            foreach (KeyValuePair<CharmTag, int> pair in TagCounts)
            {
                if (pair.Key == CharmTag.None || pair.Value < 2) continue;
                string effect = pair.Value >= 3 ? "효과 1.5배 + 배 ×2" : "효과 1.5배";
                parts.Add($"{CharmData.TagShortName(pair.Key)} 기운 {pair.Value}개: {effect}");
            }

            if (FourSeasons) parts.Add("사계절: 배 ×3");

            return parts.Count == 0 ? "" : "시너지  " + string.Join("   ·   ", parts);
        }
    }

    /// <summary>
    /// 부적 시너지 계산기.  [10강 오토체스 SynergyCalculator]
    /// 교수님 코드처럼 (1) 무효 대상 제외 (2) 같은 이름은 한 번만 (3) 태그별 개수 집계 순서로 계산합니다.
    /// 시간 O(n), n = 부적 수(최대 5)
    /// </summary>
    public sealed class CharmSynergyCalculator
    {
        public CharmSynergyResult Calculate(IReadOnlyList<CharmData> charms, CharmData sealedCharm)
        {
            CharmSynergyResult result = new CharmSynergyResult();
            if (charms == null || charms.Count == 0) return result;

            HashSet<string> countedKeys = new HashSet<string>();
            HashSet<Season> seasons = new HashSet<Season>();

            foreach (CharmData charm in charms)
            {
                // 1) 도깨비에게 봉인된 부적은 시너지에서 제외
                if (charm == null || charm == sealedCharm) continue;

                // 2) 같은 부적은 한 번만 집계 (HashSet.Add 가 false면 이미 셈)
                if (!countedKeys.Add(charm.Key)) continue;

                // 3) 태그별 개수 기록
                result.TagCounts.TryGetValue(charm.Tag, out int current);
                result.TagCounts[charm.Tag] = current + 1;

                if (charm.IsSeasonCharm)
                    seasons.Add(charm.Season);
            }

            // 4) 봄·여름·가을·겨울 부적이 모두 있으면 사계절 (기운과 상관없이)
            result.FourSeasons = seasons.Count == 4;
            return result;
        }
    }
}
