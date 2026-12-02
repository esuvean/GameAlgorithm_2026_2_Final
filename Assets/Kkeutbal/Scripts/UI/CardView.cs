using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>
    /// 화면에 보이는 카드 1장.
    /// 목표 위치(TargetPos)만 정해 주면 Update에서 부드럽게 따라갑니다.
    /// 클릭하면 선택, 마우스를 올리면 살짝 떠오릅니다.
    /// </summary>
    public sealed class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public static readonly Vector2 Size = new Vector2(150, 225);

        public HwatuCard Card { get; private set; }
        public RectTransform Rect { get; private set; }
        public bool Selected { get; private set; }
        public bool FaceDown { get; private set; }
        public bool Hovered { get; private set; }

        public Vector2 TargetPos;
        public float TargetRot;
        public float TargetScale = 1f;
        public bool Interactable = true;

        public Action<CardView> Clicked;
        public Action<CardView, bool> HoverChanged;
        public Action<CardView> LongPressed;        // 폰: 꾹 누르면 카드 설명

        private const float LongPressTime = 0.45f;
        private bool pressing;
        private float pressStart;
        private bool longPressFired;

        private Image face;
        private Image glow;
        private Image shadow;
        private Text badge;
        private float punch;
        private float shake;

        public static CardView Create(Transform parent, HwatuCard card, Vector2 startPos)
        {
            RectTransform rt = UIFactory.Rect("Card " + card.DisplayName, parent, startPos, Size);
            CardView view = rt.gameObject.AddComponent<CardView>();
            view.Rect = rt;
            view.Card = card;
            view.TargetPos = startPos;
            view.Build();
            return view;
        }

        private void Build()
        {
            shadow = UIFactory.CreateImage("Shadow", Rect, new Vector2(8, -10), Size, ArtLibrary.Panel, new Color(0, 0, 0, 0.45f));
            glow = UIFactory.CreateImage("Glow", Rect, Vector2.zero, Size + new Vector2(34, 34), ArtLibrary.UI("glow"), new Color(1f, 0.85f, 0.35f, 0f));
            face = UIFactory.CreateImage("Face", Rect, Vector2.zero, Size, ArtLibrary.Card(Card.Id), Color.white, true);
            badge = UIFactory.CreateText("Badge", Rect, new Vector2(0, 92), new Vector2(150, 30), "", 18, UIFactory.Gold, TextAnchor.MiddleCenter, false, true);
            UIFactory.AddOutline(badge, new Color(0, 0, 0, 0.9f), 2f);
            RefreshBadge();
        }

        /// <summary>금박·덧칠 강화 표시</summary>
        public void RefreshBadge()
        {
            string text = "";
            if (Card.GildBonus > 0) text += $"금박 +{Card.GildBonus}";
            if (Card.Painted) text += (text.Length > 0 ? " · " : "") + $"덧칠:{HwatuCard.TypeShortName(Card.Type)}";
            badge.text = FaceDown ? "" : text;
        }

        public void SetSelected(bool value)
        {
            Selected = value;
        }

        public void SetFaceDown(bool value)
        {
            FaceDown = value;
            face.sprite = value ? ArtLibrary.CardBack : ArtLibrary.Card(Card.Id);
            RefreshBadge();
        }

        public void Punch(float amount = 0.18f) => punch = Mathf.Max(punch, amount);
        public void Shake() => shake = 0.35f;

        public void SetDim(bool dim) => face.color = dim ? new Color(0.45f, 0.45f, 0.5f, 1f) : Color.white;

        public void SnapToTarget()
        {
            Rect.anchoredPosition = TargetPos;
            Rect.localRotation = Quaternion.Euler(0, 0, TargetRot);
        }

        private void Update()
        {
            if (pressing && !longPressFired && Time.unscaledTime - pressStart >= LongPressTime)
            {
                longPressFired = true;
                LongPressed?.Invoke(this);
            }

            float dt = Time.unscaledDeltaTime;
            float lift = (Selected ? 42f : 0f) + (Hovered && Interactable ? 14f : 0f);
            Vector2 target = TargetPos + new Vector2(0, lift);

            if (shake > 0f)
            {
                shake -= dt;
                target.x += Mathf.Sin(Time.unscaledTime * 70f) * 9f * shake / 0.35f;
            }

            float k = 1f - Mathf.Exp(-14f * dt);
            Rect.anchoredPosition = Vector2.Lerp(Rect.anchoredPosition, target, k);

            float rot = Mathf.LerpAngle(Rect.localEulerAngles.z, Hovered ? 0f : TargetRot, k);
            Rect.localRotation = Quaternion.Euler(0, 0, rot);

            punch = Mathf.MoveTowards(punch, 0f, dt * 0.9f);
            float scale = Mathf.Lerp(Rect.localScale.x, TargetScale + punch + (Hovered && Interactable ? 0.05f : 0f), 1f - Mathf.Exp(-20f * dt));
            Rect.localScale = new Vector3(scale, scale, 1f);

            float glowAlpha = Selected ? 0.9f : (punch > 0.01f ? punch * 4f : 0f);
            glow.color = new Color(1f, 0.85f, 0.35f, Mathf.Lerp(glow.color.a, glowAlpha, k));
            shadow.rectTransform.anchoredPosition = new Vector2(8, -10 - lift * 0.25f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (longPressFired) return;     // 꾹 눌러서 설명을 본 경우에는 선택하지 않음
            if (Interactable) Clicked?.Invoke(this);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressing = true;
            longPressFired = false;
            pressStart = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData eventData) => pressing = false;

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered = true;
            HoverChanged?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Hovered = false;
            HoverChanged?.Invoke(this, false);
        }
    }
}
