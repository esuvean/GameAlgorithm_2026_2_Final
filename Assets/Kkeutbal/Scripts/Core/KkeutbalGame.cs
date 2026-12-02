using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kkeutbal
{
    public enum GameState { Title, BlindIntro, Playing, Busy, RoundWon, Shop, GameOver, Ending }

    /// <summary>
    /// 끗발 게임 진행 관리자. (교수님 6강 AlgorithmPokerGame 역할)
    ///   타이틀 → 판 소개 → 판(내기·버리기) → 승리 → 장터 → 다음 판 … → 엔딩 / 게임 오버
    /// 규칙 계산은 RunState·JokboEvaluator·ScoreCalculator 등이 맡고,
    /// 이 클래스는 순서 진행과 화면 연출만 맡습니다.
    /// </summary>
    public sealed partial class KkeutbalGame : MonoBehaviour
    {
        // 알고리즘 담당 객체들
        private IJokboEvaluator evaluator;
        private ScoreCalculator calculator;
        private IHunsuAdvisor advisor;
        private readonly CharmSynergyCalculator synergyCalculator = new CharmSynergyCalculator();
        private readonly ShopManager shop = new ShopManager();
        private readonly ScoreSequencer sequencer = new ScoreSequencer();

        private RunState run;
        private GameState state = GameState.Title;
        private AudioManager audioManager;

        // 카드
        private readonly List<CardView> hand = new List<CardView>();
        private readonly HashSet<CardView> selected = new HashSet<CardView>();   // [3강 Hash] 선택 여부 O(1)
        private readonly List<CardView> played = new List<CardView>();
        private readonly Queue<HwatuCard> dealQueue = new Queue<HwatuCard>();    // [2강 Queue] 뽑은 순서대로 손패에 넣기
        private bool sortByType;

        private const float StepDelay = 0.2f;

        // ------------------------------------------------------------------ 시작

        private void Awake()
        {
            Application.targetFrameRate = 60;
            evaluator = new JokboEvaluator();
            calculator = new ScoreCalculator(evaluator);
            advisor = new HunsuAdvisor(calculator);
            audioManager = gameObject.AddComponent<AudioManager>();

            BuildUI();
            ShowTitle();
        }

        private void Start()
        {
            audioManager.PlayMusic();
        }

        private void Update()
        {
            UpdateToast();
            UpdatePinnedTooltip();
            UpdateTooltipPosition();
            UpdateRotateNotice();
            HandleKeyboard();
        }

        private void HandleKeyboard()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame) CloseTopPopup();
            if (kb.mKey.wasPressedThisFrame) ToggleMute();
            if (run == null) return;

            if (kb.jKey.wasPressedThisFrame && state != GameState.Title) ToggleJokboTable();
            if (kb.dKey.wasPressedThisFrame && state != GameState.Title) ToggleDeckView();

            if (state != GameState.Playing || jokboPanel.activeSelf || deckPanel.activeSelf) return;

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) OnPlayClicked();
            if (kb.backspaceKey.wasPressedThisFrame) OnDiscardClicked();
            if (kb.hKey.wasPressedThisFrame) OnHunsuClicked();

            Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8 };
            for (int i = 0; i < digits.Length && i < hand.Count; i++)
                if (kb[digits[i]].wasPressedThisFrame) OnCardClicked(hand[i]);
        }

        private void ToggleJokboTable()
        {
            if (jokboPanel.activeSelf) jokboPanel.SetActive(false);
            else ShowJokboTable();
        }

        private void ToggleDeckView()
        {
            if (deckPanel.activeSelf) deckPanel.SetActive(false);
            else ShowDeckView();
        }

        private void ToggleMute()
        {
            audioManager.ToggleMute();
            if (run != null) RefreshHud();
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ 화면 전환

        private void ShowTitle()
        {
            StopAllCoroutines();
            state = GameState.Title;
            ClearTable();
            HideAllOverlays();
            gameLayer.gameObject.SetActive(false);
            titlePanel.SetActive(true);
            audioManager.Play("button");
        }

        private void StartRun()
        {
            StopAllCoroutines();
            run = new RunState(Environment.TickCount);
            ClearTable();
            HideAllOverlays();
            gameLayer.gameObject.SetActive(true);
            actionBar.SetActive(true);
            audioManager.Play("coin");
            ShowBlindIntro();
        }

        private void ShowBlindIntro()
        {
            state = GameState.BlindIntro;
            shopPanel.SetActive(false);
            actionBar.SetActive(true);
            RefreshHud();
            BuildBlindIntro();
            blindPanel.SetActive(true);
            if (run.IsBossBlind) audioManager.Play("boss", 0.8f);
        }

        private void StartRound()
        {
            blindPanel.SetActive(false);
            run.BeginRound();
            ClearTable();
            state = GameState.Busy;
            SetScoreBoxes(0, 0);
            jokboText.text = "";
            RefreshHud();

            if (run.Boss != BossType.None)
            {
                string msg = $"{BossRule.Name(run.Boss)} 등장! {BossRule.Description(run.Boss)}";
                if (run.SealedCharm != null) msg = $"대장 도깨비가 [{run.SealedCharm.Name}]을(를) 봉인했다!";
                Toast(msg, 4f);
                audioManager.Play("boss", 0.6f);
            }
            else
            {
                Toast($"{GameConfig.BlindName(run.Blind)} 시작! 목표 {run.Target:N0}끗");
            }

            StartCoroutine(DealThenPlay());
        }

        private IEnumerator DealThenPlay()
        {
            yield return DealRoutine();
            state = GameState.Playing;
            UpdatePreview();
            RefreshHud();
        }

        // ------------------------------------------------------------------ 카드 나눠주기

        /// <summary>손패가 8장이 될 때까지 덱(Stack)에서 Pop → 대기열(Queue)에 넣고, 순서대로 꺼내 손패에 놓습니다.</summary>
        private IEnumerator DealRoutine()
        {
            while (hand.Count + dealQueue.Count < GameConfig.HandSize && run.Deck.TryDraw(out HwatuCard card))
                dealQueue.Enqueue(card);

            while (dealQueue.Count > 0)
            {
                HwatuCard card = dealQueue.Dequeue();
                CardView view = CardView.Create(cardLayer, card, DeckPos);
                view.TargetRot = -30f;
                view.Clicked = OnCardClicked;
                view.HoverChanged = OnCardHover;
                view.LongPressed = OnCardLongPressed;
                hand.Add(view);
                SortHand();
                LayoutHand();
                audioManager.Play("card_draw", 0.7f, UnityEngine.Random.Range(0.9f, 1.1f));
                deckCountText.text = $"덱 {run.Deck.DrawCount} / {run.Deck.TotalCount}";
                yield return new WaitForSecondsRealtime(0.07f);
            }
        }

        private void SortHand()
        {
            List<CardView> sorted = sortByType
                ? hand.OrderByDescending(v => v.Card.Type).ThenBy(v => v.Card.Month).ThenBy(v => v.Card.Id).ToList()
                : hand.OrderBy(v => v.Card.Month).ThenByDescending(v => v.Card.Type).ThenBy(v => v.Card.Id).ToList();
            hand.Clear();
            hand.AddRange(sorted);
        }

        private void SetSort(bool byType)
        {
            sortByType = byType;
            SortHand();
            LayoutHand();
            audioManager.Play("button");
            RefreshHud();
        }

        /// <summary>손패를 부채꼴로 펼쳐 놓습니다.</summary>
        private void LayoutHand()
        {
            int n = hand.Count;
            float spacing = n <= 1 ? 0 : Mathf.Min(165f, 1180f / (n - 1));
            float mid = (n - 1) / 2f;

            for (int i = 0; i < n; i++)
            {
                float offset = i - mid;
                CardView v = hand[i];
                v.TargetPos = HandCenter + new Vector2(offset * spacing, -offset * offset * 2.2f);
                v.TargetRot = -offset * 1.6f;
                v.TargetScale = 1f;
                v.Rect.SetSiblingIndex(i);
            }
        }

        private void LayoutPlayed()
        {
            int n = played.Count;
            float mid = (n - 1) / 2f;
            for (int i = 0; i < n; i++)
            {
                played[i].TargetPos = PlayCenter + new Vector2((i - mid) * 165f, 0);
                played[i].TargetRot = 0f;
                played[i].TargetScale = 1f;
            }
        }

        private void ClearTable()
        {
            foreach (CardView v in hand) if (v != null) Destroy(v.gameObject);
            foreach (CardView v in played) if (v != null) Destroy(v.gameObject);
            hand.Clear();
            played.Clear();
            selected.Clear();
            dealQueue.Clear();
            sequencer.Clear();
            if (playJokboText != null) playJokboText.text = "";
            HideTooltip();
        }

        // ------------------------------------------------------------------ 고르기

        private List<CardView> SelectedInHandOrder() => hand.Where(v => selected.Contains(v)).ToList();

        private void OnCardClicked(CardView view)
        {
            if (state != GameState.Playing || view == null || !hand.Contains(view)) return;

            if (selected.Contains(view))
            {
                selected.Remove(view);
                view.SetSelected(false);
            }
            else
            {
                if (selected.Count >= GameConfig.MaxPlay)
                {
                    view.Shake();
                    Toast("한 번에 5장까지만 낼 수 있어요");
                    return;
                }

                selected.Add(view);
                view.SetSelected(true);
            }

            audioManager.Play("card_select", 0.8f, view.Selected ? 1.1f : 0.9f);
            UpdatePreview();
        }

        /// <summary>고른 카드로 어떤 족보가 되는지 미리 보여 줍니다.</summary>
        private void UpdatePreview()
        {
            if (selected.Count == 0)
            {
                jokboText.text = state == GameState.Playing ? "카드를 골라 보세요" : "";
                SetScoreBoxes(0, 0);
            }
            else
            {
                List<HwatuCard> cards = SelectedInHandOrder().Select(v => v.Card).ToList();
                JokboResult preview = evaluator.Evaluate(cards);
                bool hidden = SelectedInHandOrder().Any(v => v.FaceDown);
                jokboText.text = hidden ? "??? (뒤집힌 카드)" : preview.Name;
                if (hidden) SetScoreBoxes(0, 0);
                else SetScoreBoxes(preview.BaseKkeut, preview.BaseBae);
            }

            RefreshHud();
        }

        private ScoreContext MakeContext(bool isLastHand)
        {
            return new ScoreContext
            {
                Charms = run.Charms,
                SealedCharm = run.SealedCharm,
                IsLastHand = isLastHand,
                Boss = run.Boss
            };
        }

        // ------------------------------------------------------------------ 내기

        private void OnPlayClicked()
        {
            if (state != GameState.Playing) return;
            if (selected.Count == 0) { Toast("낼 카드를 먼저 골라 주세요"); return; }
            if (run.HandsLeft <= 0) return;
            StartCoroutine(PlayRoutine());
        }

        private IEnumerator PlayRoutine()
        {
            state = GameState.Busy;
            HideTooltip();
            RefreshHud();

            // 1) 고른 카드를 판 가운데로
            List<CardView> chosen = SelectedInHandOrder();
            selected.Clear();
            foreach (CardView v in chosen)
            {
                hand.Remove(v);
                v.SetSelected(false);
                v.Interactable = false;
                played.Add(v);
            }

            LayoutHand();
            LayoutPlayed();

            foreach (CardView v in played)
            {
                if (v.FaceDown) v.SetFaceDown(false);
                v.Punch(0.12f);
                audioManager.Play("card_slap", 0.9f, UnityEngine.Random.Range(0.92f, 1.08f));
                yield return new WaitForSecondsRealtime(0.09f);
            }

            yield return new WaitForSecondsRealtime(0.25f);

            // 2) 점수 계산 (규칙은 ScoreCalculator가 계산)
            ScoreContext context = MakeContext(run.HandsLeft == 1);
            List<HwatuCard> cards = played.Select(v => v.Card).ToList();
            ScoreBreakdown result = calculator.Calculate(cards, context);
            run.HandsLeft--;

            // 3) 족보 발표
            float kkeut = result.Jokbo.BaseKkeut;
            float bae = result.Jokbo.BaseBae;
            playJokboText.text = result.Jokbo.Name;
            playJokboText.GetComponent<Pulse>().Hit(0.35f);
            jokboText.text = result.Jokbo.Name;
            SetScoreBoxes(kkeut, bae);
            kkeutPulse.Hit();
            baePulse.Hit();
            audioManager.Play("jokbo", 0.8f);
            RefreshHud();
            yield return new WaitForSecondsRealtime(0.5f);

            // 4) 계산 단계를 대기열(Queue)에서 하나씩 꺼내 연출
            sequencer.Load(result.Steps.Skip(1));
            int stepCount = 0;
            while (sequencer.TryNext(out ScoreStep step))
            {
                stepCount++;
                Vector2 pos = PlayCenter + new Vector2(0, 180);
                if (step.CardIndex >= 0 && step.CardIndex < played.Count)
                {
                    pos = played[step.CardIndex].TargetPos + new Vector2(0, 150);
                    played[step.CardIndex].Punch();
                }
                if (step.CharmIndex >= 0 && step.CharmIndex < charmSlots.Length)
                {
                    charmSlots[step.CharmIndex].Punch();
                    if (step.CardIndex < 0) pos = charmSlots[step.CharmIndex].Rect.anchoredPosition + new Vector2(0, -130);
                }

                Color color;
                switch (step.Kind)
                {
                    case ScoreStepKind.AddKkeut:
                        kkeut += step.Amount;
                        kkeutPulse.Hit(0.15f);
                        color = new Color32(130, 190, 255, 255);
                        audioManager.Play("score_tick", 0.6f, 0.9f + Mathf.Min(stepCount, 20) * 0.03f);
                        break;
                    case ScoreStepKind.AddBae:
                        bae += step.Amount;
                        baePulse.Hit(0.2f);
                        color = new Color32(255, 130, 110, 255);
                        audioManager.Play("score_mult", 0.6f);
                        break;
                    default:
                        bae *= step.Amount;
                        baePulse.Hit(0.35f);
                        color = new Color32(255, 80, 70, 255);
                        audioManager.Play("score_mult", 0.8f, 1.2f);
                        break;
                }

                SetScoreBoxes(kkeut, bae);
                FloatingText.Spawn(popupLayer, pos, step.Text, color, step.Kind == ScoreStepKind.MulBae ? 44 : 34);
                yield return new WaitForSecondsRealtime(step.Kind == ScoreStepKind.MulBae ? StepDelay * 1.8f : StepDelay);
            }

            // 5) 최종 점수
            long total = result.Total;
            yield return new WaitForSecondsRealtime(0.15f);
            FloatingText.Spawn(popupLayer, PlayCenter + new Vector2(0, 40), $"{total:N0}", UIFactory.Gold, 72, 1.3f);
            audioManager.Play("coin", 0.8f);

            long before = run.RoundScore;
            run.RoundScore += total;
            run.RecordJokbo(result.Jokbo.Type, total, result.Jokbo.Name);
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                roundScoreText.text = ((long)Mathf.Lerp(before, run.RoundScore, t / 0.6f)).ToString("N0");
                yield return null;
            }
            roundScoreText.text = run.RoundScore.ToString("N0");
            scorePulse.Hit(0.3f);
            yield return new WaitForSecondsRealtime(0.45f);

            // 6) 낸 카드는 버린 더미(Stack)로
            foreach (CardView v in played)
            {
                run.Deck.Discard(v.Card);
                v.TargetPos = DiscardPos;
                v.TargetRot = 25f;
                Destroy(v.gameObject, 0.6f);
            }
            played.Clear();
            playJokboText.text = "";
            SetScoreBoxes(0, 0);
            RefreshHud();
            yield return new WaitForSecondsRealtime(0.3f);

            // 7) 승패 판정
            if (run.RoundScore >= run.Target)
            {
                WinRound();
                yield break;
            }

            if (run.HandsLeft <= 0)
            {
                yield return GameOverRoutine();
                yield break;
            }

            // 대장 도깨비: 손패 1장 뒤집기
            if (run.Boss == BossType.Chief) FlipRandomHandCard();

            yield return DealRoutine();
            state = GameState.Playing;
            UpdatePreview();
        }

        private void FlipRandomHandCard()
        {
            List<CardView> candidates = hand.Where(v => !v.FaceDown).ToList();
            if (candidates.Count == 0) return;
            CardView target = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            target.SetFaceDown(true);
            target.Shake();
            Toast("대장 도깨비가 손패 한 장을 뒤집었다!");
        }

        // ------------------------------------------------------------------ 버리기

        private void OnDiscardClicked()
        {
            if (state != GameState.Playing) return;
            if (run.DiscardsLeft <= 0) { Toast("버리기를 다 썼어요"); return; }
            if (selected.Count == 0) { Toast("버릴 카드를 먼저 골라 주세요"); return; }
            StartCoroutine(DiscardRoutine());
        }

        private IEnumerator DiscardRoutine()
        {
            state = GameState.Busy;
            HideTooltip();
            run.DiscardsLeft--;

            List<CardView> chosen = SelectedInHandOrder();
            selected.Clear();
            int k = 0;
            foreach (CardView v in chosen)
            {
                hand.Remove(v);
                run.Deck.Discard(v.Card);
                v.Interactable = false;
                v.SetSelected(false);
                v.TargetPos = DiscardPos + new Vector2(0, -120 - k * 20);
                v.TargetRot = 40f;
                Destroy(v.gameObject, 0.6f);
                k++;
            }

            audioManager.Play("card_draw", 0.9f, 0.8f);
            LayoutHand();
            RefreshHud();
            yield return new WaitForSecondsRealtime(0.25f);
            yield return DealRoutine();
            state = GameState.Playing;
            UpdatePreview();
        }

        // ------------------------------------------------------------------ 훈수 (백트래킹)

        private void OnHunsuClicked()
        {
            if (state != GameState.Playing) return;
            if (run.HunsuLeft <= 0) { Toast("이번 판 훈수는 이미 들었어요"); return; }
            if (hand.Count == 0) return;

            run.HunsuLeft--;
            List<HwatuCard> cards = hand.Select(v => v.Card).ToList();
            HunsuResult result = advisor.FindBest(cards, MakeContext(run.HandsLeft == 1));

            foreach (CardView v in hand) v.SetSelected(false);
            selected.Clear();
            foreach (int index in result.Indices)
            {
                selected.Add(hand[index]);
                hand[index].SetSelected(true);
                hand[index].Punch(0.12f);
            }

            audioManager.Play("jokbo", 0.7f, 1.1f);
            if (result.Best != null)
                Toast($"훈수꾼: \"{result.Best.Jokbo.Name}! 이러면 {result.Best.Total:N0}끗이여\"   ({result.Explored}가지 조합을 살펴봤어요)", 4.5f);
            UpdatePreview();
        }

        // ------------------------------------------------------------------ 승리 · 패배

        private void WinRound()
        {
            state = GameState.RoundWon;
            run.RoundsWon++;
            audioManager.Play("win");

            // 남은 손패는 덱으로 돌려보내기
            foreach (CardView v in hand)
            {
                v.Interactable = false;
                v.TargetPos = DeckPos;
                v.TargetRot = -20f;
                Destroy(v.gameObject, 0.5f);
            }
            hand.Clear();
            selected.Clear();

            // 엽전 보상 계산
            List<KeyValuePair<string, int>> lines = new List<KeyValuePair<string, int>>();
            int baseReward = GameConfig.BaseReward(run.Blind);
            lines.Add(new KeyValuePair<string, int>($"{GameConfig.BlindName(run.Blind)} 승리", baseReward));
            if (run.HandsLeft > 0) lines.Add(new KeyValuePair<string, int>($"남은 내기 {run.HandsLeft}번", run.HandsLeft));
            int interest = GameConfig.Interest(run.Coins);
            if (interest > 0) lines.Add(new KeyValuePair<string, int>($"이자 (엽전 {run.Coins}개)", interest));

            CharmData pouch = run.Charms.FirstOrDefault(c => c.Effect == CharmEffect.WinCoins);
            if (pouch != null && pouch != run.SealedCharm)
            {
                float scale = synergyCalculator.Calculate(run.Charms, run.SealedCharm).EffectScale(pouch.Tag);
                lines.Add(new KeyValuePair<string, int>(pouch.Name, Mathf.RoundToInt(pouch.Amount * scale)));
            }

            pendingReward = lines.Sum(l => l.Value);
            RefreshHud();
            BuildWonPanel(lines, pendingReward);
            wonPanel.SetActive(true);
        }

        private void OnWonContinue()
        {
            run.Coins += pendingReward;
            pendingReward = 0;
            wonPanel.SetActive(false);
            audioManager.Play("coin");
            coinPulse.Hit(0.4f);

            if (run.IsFinalBlind)
            {
                state = GameState.Ending;
                audioManager.Play("win");
                ShowEnd(true);
                return;
            }

            run.AdvanceBlind();
            OpenShop();
        }

        private IEnumerator GameOverRoutine()
        {
            state = GameState.GameOver;
            audioManager.Play("lose");
            Toast($"목표 {run.Target:N0}끗에 {run.Target - run.RoundScore:N0}끗 모자랐어요…", 3f);
            foreach (CardView v in hand) v.SetDim(true);
            yield return new WaitForSecondsRealtime(1.8f);
            ShowEnd(false);
        }

        // ------------------------------------------------------------------ 장터

        private void OpenShop()
        {
            state = GameState.Shop;
            ClearTable();
            actionBar.SetActive(false);
            shop.Open(run);
            shopTalkText.text = ShopTalk();
            shopPanel.SetActive(true);
            RefreshShop();
            RefreshHud();
        }

        private string ShopTalk()
        {
            string[] lines =
            {
                "골라 골라~\n도깨비 장터라네!",
                "추천 도장 찍힌 걸\n눈여겨보시게.",
                "같은 기운 부적끼리\n모으면 힘이 세지지!",
                "엽전 5개마다\n이자가 붙는다네."
            };
            return lines[UnityEngine.Random.Range(0, lines.Length)];
        }

        private void OnBuyClicked(int index)
        {
            if (state != GameState.Shop) return;
            ShopOffer offer = index < shop.Offers.Count ? shop.Offers[index] : null;
            BuyResult result = shop.Buy(index, run);

            switch (result)
            {
                case BuyResult.Success:
                    audioManager.Play("buy");
                    coinPulse.Hit();
                    if (offer != null && offer.Kind == OfferKind.Charm)
                    {
                        int slot = run.Charms.IndexOf(offer.Charm);
                        if (slot >= 0) charmSlots[slot].Punch();
                        Toast($"[{offer.Charm.Name}]을(를) 샀어요!");
                    }
                    else if (offer != null)
                    {
                        Toast($"{offer.Target.DisplayName}에 {(offer.Kind == OfferKind.Gild ? "금박을 입혔어요" : "덧칠을 했어요")}!");
                    }
                    break;
                case BuyResult.NotEnoughCoins:
                    Toast("엽전이 모자라요");
                    break;
                case BuyResult.SlotsFull:
                    Toast("부적 칸이 꽉 찼어요. 위에서 부적을 팔고 사세요");
                    break;
                default:
                    Toast("이미 팔린 물건이에요");
                    break;
            }

            RefreshShop();
            RefreshHud();
        }

        private void OnRerollClicked()
        {
            if (state != GameState.Shop) return;
            if (shop.Reroll(run))
            {
                audioManager.Play("coin", 0.7f);
                shopTalkText.text = ShopTalk();
            }
            else
            {
                Toast("엽전이 모자라요");
            }

            RefreshShop();
            RefreshHud();
        }

        private void OnSellClicked(int slot)
        {
            if (state != GameState.Shop || slot >= run.Charms.Count) return;
            CharmData charm = run.Charms[slot];
            shop.Sell(charm, run);
            audioManager.Play("coin", 0.7f, 0.9f);
            Toast($"[{charm.Name}]을(를) {ShopManager.SellPrice(charm)}엽전에 팔았어요");
            HideTooltip();
            RefreshShop();
            RefreshHud();
        }

        private void LeaveShop()
        {
            if (state != GameState.Shop) return;
            shopPanel.SetActive(false);
            audioManager.Play("button");
            ShowBlindIntro();
        }
    }
}
