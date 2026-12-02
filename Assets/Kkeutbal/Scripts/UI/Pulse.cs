using UnityEngine;

namespace Kkeutbal
{
    /// <summary>숫자가 바뀔 때 상자가 "통" 하고 커졌다 돌아오는 효과.</summary>
    public sealed class Pulse : MonoBehaviour
    {
        private float amount;

        public void Hit(float strength = 0.2f) => amount = Mathf.Max(amount, strength);

        private void Update()
        {
            amount = Mathf.MoveTowards(amount, 0f, Time.unscaledDeltaTime * 1.2f);
            float s = 1f + amount;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
