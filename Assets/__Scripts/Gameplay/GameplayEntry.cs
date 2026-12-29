using BasketBounce.Ads;
using BasketBounce.Gameplay.Visuals;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Systems;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BasketBounce.Gameplay
{
    public class GameplayEntry : MonoBehaviour
    {
		[SerializeField] Ball ball;
		[SerializeField] DollyCameraController dolly;
		[SerializeField] FinishIconHelper finishIconHelper;
		[SerializeField] ReflectionLine reflectionLine;
		[SerializeField] GestureDetector gestureDetector;
		[SerializeField] EventSystem eventSystem;
		[SerializeField] AdManager adManagerPrefab;

		public Ball Ball => ball;
		public DollyCameraController Dolly => dolly;
		public GestureDetector Gestures => gestureDetector;
		public AdManager Ads { get; private set; }

		public void Init(GameManager gameManager, LevelManager levelManager)
		{
			gestureDetector.Init(gameManager, eventSystem, dolly.TrySkipIntro);
			ball.Init(gameManager, levelManager, gestureDetector, reflectionLine);
			dolly.Init(levelManager, ball.transform);
			finishIconHelper.Init(levelManager);

#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
            if (adManagerPrefab != null)
            {
                Ads = Instantiate(adManagerPrefab, transform);
                Ads.Init(gameManager, levelManager);
            }
            else
                Debug.LogWarning("[Ads] Missing AdManager prefab.");
#endif

		}
	}
}
