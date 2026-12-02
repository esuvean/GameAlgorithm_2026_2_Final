using System;
using System.Collections.Generic;

namespace Kkeutbal
{
    public enum ScoreStepKind { Base, AddKkeut, AddBae, MulBae }

    /// <summary>점수 계산 한 단계. 화면에서 하나씩 튀어오르는 연출에 쓰입니다.</summary>
    public sealed class ScoreStep
    {
        public ScoreStepKind Kind;
        public float Amount;
        public int CardIndex = -1;      // 낸 카드 중 몇 번째 카드에서 나온 점수인지
        public int CharmIndex = -1;     // 부적 칸 몇 번째에서 나온 점수인지
        public string Text;
    }

    /// <summary>점수를 계산할 때 필요한 상황 정보.</summary>
    public sealed class ScoreContext
    {
        public IReadOnlyList<CharmData> Charms = new List<CharmData>();
        public CharmData SealedCharm;
        public bool IsLastHand;
        public BossType Boss;
    }

    /// <summary>점수 계산 결과: 점수 = 끗 × 배</summary>
    public sealed class ScoreBreakdown
    {
        public JokboResult Jokbo;
        public float Kkeut;
        public float Bae;
        public readonly List<ScoreStep> Steps = new List<ScoreStep>();

        public long Total => (long)Math.Floor(Kkeut * Bae + 0.0001f);
    }

    /// <summary>
    /// 점수 계산기.
    ///   점수 = (족보 끗 + 낸 카드 끗 합 + 부적 끗) × (족보 배 + 부적 배) × 부적 곱배
    /// 계산 순서 (원작과 같은 흐름):
    ///   1) 족보 기본 끗·배
    ///   2) 낸 카드를 왼쪽부터 1장씩: 카드 끗 → 그 카드에 반응하는 부적
    ///   3) 손 전체에 반응하는 부적 (부적 칸 왼쪽부터)
    ///   4) 시너지 보너스 (같은 기운 3개 ×2, 사계절 ×3)
    /// </summary>
    public sealed class ScoreCalculator
    {
        private readonly IJokboEvaluator evaluator;
        private readonly CharmSynergyCalculator synergyCalculator = new CharmSynergyCalculator();

        public ScoreCalculator(IJokboEvaluator evaluator)
        {
            this.evaluator = evaluator;
        }

