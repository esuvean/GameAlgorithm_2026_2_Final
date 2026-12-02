using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>부적 칸 1개. 비어 있으면 점선 칸, 부적이 있으면 부적 그림을 보여 줍니다.</summary>
    public sealed class CharmSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public static readonly Vector2 Size = new Vector2(118, 170);

        public CharmData Charm { get; private set; }
        public RectTransform Rect { get; private set; }

        public Action<CharmSlotView, bool> HoverChanged;
        public Action<CharmSlotView> Clicked;       // 폰: 톡 누르면 부적 설명

        private Image frame;
        private Image art;
        private Image sealMark;
        private Text sealText;
        private Text tagText;
        private Image glow;
        private float punch;
        private float baseY;

        public static CharmSlotView Create(Transform parent, Vector2 pos)
        {
            RectTransform rt = UIFactory.Rect("CharmSlot", parent, pos, Size);
            CharmSlotView view = rt.gameObject.AddComponent<CharmSlotView>();
            view.Rect = rt;
            view.baseY = pos.y;
            view.Build();
            return view;
        }

        private void Build()
        {
            glow = UIFactory.CreateImage("Glow", Rect, Vector2.zero, Size + new Vector2(40, 40), ArtLibrary.UI("glow"), new Color(1f, 0.8f, 0.3f, 0f));
            frame = UIFactory.CreateImage("Frame", Rect, Vector2.zero, Size, ArtLibrary.PanelBorder, new Color(0.95f, 0.8f, 0.4f, 0.35f), true);
            art = UIFactory.CreateImage("Art", Rect, Vector2.zero, Size, null, Color.white, false);
            tagText = UIFactory.CreateText("Tag", Rect, new Vector2(0, -98), new Vector2(140, 26), "", 17, UIFactory.Cream, TextAnchor.MiddleCenter, false, true);
            UIFactory.AddOutline(tagText, new Color(0, 0, 0, 0.8f), 1.5f);
            sealMark = UIFactory.CreateImage("Seal", Rect, Vector2.zero, Size, ArtLibrary.Panel, new Color(0.1f, 0.05f, 0.1f, 0.78f));
            sealText = UIFactory.CreateText("SealText", sealMark.transform, Vector2.zero, Size, "봉인", 34, UIFactory.Red, TextAnchor.MiddleCenter, true, true);
            UIFactory.AddOutline(sealText, Color.black, 2f);
            SetCharm(null, false);
        }

        public void SetCharm(CharmData charm, bool sealedNow)
        {
            Charm = charm;
            art.enabled = charm != null;
            if (charm != null) art.sprite = ArtLibrary.Charm(charm.Key);
            frame.color = charm == null ? new Color(0.95f, 0.8f, 0.4f, 0.35f) : new Color(0, 0, 0, 0);
            tagText.text = charm == null ? "" : CharmData.TagShortName(charm.Tag) + " 기운";
            tagText.color = TagColor(charm == null ? CharmTag.None : charm.Tag);
            sealMark.gameObject.SetActive(charm != null && sealedNow);
        }

        public static Color TagColor(CharmTag tag)
        {
            switch (tag)
            {
                case CharmTag.Cheong: return new Color32(120, 190, 255, 255);
                case CharmTag.Jeok: return new Color32(255, 120, 110, 255);
                case CharmTag.Hwang: return new Color32(255, 215, 110, 255);
                case CharmTag.Heuk: return new Color32(200, 170, 255, 255);
                default: return UIFactory.Cream;
            }
        }

        public void Punch() => punch = 0.25f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            punch = Mathf.MoveTowards(punch, 0f, dt * 0.8f);
            float s = 1f + punch;
            Rect.localScale = new Vector3(s, s, 1f);
            Rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 40f) * punch * 20f);
            // 부적이 살짝 둥실둥실
            float bob = Charm != null ? Mathf.Sin(Time.unscaledTime * 1.6f + transform.GetSiblingIndex()) * 3f : 0f;
            Rect.anchoredPosition = new Vector2(Rect.anchoredPosition.x, baseY + bob);
            glow.color = new Color(1f, 0.8f, 0.3f, punch * 3f);
        }

        public void OnPointerEnter(PointerEventData eventData) => HoverChanged?.Invoke(this, true);
        public void OnPointerExit(PointerEventData eventData) => HoverChanged?.Invoke(this, false);
        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(this);
    }
}
