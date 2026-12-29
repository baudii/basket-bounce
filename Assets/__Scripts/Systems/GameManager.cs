using UnityEngine;
using UnityEngine.Events;

namespace BasketBounce.Systems
{
    public class GameManager
    {
        public readonly UnityEvent OnInGameEnterEvent = new();
        public readonly UnityEvent OnInGameExitEvent = new();
        public readonly UnityEvent OnGameOverEvent = new();

        public bool IsPlaying { get; private set; }
        public double PlaySeconds { get; private set; }

        public void Tick(float deltaTime)
        {
            if (IsPlaying) PlaySeconds += deltaTime;
        }

        public void ResumeGame()
        {
            if (IsPlaying) return;
            IsPlaying = true;
            Time.timeScale = 1;
            OnInGameEnterEvent.Invoke();
        }

        public void Pause()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            Time.timeScale = 0;
            OnInGameExitEvent.Invoke();
        }

        public void GameOver()
        {
            if (!IsPlaying) return;
            GameAnalytics.Fail();
            OnGameOverEvent.Invoke();
        }
    }
}