        public ScoreBreakdown Calculate(IReadOnlyList<HwatuCard> played, ScoreContext context)
        {
            ScoreBreakdown result = new ScoreBreakdown();
            JokboResult jokbo = evaluator.Evaluate(played);
            result.Jokbo = jokbo;
            result.Kkeut = jokbo.BaseKkeut;
            result.Bae = jokbo.BaseBae;
            result.Steps.Add(new ScoreStep { Kind = ScoreStepKind.Base, Amount = 0, Text = jokbo.Name });

            if (played == null || played.Count == 0) return result;

            IReadOnlyList<CharmData> charms = context?.Charms ?? new List<CharmData>();
            CharmData sealedCharm = context?.SealedCharm;
            CharmSynergyResult synergy = synergyCalculator.Calculate(charms, sealedCharm);

            // 2) 카드 1장씩
            for (int i = 0; i < played.Count; i++)
            {
                HwatuCard card = played[i];
                int cardKkeut = card.Kkeut;

                if (context != null && context.Boss == BossType.OneEye && card.Type == CardType.Gwang)
                    cardKkeut = 0;      // 외눈 도깨비: 광 끗 0

                AddKkeut(result, cardKkeut, i, -1);

                for (int c = 0; c < charms.Count; c++)
                {
                    CharmData charm = charms[c];
                    if (charm == null || charm == sealedCharm) continue;
                    float scale = synergy.EffectScale(charm.Tag);

                    switch (charm.Effect)
                    {
                        case CharmEffect.TtiKkeut:
                            if (card.Type == CardType.Tti) AddKkeut(result, charm.Amount * scale, i, c);
                            break;
                        case CharmEffect.PiKkeut:
                            if (card.Type == CardType.Pi) AddKkeut(result, charm.Amount * scale, i, c);
                            break;
                        case CharmEffect.SeasonKkeut:
                            if (card.Season == charm.Season) AddKkeut(result, charm.Amount * scale, i, c);
                            break;
                        case CharmEffect.GwangBae:
                            if (card.Type == CardType.Gwang) AddBae(result, charm.Amount * scale, i, c);
                            break;
                    }
                }
            }

            // 3) 손 전체에 반응하는 부적
            for (int c = 0; c < charms.Count; c++)
            {
                CharmData charm = charms[c];
                if (charm == null || charm == sealedCharm) continue;
                float scale = synergy.EffectScale(charm.Tag);

                switch (charm.Effect)
                {
                    case CharmEffect.PairBae:
                        if (jokbo.Type == JokboType.Jjak || jokbo.Type == JokboType.DuJjak)
                            AddBae(result, charm.Amount * scale, -1, c);
                        break;
                    case CharmEffect.GodoriDouble:
                        if (jokbo.Type == JokboType.Godori)
                            MulBae(result, ScaledMultiplier(charm.Amount, scale), -1, c);
                        break;
                    case CharmEffect.BaeMultiply:
                        MulBae(result, ScaledMultiplier(charm.Amount, scale), -1, c);
                        break;
                    case CharmEffect.LastHandTriple:
                        if (context != null && context.IsLastHand)
                            MulBae(result, ScaledMultiplier(charm.Amount, scale), -1, c);
                        break;
                }
            }

            // 4) 시너지 보너스
            foreach (CharmTag tag in synergy.TripleTags())
            {
                result.Bae *= 2f;
                result.Steps.Add(new ScoreStep
                {
                    Kind = ScoreStepKind.MulBae, Amount = 2f,
                    Text = $"{CharmData.TagShortName(tag)} 기운 셋! ×2 배"
                });
            }

            if (synergy.FourSeasons)
            {
                result.Bae *= 3f;
                result.Steps.Add(new ScoreStep { Kind = ScoreStepKind.MulBae, Amount = 3f, Text = "사계절! ×3 배" });
            }

            return result;
        }

        /// <summary>곱하기 효과에 시너지 1.5배 적용: ×2 → ×2.5 (늘어나는 부분만 1.5배)</summary>
        private static float ScaledMultiplier(float baseMultiplier, float scale) => 1f + (baseMultiplier - 1f) * scale;

        private static void AddKkeut(ScoreBreakdown result, float amount, int cardIndex, int charmIndex)
        {
            if (amount <= 0f && charmIndex >= 0) return;
            result.Kkeut += amount;
            result.Steps.Add(new ScoreStep
            {
                Kind = ScoreStepKind.AddKkeut, Amount = amount, CardIndex = cardIndex, CharmIndex = charmIndex,
                Text = "+" + FormatNumber(amount) + " 끗"
            });
        }

        private static void AddBae(ScoreBreakdown result, float amount, int cardIndex, int charmIndex)
        {
            result.Bae += amount;
            result.Steps.Add(new ScoreStep
            {
                Kind = ScoreStepKind.AddBae, Amount = amount, CardIndex = cardIndex, CharmIndex = charmIndex,
                Text = "+" + FormatNumber(amount) + " 배"
            });
        }

        private static void MulBae(ScoreBreakdown result, float multiplier, int cardIndex, int charmIndex)
        {
            result.Bae *= multiplier;
            result.Steps.Add(new ScoreStep
            {
                Kind = ScoreStepKind.MulBae, Amount = multiplier, CardIndex = cardIndex, CharmIndex = charmIndex,
                Text = "×" + FormatNumber(multiplier) + " 배"
            });
        }

        public static string FormatNumber(float value)
        {
            return Math.Abs(value - Math.Round(value)) < 0.01f ? ((int)Math.Round(value)).ToString() : value.ToString("0.##");
        }
    }
}
