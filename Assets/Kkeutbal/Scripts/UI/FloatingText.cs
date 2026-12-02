using UnityEngine;
using UnityEngine.UI;

namespace Kkeutbal
{
    /// <summary>점수가 "+15 끗" 처럼 튀어 올랐다가 사라지는 글자.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private Text text;
        private RectTransform rt;
        private float life;
        private float maxLife;
        private Vector2 velocity;

        public static void Spawn(Transform parent, Vector2 pos, string message, Color color, int size = 34, float duration = 0.9f)
        {
            Text t = UIFactory.CreateText("Float", parent, pos, new Vector2(420, 80), message, size, color, TextAnchor.MiddleCenter, true, true);
            UIFactory.AddOutline(t, new Color(0, 0, 0, 0.95f), 3f);
            FloatingText ft = t.gameObject.AddComponent<FloatingText>();
            ft.text = t;
            ft.rt = t.rectTransform;
            ft.life = ft.maxLife = duration;
            ft.velocity = new Vector2(Random.Range(-20f, 20f), 120f);
            ft.rt.localScale = Vector3.one * 0.4f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            life -= dt;
            float t = 1f - life / maxLife;
            rt.anchoredPosition += velocity * dt;
            velocity *= 1f - 3f * dt;
            float scale = t < 0.15f ? Mathf.Lerp(0.4f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 1f, (t - 0.15f) / 0.2f);
            rt.localScale = Vector3.one * scale;
            Color c = text.color;
            c.a = life < 0.3f ? life / 0.3f : 1f;
            text.color = c;
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
