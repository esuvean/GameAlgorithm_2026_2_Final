using UnityEngine;

namespace Kkeutbal
{
    /// <summary>
    /// 어떤 씬에서 Play를 눌러도 게임이 자동으로 시작되도록 KkeutbalGame을 하나 만들어 줍니다.
    /// (씬에 이미 있으면 아무것도 하지 않습니다.)
    /// </summary>
    public static class KkeutbalBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindFirstObjectByType<KkeutbalGame>() != null) return;
            new GameObject("KkeutbalGame").AddComponent<KkeutbalGame>();
        }
    }
}
