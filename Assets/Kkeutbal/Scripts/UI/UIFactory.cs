using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>
    /// 코드로 UI를 만드는 도우미.
    /// 모든 좌표는 1920×1080 화면의 "가운데"를 (0,0)으로 하는 픽셀 단위입니다.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color Ink = new Color32(36, 30, 28, 255);
        public static readonly Color Cream = new Color32(250, 240, 214, 255);
        public static readonly Color Gold = new Color32(232, 184, 72, 255);
        public static readonly Color Red = new Color32(204, 52, 44, 255);
        public static readonly Color Blue = new Color32(46, 110, 196, 255);
        public static readonly Color Green = new Color32(52, 140, 92, 255);
        public static readonly Color PanelDark = new Color32(20, 18, 30, 225);
        public static readonly Color PanelMid = new Color32(40, 34, 52, 235);

        public static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모를 꽉 채우는 레이어 (가운데 기준 좌표 유지)</summary>
        public static RectTransform Stretch(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image CreateImage(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite, Color color, bool raycast = false)
        {
            RectTransform rt = Rect(name, parent, pos, size);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static Image CreatePanel(string name, Transform parent, Vector2 pos, Vector2 size, Color color, bool raycast = false)
        {
            return CreateImage(name, parent, pos, size, ArtLibrary.Panel, color, raycast);
        }

        public static Text CreateText(string name, Transform parent, Vector2 pos, Vector2 size, string text, int fontSize,
            Color color, TextAnchor align = TextAnchor.MiddleCenter, bool serif = false, bool bold = false)
        {
            RectTransform rt = Rect(name, parent, pos, size);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = serif ? ArtLibrary.Serif : ArtLibrary.Sans;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.lineSpacing = 1.05f;
            if (bold) t.fontStyle = FontStyle.Bold;
            return t;
        }

        public static void AddShadow(Graphic graphic, float distance = 3f, float alpha = 0.6f)
        {
            Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, alpha);
            shadow.effectDistance = new Vector2(distance, -distance);
        }

        public static void AddOutline(Graphic graphic, Color color, float size = 2f)
        {
            Outline outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(size, -size);
        }

        /// <summary>버튼 = 둥근 패널 + 글자. 눌렀을 때 살짝 작아지는 효과 포함.</summary>
        public static UIButton CreateButton(string name, Transform parent, Vector2 pos, Vector2 size, string label,
            Color color, Action onClick, int fontSize = 28)
        {
            Image bg = CreatePanel(name, parent, pos, size, color, true);
            Button button = bg.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.75f);
            colors.colorMultiplier = 1.2f;
            button.colors = colors;
            button.targetGraphic = bg;

            Text text = CreateText("Label", bg.transform, Vector2.zero, size - new Vector2(16, 8), label, fontSize, Color.white, TextAnchor.MiddleCenter, false, true);
            AddShadow(text, 2f, 0.5f);

            if (onClick != null) button.onClick.AddListener(new UnityAction(onClick));
            bg.gameObject.AddComponent<ButtonPop>();

            return new UIButton { Button = button, Background = bg, Label = text };
        }
    }

    public sealed class UIButton
    {
        public Button Button;
        public Image Background;
        public Text Label;

        public bool Interactable
        {
            get => Button.interactable;
            set => Button.interactable = value;
        }

        public void SetActive(bool active) => Button.gameObject.SetActive(active);
    }
}
