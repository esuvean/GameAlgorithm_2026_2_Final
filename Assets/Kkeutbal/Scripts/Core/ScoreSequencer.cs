using System.Collections.Generic;

namespace Kkeutbal
{
    /// <summary>
    /// 점수 연출 대기열.  [2강 Queue - FIFO]
    /// 점수 계산 단계(ScoreStep)를 순서대로 넣어 두고,
    /// 화면에서는 먼저 들어온 단계부터 하나씩 꺼내 "+15 끗" 같은 연출을 보여 줍니다.
    /// Enqueue O(1), Dequeue O(1)
    /// </summary>
    public sealed class ScoreSequencer
    {
        private readonly Queue<ScoreStep> queue = new Queue<ScoreStep>();

        public int Pending => queue.Count;

        public void Load(IEnumerable<ScoreStep> steps)
        {
            queue.Clear();
            foreach (ScoreStep step in steps)
                queue.Enqueue(step);
        }

        public bool TryNext(out ScoreStep step)
        {
            if (queue.Count == 0)
            {
                step = null;
                return false;
            }

            step = queue.Dequeue();
            return true;
        }

        public void Clear() => queue.Clear();
    }
}
