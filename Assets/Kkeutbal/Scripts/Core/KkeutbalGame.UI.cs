using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>
    /// KkeutbalGame - 판 화면(HUD) 만들기와 갱신.
    /// 화면 배치는 기획서 8번 와이어프레임을 따릅니다:
    ///   왼쪽 점수판 · 위쪽 부적 칸 · 오른쪽 위 덱 · 가운데 낸 카드 · 아래 손패와 버튼
    /// </summary>
    public sealed partial class KkeutbalGame
    {
        // 화면 좌표 (1920×1080, 가운데가 0,0)
        private static readonly Vector2 HandCenter = new Vector2(150, -235);
        private static readonly Vector2 PlayCenter = new Vector2(150, 125);
        private static readonly Vector2 DeckPos = new Vector2(845, 395);
        private static readonly Vector2 DiscardPos = new Vector2(1150, 60);
        private const float CharmBarY = 420f;

        // 레이어
        private RectTransform root;
        private RectTransform gameLayer;
        private RectTransform cardLayer;
        private RectTransform popupLayer;
        private RectTransform overlayLayer;
        private Image background;

        // 점수판
        private Text stageText, bossText, targetLabel, targetText, roundScoreText, jokboText;
        private Text kkeutText, baeText, handsText, discardsText, coinsText, anteText;
        private Pulse kkeutPulse, baePulse, scorePulse, coinPulse;
        private UIButton hunsuBtn, jokboBtn, deckBtn, muteBtn, menuBtn;

        // 판
        private Text playJokboText, toastText, synergyText, charmCountText, deckCountText;
        private UIButton playBtn, discardBtn, sortMonthBtn, sortTypeBtn;
        private readonly CharmSlotView[] charmSlots = new CharmSlotView[GameConfig.CharmSlots];
        private readonly UIButton[] sellButtons = new UIButton[GameConfig.CharmSlots];
        private Image deckImage;
        private GameObject actionBar;

        // 말풍선(툴팁)
        private RectTransform tooltip;
        private Text tooltipTitle, tooltipBody;
        private object tooltipOwner;
        private bool tooltipPinned;         // 폰: 손을 떼도 설명이 남아 있음
        private float tooltipPinnedAt;
        private GameObject rotateNotice;    // 폰을 세로로 들었을 때 안내

        private float toastTimer;

        // ------------------------------------------------------------------ 만들기

        private void BuildUI()
        {
            EnsureEventSystem();
            EnsureCamera();

            GameObject canvasGo = new GameObject("KkeutbalCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            root = canvasGo.GetComponent<RectTransform>();

            RectTransform bgRect = UIFactory.Stretch("Background", root);
            background = bgRect.gameObject.AddComponent<Image>();
            background.sprite = ArtLibrary.UI("bg_table");
            background.raycastTarget = false;

            gameLayer = UIFactory.Stretch("Game", root);
            BuildSidebar();
            BuildCharmBar();
            BuildDeckPile();

            playJokboText = UIFactory.CreateText("PlayJokbo", gameLayer, new Vector2(150, 262), new Vector2(1000, 70), "", 50, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.AddOutline(playJokboText, new Color(0.15f, 0.05f, 0.02f, 1f), 3f);
            playJokboText.gameObject.AddComponent<Pulse>();

            cardLayer = UIFactory.Stretch("Cards", gameLayer);
            BuildActionBar();

            toastText = UIFactory.CreateText("Toast", gameLayer, new Vector2(150, -30), new Vector2(1300, 50), "", 27, UIFactory.Cream, TextAnchor.MiddleCenter, false, true);
            UIFactory.AddOutline(toastText, new Color(0, 0, 0, 0.9f), 2f);

            BuildShopPanel();
            toastText.transform.SetAsLastSibling();     // 장터 위에서도 안내 문구가 보이도록

            popupLayer = UIFactory.Stretch("Popups", root);
            overlayLayer = UIFactory.Stretch("Overlays", root);
            BuildOverlayPanels();
            BuildTooltip();
            BuildRotateNotice();
        }

        private void EnsureEventSystem()
        {
            EventSystem existing = FindFirstObjectByType<EventSystem>();
            if (existing == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
                return;
            }

            // 새 입력 시스템 전용 프로젝트라서 예전 입력 모듈은 바꿔 줍니다.
            StandaloneInputModule old = existing.GetComponent<StandaloneInputModule>();
            if (old != null) Destroy(old);
            if (existing.GetComponent<InputSystemUIInputModule>() == null)
                existing.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private void EnsureCamera()
        {
            // 소리를 들으려면 씬에 AudioListener가 하나 있어야 합니다.
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            if (Camera.main != null) return;
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.1f);
        }

        private Text Label(Transform parent, Vector2 pos, Vector2 size, string text, int fontSize, Color color, bool serif = false)
        {
            return UIFactory.CreateText("Text", parent, pos, size, text, fontSize, color, TextAnchor.MiddleCenter, serif, !serif);
        }

        private void BuildSidebar()
        {
            Image side = UIFactory.CreatePanel("Sidebar", gameLayer, new Vector2(-735, 0), new Vector2(400, 1030), UIFactory.PanelDark, true);
            Transform s = side.transform;
            Color quiet = new Color(0.8f, 0.76f, 0.7f, 1f);

            stageText = Label(s, new Vector2(0, 470), new Vector2(370, 50), "", 34, UIFactory.Cream, true);
            bossText = Label(s, new Vector2(0, 416), new Vector2(370, 56), "", 18, new Color32(255, 150, 140, 255));
            bossText.fontStyle = FontStyle.Normal;

            Image targetBox = UIFactory.CreatePanel("TargetBox", s, new Vector2(0, 330), new Vector2(360, 100), new Color(0, 0, 0, 0.35f));
            targetLabel = Label(targetBox.transform, new Vector2(0, 28), new Vector2(340, 30), "목표", 20, quiet);
            targetText = Label(targetBox.transform, new Vector2(0, -12), new Vector2(340, 56), "0", 46, UIFactory.Gold, true);

            Image scoreBox = UIFactory.CreatePanel("ScoreBox", s, new Vector2(0, 220), new Vector2(360, 100), new Color(0, 0, 0, 0.35f));
            Label(scoreBox.transform, new Vector2(0, 28), new Vector2(340, 30), "이번 판 점수", 20, quiet);
            roundScoreText = Label(scoreBox.transform, new Vector2(0, -12), new Vector2(340, 56), "0", 46, UIFactory.Cream, true);
            scorePulse = roundScoreText.gameObject.AddComponent<Pulse>();

            jokboText = Label(s, new Vector2(0, 138), new Vector2(370, 50), "", 32, UIFactory.Cream, true);

            Image kBox = UIFactory.CreatePanel("KkeutBox", s, new Vector2(-94, 62), new Vector2(170, 86), UIFactory.Blue);
            kkeutText = Label(kBox.transform, new Vector2(0, 4), new Vector2(160, 60), "0", 42, Color.white);
            Label(kBox.transform, new Vector2(0, -30), new Vector2(160, 24), "끗", 16, new Color(1, 1, 1, 0.8f));
            kkeutPulse = kBox.gameObject.AddComponent<Pulse>();

            Label(s, new Vector2(0, 62), new Vector2(40, 60), "×", 40, UIFactory.Cream);

            Image bBox = UIFactory.CreatePanel("BaeBox", s, new Vector2(94, 62), new Vector2(170, 86), UIFactory.Red);
            baeText = Label(bBox.transform, new Vector2(0, 4), new Vector2(160, 60), "0", 42, Color.white);
            Label(bBox.transform, new Vector2(0, -30), new Vector2(160, 24), "배", 16, new Color(1, 1, 1, 0.8f));
            baePulse = bBox.gameObject.AddComponent<Pulse>();

            Image hBox = UIFactory.CreatePanel("HandsBox", s, new Vector2(-94, -50), new Vector2(170, 94), new Color(0, 0, 0, 0.35f));
            Label(hBox.transform, new Vector2(0, 26), new Vector2(160, 28), "내기", 20, quiet);
            handsText = Label(hBox.transform, new Vector2(0, -12), new Vector2(160, 52), "0", 42, new Color32(120, 180, 255, 255), true);

            Image dBox = UIFactory.CreatePanel("DiscardsBox", s, new Vector2(94, -50), new Vector2(170, 94), new Color(0, 0, 0, 0.35f));
            Label(dBox.transform, new Vector2(0, 26), new Vector2(160, 28), "버리기", 20, quiet);
            discardsText = Label(dBox.transform, new Vector2(0, -12), new Vector2(160, 52), "0", 42, new Color32(255, 130, 120, 255), true);

            Image cBox = UIFactory.CreatePanel("CoinBox", s, new Vector2(0, -150), new Vector2(360, 72), new Color(0, 0, 0, 0.35f));
            UIFactory.CreateImage("Coin", cBox.transform, new Vector2(-128, 0), new Vector2(54, 54), ArtLibrary.UI("coin"), Color.white);
            coinsText = Label(cBox.transform, new Vector2(30, 0), new Vector2(260, 60), "0 엽전", 36, UIFactory.Gold, true);
            coinPulse = coinsText.gameObject.AddComponent<Pulse>();

            anteText = Label(s, new Vector2(0, -214), new Vector2(370, 36), "", 21, quiet);
            anteText.fontStyle = FontStyle.Normal;

            hunsuBtn = UIFactory.CreateButton("Hunsu", s, new Vector2(0, -282), new Vector2(360, 66), "훈수 (H)", new Color32(126, 72, 170, 255), OnHunsuClicked, 26);
            jokboBtn = UIFactory.CreateButton("JokboTable", s, new Vector2(-92, -360), new Vector2(176, 58), "족보표", new Color32(36, 116, 110, 255), ShowJokboTable, 24);
            deckBtn = UIFactory.CreateButton("DeckView", s, new Vector2(92, -360), new Vector2(176, 58), "덱 보기", new Color32(36, 116, 110, 255), ShowDeckView, 24);
            muteBtn = UIFactory.CreateButton("Mute", s, new Vector2(-92, -436), new Vector2(176, 52), "소리 끄기 (M)", new Color32(60, 56, 70, 255), ToggleMute, 20);
            menuBtn = UIFactory.CreateButton("Menu", s, new Vector2(92, -436), new Vector2(176, 52), "처음 화면", new Color32(60, 56, 70, 255), ShowTitle, 20);
        }

        private void BuildCharmBar()
        {
            charmCountText = UIFactory.CreateText("CharmCount", gameLayer, new Vector2(-292, CharmBarY), new Vector2(140, 90), "부적\n0 / 5", 24, UIFactory.Cream, TextAnchor.MiddleCenter, true);
            UIFactory.AddShadow(charmCountText);

            for (int i = 0; i < GameConfig.CharmSlots; i++)
            {
                Vector2 pos = new Vector2(150 + (i - 2) * 150, CharmBarY);
                charmSlots[i] = CharmSlotView.Create(gameLayer, pos);
                charmSlots[i].HoverChanged = OnCharmHover;
                charmSlots[i].Clicked = OnCharmTapped;

                int index = i;
                sellButtons[i] = UIFactory.CreateButton("Sell", gameLayer, new Vector2(pos.x, CharmBarY - 112), new Vector2(116, 40), "팔기", new Color32(150, 110, 40, 255), () => OnSellClicked(index), 19);
                sellButtons[i].SetActive(false);
            }

            synergyText = UIFactory.CreateText("Synergy", gameLayer, new Vector2(150, 306), new Vector2(1200, 32), "", 20, new Color32(255, 225, 150, 255), TextAnchor.MiddleCenter, false, true);
            UIFactory.AddOutline(synergyText, new Color(0, 0, 0, 0.8f), 1.5f);
        }

        private void BuildDeckPile()
        {
            deckImage = UIFactory.CreateImage("Deck", gameLayer, DeckPos, new Vector2(130, 195), ArtLibrary.CardBack, Color.white, true);
            UIFactory.CreateImage("DeckShadow", deckImage.transform, new Vector2(-6, -6), new Vector2(130, 195), ArtLibrary.CardBack, new Color(0.5f, 0.5f, 0.5f, 1f)).transform.SetAsFirstSibling();
            Button b = deckImage.gameObject.AddComponent<Button>();
            b.onClick.AddListener(ShowDeckView);
            deckImage.gameObject.AddComponent<ButtonPop>();
            deckCountText = UIFactory.CreateText("DeckCount", gameLayer, DeckPos + new Vector2(0, -124), new Vector2(200, 34), "", 22, UIFactory.Cream, TextAnchor.MiddleCenter, false, true);
            UIFactory.AddShadow(deckCountText);
        }

        private void BuildActionBar()
        {
            RectTransform bar = UIFactory.Stretch("ActionBar", gameLayer);
            actionBar = bar.gameObject;
            playBtn = UIFactory.CreateButton("Play", bar, new Vector2(-80, -462), new Vector2(240, 76), "내기", UIFactory.Blue, OnPlayClicked, 32);
            sortMonthBtn = UIFactory.CreateButton("SortMonth", bar, new Vector2(122, -462), new Vector2(150, 58), "달 순", new Color32(70, 64, 82, 255), () => SetSort(false), 24);
            sortTypeBtn = UIFactory.CreateButton("SortType", bar, new Vector2(284, -462), new Vector2(150, 58), "종류 순", new Color32(70, 64, 82, 255), () => SetSort(true), 24);
            discardBtn = UIFactory.CreateButton("Discard", bar, new Vector2(486, -462), new Vector2(240, 76), "버리기", UIFactory.Red, OnDiscardClicked, 32);
        }

        private void BuildTooltip()
        {
            Image panel = UIFactory.CreatePanel("Tooltip", root, Vector2.zero, new Vector2(380, 190), new Color32(16, 14, 24, 240));
            tooltip = panel.rectTransform;
            tooltipTitle = UIFactory.CreateText("Title", tooltip, new Vector2(0, 62), new Vector2(350, 40), "", 26, UIFactory.Gold, TextAnchor.MiddleLeft, true);
            tooltipBody = UIFactory.CreateText("Body", tooltip, new Vector2(0, -22), new Vector2(350, 120), "", 20, UIFactory.Cream, TextAnchor.UpperLeft);
            tooltip.gameObject.SetActive(false);
        }

        private void BuildRotateNotice()
        {
            RectTransform layer = UIFactory.Stretch("RotateNotice", root);
            Image dim = layer.gameObject.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.03f, 0.08f, 0.96f);
            dim.raycastTarget = true;
            UIFactory.CreateImage("Card", layer, new Vector2(0, 120), new Vector2(200, 300), ArtLibrary.CardBack, Color.white).rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            Text t = UIFactory.CreateText("Text", layer, new Vector2(0, -160), new Vector2(1600, 200),
                "폰을 가로로 돌려 주세요\n<size=36>끗발은 가로 화면에서 즐기는 게임이에요</size>", 64, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.AddOutline(t, Color.black, 3f);
            rotateNotice = layer.gameObject;
            rotateNotice.SetActive(false);
        }

        private void UpdateRotateNotice()
        {
            if (rotateNotice == null) return;
            bool portrait = Screen.height > Screen.width * 1.05f;
            if (rotateNotice.activeSelf != portrait)
            {
                rotateNotice.SetActive(portrait);
                rotateNotice.transform.SetAsLastSibling();
            }
        }

        // ------------------------------------------------------------------ 갱신

        private void RefreshHud()
        {
            if (run == null) return;

            bool inRound = state == GameState.Playing || state == GameState.Busy || state == GameState.RoundWon;
            int shownTarget = inRound ? run.Target : GameConfig.Target(run.Ante, run.Blind);
            BossType shownBoss = inRound ? run.Boss : (run.IsBossBlind ? BossRule.ForAnte(run.Ante) : BossType.None);

            stageText.text = $"{run.Ante}고개 · {GameConfig.BlindName(run.Blind)}";
            bossText.text = shownBoss == BossType.None ? "평범한 판" : $"{BossRule.Name(shownBoss)}\n{BossRule.Description(shownBoss)}";
            targetLabel.text = inRound ? "목표 끗" : "다음 판 목표";
            targetText.text = shownTarget.ToString("N0");
            roundScoreText.text = (inRound ? run.RoundScore : 0).ToString("N0");
            handsText.text = run.HandsLeft.ToString();
            discardsText.text = run.DiscardsLeft.ToString();
            coinsText.text = $"{run.Coins} 엽전";
            anteText.text = $"고개 {run.Ante} / {GameConfig.Antes}   ·   판 {run.Blind + 1} / {GameConfig.BlindsPerAnte}";
            deckCountText.text = inRound ? $"덱 {run.Deck.DrawCount} / {run.Deck.TotalCount}" : $"덱 {run.Deck.TotalCount}장";
            hunsuBtn.Label.text = $"훈수 (H) · {run.HunsuLeft}번 남음";
            muteBtn.Label.text = audioManager != null && audioManager.Muted ? "소리 켜기 (M)" : "소리 끄기 (M)";

            bool playing = state == GameState.Playing;
            hunsuBtn.Interactable = playing && run.HunsuLeft > 0;
            playBtn.Interactable = playing && selected.Count > 0 && run.HandsLeft > 0;
            discardBtn.Interactable = playing && selected.Count > 0 && run.DiscardsLeft > 0;
            playBtn.Label.text = selected.Count > 0 ? $"내기 ({selected.Count})" : "내기";
            discardBtn.Label.text = selected.Count > 0 ? $"버리기 ({selected.Count})" : "버리기";
            sortMonthBtn.Background.color = sortByType ? new Color32(70, 64, 82, 255) : new Color32(150, 120, 60, 255);
            sortTypeBtn.Background.color = sortByType ? new Color32(150, 120, 60, 255) : new Color32(70, 64, 82, 255);

            RefreshCharms();
        }

        private void RefreshCharms()
        {
            for (int i = 0; i < charmSlots.Length; i++)
            {
                CharmData charm = i < run.Charms.Count ? run.Charms[i] : null;
                charmSlots[i].SetCharm(charm, charm != null && charm == run.SealedCharm);

                bool showSell = state == GameState.Shop && charm != null;
                sellButtons[i].SetActive(showSell);
                if (showSell) sellButtons[i].Label.text = $"팔기 +{ShopManager.SellPrice(charm)}";
            }

            charmCountText.text = $"부적\n{run.Charms.Count} / {GameConfig.CharmSlots}";
            CharmSynergyResult synergy = synergyCalculator.Calculate(run.Charms, run.SealedCharm);
            synergyText.text = state == GameState.Shop ? "" : synergy.Summary();
        }

        private void SetScoreBoxes(float kkeut, float bae)
        {
            kkeutText.text = ScoreCalculator.FormatNumber(kkeut);
            baeText.text = ScoreCalculator.FormatNumber(bae);
        }

        private void Toast(string message, float seconds = 2.6f)
        {
            // 장터에서는 진열대를 가리지 않게 위쪽에 표시
            toastText.rectTransform.anchoredPosition = state == GameState.Shop ? new Vector2(150, 185) : new Vector2(150, -30);
            toastText.text = message;
            toastText.color = UIFactory.Cream;
            toastTimer = seconds;
        }

        private void UpdateToast()
        {
            if (toastTimer <= 0f) return;
            toastTimer -= Time.unscaledDeltaTime;
            Color c = toastText.color;
            c.a = Mathf.Clamp01(toastTimer / 0.4f);
            toastText.color = c;
            if (toastTimer <= 0f) toastText.text = "";
        }

        // ------------------------------------------------------------------ 말풍선

        private void ShowTooltip(object owner, string title, string body)
        {
            tooltipPinned = false;
            tooltipOwner = owner;
            tooltipTitle.text = title;
            tooltipBody.text = body;
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
            UpdateTooltipPosition();
        }

        /// <summary>폰용: 정해진 자리에 설명을 띄우고, 화면 어디든 다시 누를 때까지 유지합니다.</summary>
        private void ShowPinnedTooltip(object owner, string title, string body, Vector2 pos)
        {
            ShowTooltip(owner, title, body);
            tooltipPinned = true;
            tooltipPinnedAt = Time.unscaledTime;
            pos.x = Mathf.Clamp(pos.x, -960 + 200, 960 - 200);
            pos.y = Mathf.Clamp(pos.y, -540 + 100, 540 - 100);
            tooltip.anchoredPosition = pos;
        }

        private void UpdatePinnedTooltip()
        {
            if (!tooltipPinned || Pointer.current == null) return;
            if (Pointer.current.press.wasPressedThisFrame && Time.unscaledTime - tooltipPinnedAt > 0.25f)
            {
                tooltipPinned = false;
                HideTooltip();
            }
        }

        private void HideTooltip(object owner = null)
        {
            if (owner != null && tooltipPinned) return;     // 손을 뗄 때 생기는 '나가기' 신호는 무시
            if (owner != null && owner != tooltipOwner) return;
            tooltipPinned = false;
            tooltipOwner = null;
            if (tooltip != null) tooltip.gameObject.SetActive(false);
        }

        private void UpdateTooltipPosition()
        {
            if (tooltip == null || !tooltip.gameObject.activeSelf || tooltipPinned || Pointer.current == null) return;
            Vector2 screen = Pointer.current.position.ReadValue();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local)) return;

            Vector2 pos = local + new Vector2(210, -40);
            if (pos.x > 960 - 200) pos.x = local.x - 210;
            pos.y = Mathf.Clamp(pos.y, -540 + 100, 540 - 100);
            tooltip.anchoredPosition = pos;
        }

        private void OnCharmHover(CharmSlotView slot, bool enter)
        {
            if (tooltipPinned) return;
            if (!enter || slot.Charm == null)
            {
                HideTooltip(slot);
                return;
            }

            ShowTooltip(slot, slot.Charm.Name, CharmBody(slot.Charm));
        }

        /// <summary>폰: 부적을 톡 누르면 부적 아래에 설명이 뜹니다.</summary>
        private void OnCharmTapped(CharmSlotView slot)
        {
            if (slot.Charm == null || run == null) return;
            ShowPinnedTooltip(slot, slot.Charm.Name, CharmBody(slot.Charm), slot.Rect.anchoredPosition + new Vector2(0, -200));
        }

        private string CharmBody(CharmData c)
        {
            string body = $"{c.Description}\n<color=#C9A66B>{CharmData.TagName(c.Tag)} · {c.RarityName} · 팔면 {ShopManager.SellPrice(c)}엽전</color>";
            if (c == run.SealedCharm) body += "\n<color=#FF7766>대장 도깨비가 봉인 중!</color>";
            return body;
        }

        private void OnCardHover(CardView view, bool enter)
        {
            if (tooltipPinned) return;
            if (!enter)
            {
                HideTooltip(view);
                return;
            }

            CardInfo(view, out string title, out string body);
            ShowTooltip(view, title, body);
        }

        /// <summary>폰: 카드를 꾹 누르면 카드 위에 설명이 뜹니다.</summary>
        private void OnCardLongPressed(CardView view)
        {
            CardInfo(view, out string title, out string body);
            ShowPinnedTooltip(view, title, body, view.TargetPos + new Vector2(0, 240));
        }

        private static void CardInfo(CardView view, out string title, out string body)
        {
            if (view.FaceDown)
            {
                title = "뒤집힌 카드";
                body = "대장 도깨비가 뒤집어 놓았어요.\n내면 무슨 카드인지 보여요.";
                return;
            }

            HwatuCard c = view.Card;
            title = c.DisplayName;
            body = $"카드 끗 {c.Kkeut}   ·   {SeasonName(c.Season)}";
            if (c.GildBonus > 0) body += $"\n금박 +{c.GildBonus}끗";
            if (c.Painted) body += $"\n덧칠로 {HwatuCard.TypeShortName(c.Type)}이(가) 됨";
        }

        private static string SeasonName(Season season)
        {
            switch (season)
            {
                case Season.Spring: return "봄";
                case Season.Summer: return "여름";
                case Season.Autumn: return "가을";
                default: return "겨울";
            }
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
