using BasketBounce.Gameplay;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Systems;
using UnityEngine;

namespace BasketBounce.UI
{
    public class GameController : MonoBehaviour
    {
        [SerializeField] GameSettings settings;
        [SerializeField] GameObject mainMenu;
        [SerializeField] GameplayEntry gameplay;
        [SerializeField] UI_Manager hud;
        [SerializeField] LevelManager levels;
        [SerializeField] UI_MainMenuPlayButton playButton;

#if UNITY_EDITOR
        [SerializeField, Tooltip("Optional level to start directly in Play Mode")]
        LevelData testLevel;
#endif

        public GameManager Game { get; } = new();
        public LevelManager Levels => levels;
        bool initialized;

        // The menu reads progress in Start, after level saves have been migrated.
        void Awake() => levels.Init(Game);

        void Start()
        {
            settings.Init();
            playButton.Init(this);
#if UNITY_EDITOR
            if (testLevel != null)
            {
                Play(testLevel.GetComponentInParent<LevelSet>(true), testLevel.transform.GetSiblingIndex());
                return;
            }
#endif
            Home();
        }

        public void Play(LevelSet section, int level)
        {
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            mainMenu.SetActive(false);
            gameplay.gameObject.SetActive(true);

            if (!initialized)
            {
                gameplay.Init(Game, levels);
                hud.Init(this, gameplay);
                initialized = true;
            }

            levels.OpenSet(section, level);
        }

        public void Home()
        {
            Game.Pause();
            levels.CloseSet();
            gameplay.gameObject.SetActive(false);
            Time.timeScale = 1;
            mainMenu.SetActive(true);
        }
    }
}
