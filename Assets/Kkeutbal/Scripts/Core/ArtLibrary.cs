using System.Collections.Generic;
using UnityEngine;

namespace Kkeutbal
{
    /// <summary>
    /// 그림·글꼴 불러오기.  [3강 Dictionary 캐시]
    /// Resources/Art 폴더의 그림을 한 번만 불러오고, 이름(Key)으로 Sprite(Value)를 재사용합니다.
    /// 그림 파일이 없으면 단색 그림으로 대신해서 게임이 멈추지 않게 합니다.
    /// </summary>
    public static class ArtLibrary
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        private static Font sansFont;
        private static Font serifFont;
        private static Sprite whiteSprite;

        public static Sprite Card(int id) => Load($"Art/Cards/card_{id:00}");
        public static Sprite CardBack => Load("Art/Cards/card_back");
        public static Sprite Charm(string key) => Load($"Art/Charms/charm_{key}");
        public static Sprite Dokkaebi(string key) => Load($"Art/Dokkaebi/{key}");
        public static Sprite UI(string key) => Load($"Art/UI/{key}");

        /// <summary>둥근 모서리 패널 (9-slice: 크기를 바꿔도 모서리가 찌그러지지 않음)</summary>
        public static Sprite Panel => Load("Art/UI/panel", 32f);
        public static Sprite PanelBorder => Load("Art/UI/panel_border", 32f);

        public static Sprite Load(string path, float border = 0f)
        {
            string key = path + "#" + border;
            if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D texture = Resources.Load<Texture2D>(path);
            Sprite sprite;

            if (texture != null)
            {
                sprite = Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    new Vector4(border, border, border, border));
                sprite.name = path;
            }
            else
            {
                Debug.LogWarning($"[끗발] 그림을 찾지 못했습니다: Resources/{path}.png");
                sprite = White;
            }

            cache[key] = sprite;
            return sprite;
        }

        public static Sprite White
        {
            get
            {
                if (whiteSprite != null) return whiteSprite;
                Texture2D tex = new Texture2D(4, 4);
                Color[] pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                return whiteSprite;
            }
        }

        /// <summary>본문 글꼴 (Noto Sans KR). 없으면 윈도우 맑은 고딕.</summary>
        public static Font Sans
        {
            get
            {
                if (sansFont == null) sansFont = LoadFont("Fonts/KkeutbalSans");
                return sansFont;
            }
        }

        /// <summary>제목 글꼴 (Noto Serif KR Black). 없으면 본문 글꼴.</summary>
        public static Font Serif
        {
            get
            {
                if (serifFont == null)
                {
                    serifFont = Resources.Load<Font>("Fonts/KkeutbalSerif");
                    if (serifFont == null) serifFont = Sans;
                }
                return serifFont;
            }
        }

        private static Font LoadFont(string path)
        {
            Font font = Resources.Load<Font>(path);
            if (font != null) return font;

            Debug.LogWarning("[끗발] 글꼴 파일이 없어 윈도우 글꼴을 사용합니다.");
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim", "Arial" }, 32);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }
}
