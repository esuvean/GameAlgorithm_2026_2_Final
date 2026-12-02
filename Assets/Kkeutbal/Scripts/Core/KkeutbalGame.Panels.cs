using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>
    /// KkeutbalGame - 덮개 화면들: 타이틀, 조작법, 판 소개, 승리, 장터, 족보표, 덱 보기, 엔딩.
    /// </summary>
    public sealed partial class KkeutbalGame
    {
        private GameObject titlePanel, howToPanel, blindPanel, wonPanel, endPanel, jokboPanel, deckPanel, shopPanel;
        private RectTransform blindContent, wonContent, endContent, jokboContent, deckContent, shopOffersRoot;
        private UIButton rerollBtn;
        private Text shopTalkText;
        private int pendingReward;

        private RectTransform Dimmed(string name, float alpha = 0.72f)
        {
            RectTransform layer = UIFactory.Stretch(name, overlayLayer);
            Image dim = layer.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, alpha);
            dim.raycastTarget = true;
            layer.gameObject.SetActive(false);
            return layer;
        }

        private void BuildOverlayPanels()
        {
            // ---------------- 타이틀
            RectTransform title = UIFactory.Stretch("Title", overlayLayer);
            titlePanel = title.gameObject;
            Image tbg = title.gameObject.AddComponent<Image>();
            tbg.sprite = ArtLibrary.UI("bg_night");
            tbg.raycastTarget = true;
            UIFactory.CreateImage("Chief", title, new Vector2(-640, -250), new Vector2(380, 380), ArtLibrary.Dokkaebi("boss_chief"), Color.white);
            UIFactory.CreateImage("Merchant", title, new Vector2(640, -250), new Vector2(380, 380), ArtLibrary.Dokkaebi("merchant"), Color.white);
            UIFactory.CreateImage("Logo", title, new Vector2(0, 230), new Vector2(1000, 420), ArtLibrary.UI("logo"), Color.white);
            UIFactory.CreateButton("Start", title, new Vector2(0, -100), new Vector2(400, 88), "도전 시작", UIFactory.Red, StartRun, 36);
            UIFactory.CreateButton("HowTo", title, new Vector2(0, -205), new Vector2(400, 70), "조작법 · 규칙", new Color32(60, 56, 80, 255), () => howToPanel.SetActive(true), 28);
            UIButton quit = UIFactory.CreateButton("Quit", title, new Vector2(0, -290), new Vector2(400, 70), "끝내기", new Color32(60, 56, 80, 255), QuitGame, 28);
            if (Application.platform == RuntimePlatform.WebGLPlayer) quit.SetActive(false);   // 웹에서는 끝내기가 필요 없음
            Text credit = UIFactory.CreateText("Credit", title, new Vector2(0, -490), new Vector2(1600, 40),
                "게임 알고리즘 기말 모작 · 원작 Balatro · 그림·소리·코드 직접 제작", 20, new Color(1, 1, 1, 0.6f));
            UIFactory.AddShadow(credit);

            // ---------------- 조작법
            RectTransform how = Dimmed("HowTo", 0.85f);
            howToPanel = how.gameObject;
            UIFactory.CreatePanel("Box", how, Vector2.zero, new Vector2(1200, 860), UIFactory.PanelMid);
            UIFactory.CreateText("Title", how, new Vector2(0, 370), new Vector2(1100, 60), "끗발 하는 법", 46, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.CreateText("Body", how, new Vector2(0, -10), new Vector2(1080, 640),
                "<b>목표</b>  손패 8장에서 1~5장을 골라 <color=#FFD36E>족보</color>를 만들고, 판마다 정해진 <color=#FFD36E>목표 끗</color>을 넘기세요.\n" +
                "<b>점수</b>  점수 = <color=#7DB8FF>끗</color> × <color=#FF8A7A>배</color>.  족보 기본 끗·배 + 낸 카드 끗 + 부적 효과\n" +
                "<b>판</b>  고개마다 작은 판 → 큰 판 → 도깨비 판.  세 고개를 넘으면 집으로 돌아갑니다.\n" +
                "<b>내기·버리기</b>  판마다 내기 4번, 버리기 3번. 내기를 다 써도 목표에 못 미치면 도깨비 머슴이 됩니다.\n" +
                "<b>장터</b>  판을 이기면 엽전을 받아 부적을 사거나 카드를 강화(금박·덧칠)해요.\n" +
                "<b>부적 기운</b>  같은 기운(청·적·황·흑) 부적 2개면 효과 1.5배, 3개면 배 ×2 추가. 봄·여름·가을·겨울 부적을 다 모으면 ×3!\n" +
                "<b>훈수</b>  판마다 1번, 훈수꾼이 지금 손패에서 가장 점수가 높은 조합을 찾아 골라 줍니다.\n\n" +
                "<b>단축키</b>  카드 클릭 / 숫자 1~8: 카드 고르기   ·   Enter: 내기   ·   Backspace: 버리기\n" +
                "H: 훈수   ·   J: 족보표   ·   D: 덱 보기   ·   M: 소리   ·   Esc: 창 닫기\n" +
                "<b>폰</b>  카드 톡: 고르기   ·   카드 꾹: 카드 설명   ·   부적 톡: 부적 설명",
                24, UIFactory.Cream, TextAnchor.UpperLeft);
            UIFactory.CreateButton("Close", how, new Vector2(0, -370), new Vector2(300, 66), "알겠어요", UIFactory.Green, () => howToPanel.SetActive(false), 28);
            howToPanel.SetActive(false);

            // ---------------- 판 소개
            RectTransform blind = Dimmed("BlindIntro", 0.6f);
            blindPanel = blind.gameObject;
            blindContent = UIFactory.Stretch("Content", blind);

            // ---------------- 승리
            RectTransform won = Dimmed("Won", 0.55f);
            wonPanel = won.gameObject;
            wonContent = UIFactory.Stretch("Content", won);

            // ---------------- 족보표
            RectTransform jokbo = Dimmed("Jokbo", 0.75f);
            jokboPanel = jokbo.gameObject;
            jokboContent = UIFactory.Stretch("Content", jokbo);

            // ---------------- 덱 보기
            RectTransform deck = Dimmed("Deck", 0.8f);
            deckPanel = deck.gameObject;
            deckContent = UIFactory.Stretch("Content", deck);

            // ---------------- 엔딩 / 게임 오버
            RectTransform end = UIFactory.Stretch("End", overlayLayer);
            endPanel = end.gameObject;
            Image ebg = end.gameObject.AddComponent<Image>();
            ebg.sprite = ArtLibrary.UI("bg_night");
            ebg.raycastTarget = true;
            endContent = UIFactory.Stretch("Content", end);
            endPanel.SetActive(false);
        }

        private void HideAllOverlays()
        {
            titlePanel.SetActive(false);
            howToPanel.SetActive(false);
            blindPanel.SetActive(false);
            wonPanel.SetActive(false);
            endPanel.SetActive(false);
            jokboPanel.SetActive(false);
            deckPanel.SetActive(false);
            shopPanel.SetActive(false);
            HideTooltip();
        }

        private bool CloseTopPopup()
        {
            if (howToPanel.activeSelf) { howToPanel.SetActive(false); return true; }
            if (jokboPanel.activeSelf) { jokboPanel.SetActive(false); return true; }
            if (deckPanel.activeSelf) { deckPanel.SetActive(false); return true; }
            return false;
        }

        // ------------------------------------------------------------------ 판 소개

        private void BuildBlindIntro()
        {
            ClearChildren(blindContent);
            Transform c = blindContent;

            UIFactory.CreateText("Ante", c, new Vector2(0, 420), new Vector2(1200, 80), $"제 {run.Ante} 고개", 64, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.CreateText("Sub", c, new Vector2(0, 355), new Vector2(1200, 40), "세 판을 모두 이기면 다음 고개로 넘어갑니다", 24, UIFactory.Cream);

            for (int b = 0; b < GameConfig.BlindsPerAnte; b++)
            {
                float x = (b - 1) * 430f;
                bool current = b == run.Blind;
                bool done = b < run.Blind;
                bool isBoss = b == GameConfig.BlindsPerAnte - 1;
                BossType boss = isBoss ? BossRule.ForAnte(run.Ante) : BossType.None;

                Color panelColor = current ? new Color32(70, 46, 40, 245) : new Color32(34, 30, 44, 235);
                Image card = UIFactory.CreatePanel("Blind", c, new Vector2(x, 20), new Vector2(380, 540), panelColor);
                if (current) UIFactory.CreateImage("Border", card.transform, Vector2.zero, new Vector2(380, 540), ArtLibrary.PanelBorder, UIFactory.Gold);
                Transform t = card.transform;

                UIFactory.CreateText("Name", t, new Vector2(0, 228), new Vector2(360, 50), GameConfig.BlindName(b), 38, current ? UIFactory.Gold : UIFactory.Cream, TextAnchor.MiddleCenter, true);

                Sprite art = isBoss ? ArtLibrary.Dokkaebi(BossRule.ArtKey(boss)) : ArtLibrary.CardBack;
                Vector2 artSize = isBoss ? new Vector2(230, 230) : new Vector2(130, 195);
                UIFactory.CreateImage("Art", t, new Vector2(0, 75), artSize, art, done ? new Color(0.4f, 0.4f, 0.4f, 1f) : Color.white);

                UIFactory.CreateText("Target", t, new Vector2(0, -85), new Vector2(360, 50), $"목표 {GameConfig.Target(run.Ante, b):N0}끗", 32, UIFactory.Gold, TextAnchor.MiddleCenter, true);
                UIFactory.CreateText("Reward", t, new Vector2(0, -130), new Vector2(360, 34), $"보상 엽전 {GameConfig.BaseReward(b)}개 + 남은 내기", 20, UIFactory.Cream);

                string rule = isBoss ? $"<color=#FF9A8A>{BossRule.Name(boss)}</color>\n{BossRule.Description(boss)}" : "평범한 판";
                UIFactory.CreateText("Rule", t, new Vector2(0, -200), new Vector2(340, 90), rule, 19, UIFactory.Cream);

                string status = done ? "이김" : (current ? "지금 판" : "다음");
                Text st = UIFactory.CreateText("Status", t, new Vector2(0, -290), new Vector2(200, 40), status, 24,
                    done ? UIFactory.Green : (current ? UIFactory.Gold : new Color(1, 1, 1, 0.5f)), TextAnchor.MiddleCenter, false, true);
                UIFactory.AddShadow(st);
            }

            string startLabel = run.IsBossBlind ? "도깨비와 한판!" : $"{GameConfig.BlindName(run.Blind)} 시작";
            UIFactory.CreateButton("Start", c, new Vector2(0, -355), new Vector2(400, 80), startLabel, UIFactory.Red, StartRound, 34);
        }

        // ------------------------------------------------------------------ 승리

        private void BuildWonPanel(List<KeyValuePair<string, int>> lines, int total)
        {
            ClearChildren(wonContent);
            Transform c = wonContent;
            UIFactory.CreatePanel("Box", c, new Vector2(150, 0), new Vector2(780, 640), UIFactory.PanelMid);
            UIFactory.CreateText("Title", c, new Vector2(150, 250), new Vector2(700, 80), run.IsBossBlind ? "도깨비를 이겼다!" : "판 승리!", 60, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.CreateText("Score", c, new Vector2(150, 180), new Vector2(700, 40), $"{run.RoundScore:N0} / {run.Target:N0}끗", 28, UIFactory.Cream);

            float y = 110;
            foreach (KeyValuePair<string, int> line in lines)
            {
                UIFactory.CreateText("Line", c, new Vector2(80, y), new Vector2(460, 40), line.Key, 26, UIFactory.Cream, TextAnchor.MiddleLeft);
                UIFactory.CreateText("Value", c, new Vector2(370, y), new Vector2(160, 40), $"+{line.Value}", 28, UIFactory.Gold, TextAnchor.MiddleRight, false, true);
                y -= 46;
            }

            UIFactory.CreateImage("Rule", c, new Vector2(150, y + 12), new Vector2(560, 3), ArtLibrary.White, new Color(1, 1, 1, 0.3f));
            UIFactory.CreateImage("Coin", c, new Vector2(-20, y - 30), new Vector2(46, 46), ArtLibrary.UI("coin"), Color.white);
            UIFactory.CreateText("Total", c, new Vector2(180, y - 30), new Vector2(360, 50), $"엽전 +{total}", 38, UIFactory.Gold, TextAnchor.MiddleCenter, true);

            string label = run.IsFinalBlind ? "새벽이 밝아온다…" : "도깨비 장터로";
            UIFactory.CreateButton("Continue", c, new Vector2(150, -250), new Vector2(380, 80), label, UIFactory.Green, OnWonContinue, 32);
        }

        // ------------------------------------------------------------------ 장터

        private void BuildShopPanel()
        {
            Image panel = UIFactory.CreatePanel("Shop", gameLayer, new Vector2(195, -145), new Vector2(1430, 580), UIFactory.PanelMid, true);
            shopPanel = panel.gameObject;
            Transform s = panel.transform;

            UIFactory.CreateText("Title", s, new Vector2(-440, 240), new Vector2(520, 70), "도깨비 장터", 50, UIFactory.Gold, TextAnchor.MiddleLeft, true);
            UIFactory.CreateImage("Merchant", s, new Vector2(-560, 10), new Vector2(250, 250), ArtLibrary.Dokkaebi("merchant"), Color.white);
            shopTalkText = UIFactory.CreateText("Talk", s, new Vector2(-560, -150), new Vector2(300, 70), "", 20, UIFactory.Cream);
            rerollBtn = UIFactory.CreateButton("Reroll", s, new Vector2(-560, -232), new Vector2(270, 62), "새로고침", new Color32(150, 110, 40, 255), OnRerollClicked, 24);
            UIFactory.CreateButton("Next", s, new Vector2(530, 240), new Vector2(310, 66), "다음 판으로 ▶", UIFactory.Green, LeaveShop, 28);
            shopOffersRoot = UIFactory.Rect("Offers", s, Vector2.zero, new Vector2(1430, 580));
            shopPanel.SetActive(false);
        }

        private void RefreshShop()
        {
            ClearChildren(shopOffersRoot);
            Transform c = shopOffersRoot;
            IReadOnlyList<ShopOffer> offers = shop.Offers;

            for (int i = 0; i < offers.Count; i++)
            {
                ShopOffer offer = offers[i];
                float x = -300 + i * 280f;
                int index = i;

                bool isCharm = offer.Kind == OfferKind.Charm;
                Sprite art = isCharm ? ArtLibrary.Charm(offer.Charm.Key) : ArtLibrary.Card(offer.Target.Id);
                Vector2 artSize = isCharm ? new Vector2(130, 188) : new Vector2(126, 189);
                Image img = UIFactory.CreateImage("Art", c, new Vector2(x, 85), artSize, art, offer.Sold ? new Color(0.3f, 0.3f, 0.3f, 1f) : Color.white);

                if (!isCharm)
                {
                    Text kind = UIFactory.CreateText("Kind", img.transform, new Vector2(0, 0), new Vector2(150, 40),
                        offer.Kind == OfferKind.Gild ? "금박" : "덧칠", 30, UIFactory.Gold, TextAnchor.MiddleCenter, true);
                    UIFactory.AddOutline(kind, Color.black, 3f);
                }

                if (i == shop.RecommendedIndex && !offer.Sold)
                {
                    UIFactory.CreateImage("Stamp", c, new Vector2(x + 62, 168), new Vector2(64, 64), ArtLibrary.UI("stamp"), Color.white);
                    Text rec = UIFactory.CreateText("Rec", c, new Vector2(x + 62, 124), new Vector2(100, 24), "추천", 18, UIFactory.Red, TextAnchor.MiddleCenter, false, true);
                    UIFactory.AddOutline(rec, Color.white, 1.5f);
                }

                UIFactory.CreateText("Name", c, new Vector2(x, -36), new Vector2(276, 36), offer.Title, 25, UIFactory.Cream, TextAnchor.MiddleCenter, true);
                UIFactory.CreateText("Desc", c, new Vector2(x, -98), new Vector2(270, 84), offer.Description, 18, new Color(0.9f, 0.86f, 0.8f, 1f), TextAnchor.UpperCenter);

                if (offer.Sold)
                {
                    Text sold = UIFactory.CreateText("Sold", c, new Vector2(x, -205), new Vector2(230, 58), "팔렸어요", 26, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false, true);
                    UIFactory.AddShadow(sold);
                }
                else
                {
                    UIButton buy = UIFactory.CreateButton("Buy", c, new Vector2(x, -205), new Vector2(230, 58), $"사기 · {offer.Price}엽전",
                        new Color32(196, 140, 40, 255), () => OnBuyClicked(index), 24);
                    buy.Interactable = run.Coins >= offer.Price;
                }
            }

            rerollBtn.Label.text = $"새로고침 · {shop.RerollCost}엽전";
            rerollBtn.Interactable = run.Coins >= shop.RerollCost;
        }

        // ------------------------------------------------------------------ 족보표

        private void ShowJokboTable()
        {
            if (run == null) return;
            ClearChildren(jokboContent);
            Transform c = jokboContent;
            UIFactory.CreatePanel("Box", c, Vector2.zero, new Vector2(1180, 900), UIFactory.PanelMid);
            UIFactory.CreateText("Title", c, new Vector2(0, 395), new Vector2(1000, 60), "족보표 (강한 순)", 46, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.CreateText("Head", c, new Vector2(0, 340), new Vector2(1100, 30),
                "족보                                조건                                                     기본 끗 × 배          낸 횟수", 18, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleLeft);

            float y = 290;
            foreach (JokboType type in JokboInfo.StrongestFirst)
            {
                JokboInfo.GetBase(type, out int k, out int b);
                run.JokboPlayCount.TryGetValue(type, out int count);
                UIFactory.CreateText("Name", c, new Vector2(-440, y), new Vector2(200, 46), JokboInfo.Name(type), 30, UIFactory.Gold, TextAnchor.MiddleLeft, true);
                UIFactory.CreateText("Cond", c, new Vector2(-60, y), new Vector2(560, 46), JokboInfo.Condition(type), 22, UIFactory.Cream, TextAnchor.MiddleLeft);
                UIFactory.CreateText("Base", c, new Vector2(330, y), new Vector2(200, 46), $"<color=#7DB8FF>{k}</color> × <color=#FF8A7A>{b}</color>", 26, UIFactory.Cream, TextAnchor.MiddleCenter, false, true);
                UIFactory.CreateText("Count", c, new Vector2(490, y), new Vector2(100, 46), $"{count}번", 22, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
                y -= 52;
            }

            UIFactory.CreateText("Cards", c, new Vector2(0, -350), new Vector2(1100, 36), "카드 끗:  광 10  ·  열끗 7  ·  띠 5  ·  피 2 (쌍피 4)   +  금박 강화", 22, new Color(1, 1, 1, 0.75f));
            UIFactory.CreateButton("Close", c, new Vector2(0, -405), new Vector2(260, 60), "닫기 (Esc)", UIFactory.Green, () => jokboPanel.SetActive(false), 26);
            jokboPanel.SetActive(true);
            jokboPanel.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ 덱 보기

        private void ShowDeckView()
        {
            if (run == null) return;
            ClearChildren(deckContent);
            Transform c = deckContent;
            bool inRound = state == GameState.Playing || state == GameState.Busy;
            HashSet<HwatuCard> remaining = run.Deck.GetDrawPileSet();   // [3강 Hash] 남은 카드인지 O(1) 확인

            UIFactory.CreatePanel("Box", c, Vector2.zero, new Vector2(1500, 960), UIFactory.PanelMid);
            string title = inRound ? $"내 덱 · 뽑을 더미에 {remaining.Count}장 남음" : $"내 덱 · {run.Deck.TotalCount}장";
            UIFactory.CreateText("Title", c, new Vector2(0, 430), new Vector2(1200, 60), title, 40, UIFactory.Gold, TextAnchor.MiddleCenter, true);

            List<HwatuCard> cards = run.Deck.Owned.OrderBy(card => card.Id).ToList();
            for (int i = 0; i < cards.Count; i++)
            {
                int col = i % 12, row = i / 12;
                Vector2 pos = new Vector2(-605 + col * 110, 290 - row * 172);
                bool dim = inRound && !remaining.Contains(cards[i]);
                Image img = UIFactory.CreateImage("Card", c, pos, new Vector2(102, 153), ArtLibrary.Card(cards[i].Id), dim ? new Color(0.3f, 0.3f, 0.35f, 1f) : Color.white);

                string mark = "";
                if (cards[i].GildBonus > 0) mark += "금+" + cards[i].GildBonus;
                if (cards[i].Painted) mark += (mark.Length > 0 ? " " : "") + "덧칠";
                if (mark.Length > 0)
                {
                    Text t = UIFactory.CreateText("Mark", img.transform, new Vector2(0, -60), new Vector2(110, 26), mark, 16, UIFactory.Gold, TextAnchor.MiddleCenter, false, true);
                    UIFactory.AddOutline(t, Color.black, 2f);
                }
            }

            string legend = inRound ? "어두운 카드 = 이번 판에 이미 나온 카드" : "장터에서 강화한 카드는 금색 글씨로 표시돼요";
            UIFactory.CreateText("Legend", c, new Vector2(0, -380), new Vector2(1200, 34), legend, 22, new Color(1, 1, 1, 0.7f));
            UIFactory.CreateButton("Close", c, new Vector2(0, -430), new Vector2(260, 60), "닫기 (Esc)", UIFactory.Green, () => deckPanel.SetActive(false), 26);
            deckPanel.SetActive(true);
            deckPanel.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ 엔딩

        private void ShowEnd(bool victory)
        {
            HideAllOverlays();
            ClearTable();
            gameLayer.gameObject.SetActive(false);
            ClearChildren(endContent);
            Transform c = endContent;

            string title = victory ? "새벽이 밝았다!" : "도깨비 머슴이 되었다…";
            string sub = victory ? "세 고개를 모두 넘어 집으로 돌아왔습니다. 대장 도깨비도 혀를 내둘렀대요." : "엽전을 다 털리고 도깨비 장터에서 물을 긷게 되었습니다.";
            Text t = UIFactory.CreateText("Title", c, new Vector2(0, 400), new Vector2(1600, 110), title, 92, victory ? UIFactory.Gold : (Color)new Color32(255, 140, 130, 255), TextAnchor.MiddleCenter, true);
            UIFactory.AddOutline(t, new Color(0.2f, 0.02f, 0.02f, 1f), 4f);
            UIFactory.CreateText("Sub", c, new Vector2(0, 315), new Vector2(1600, 40), sub, 26, UIFactory.Cream);

            UIFactory.CreateImage("Art", c, new Vector2(-480, 30), new Vector2(380, 380),
                ArtLibrary.Dokkaebi(victory ? "merchant" : "boss_chief"), Color.white);

            string charms = run.Charms.Count == 0 ? "없음" : string.Join(", ", run.Charms.Select(ch => ch.Name));
            string stats =
                $"도달한 곳   {run.Ante}고개 · {GameConfig.BlindName(run.Blind)}\n" +
                $"이긴 판   {run.RoundsWon}판\n" +
                $"낸 횟수   {run.HandsPlayed}번\n" +
                $"최고 한 방   {run.BestHandName} {run.BestHandScore:N0}끗\n" +
                $"남은 엽전   {run.Coins}개\n" +
                $"모은 부적   {charms}";
            UIFactory.CreateText("Stats", c, new Vector2(180, 30), new Vector2(820, 400), stats, 30, UIFactory.Cream, TextAnchor.MiddleLeft);

            UIFactory.CreateButton("Again", c, new Vector2(-220, -380), new Vector2(380, 86), "다시 도전", UIFactory.Red, StartRun, 34);
            UIFactory.CreateButton("Title", c, new Vector2(220, -380), new Vector2(380, 86), "처음 화면", new Color32(60, 56, 80, 255), ShowTitle, 34);
            endPanel.SetActive(true);
        }
    }
}
