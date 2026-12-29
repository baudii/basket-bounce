using BasketBounce.Gameplay;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Systems;
using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField] Button rateButton;
        [SerializeField] string iosAppStoreId;

        const string PlayedKey = "Review.PlaySeconds";
        const string WinsKey = "Review.Wins";
        const string OfferedKey = "Review.Offered";
        float previousPlaySeconds;
        string reviewUrl;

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
            previousPlaySeconds = PlayerPrefs.GetFloat(PlayedKey);
            reviewUrl = StoreLink();
            rateButton.gameObject.SetActive(reviewUrl != null);
            rateButton.onClick.AddListener(RateGame);
#if UNITY_EDITOR
            if (testLevel != null)
            {
                Play(testLevel.GetComponentInParent<LevelSet>(true), testLevel.transform.GetSiblingIndex());
                return;
            }
#endif
            Home();
        }

        void Update() => Game.Tick(Time.deltaTime);

        string StoreLink()
        {
#if UNITY_ANDROID || UNITY_EDITOR
            string store = Application.installerName == "com.android.vending"
                ? "https://play.google.com/store/apps/details?id="
                : "https://www.rustore.ru/catalog/app/";
            return store + Application.identifier;
#elif UNITY_IOS
            return ulong.TryParse(iosAppStoreId, out var id)
                ? $"https://apps.apple.com/app/id{id}?action=write-review" : null;
#else
            return null;
#endif
        }

        void SavePlayTime()
        {
            if (!PlayerPrefs.HasKey(OfferedKey))
                PlayerPrefs.SetFloat(PlayedKey, previousPlaySeconds + (float)Game.PlaySeconds);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SavePlayTime();
        }

        void OnApplicationQuit() => SavePlayTime();

        public bool OfferReviewAfterWin()
        {
            if (reviewUrl == null || PlayerPrefs.HasKey(OfferedKey)) return false;
            SavePlayTime();
            int wins = PlayerPrefs.GetInt(WinsKey) + 1;
            PlayerPrefs.SetInt(WinsKey, wins);
            if (wins < 5 || previousPlaySeconds + Game.PlaySeconds < 180 ||
                (gameplay.Ads != null && gameplay.Ads.RecentlyAdvertised)) return false;

            PlayerPrefs.SetInt(OfferedKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        public void RateGame()
        {
            if (reviewUrl == null) return;
            PlayerPrefs.SetInt(OfferedKey, 1);
            PlayerPrefs.Save();
#if UNITY_EDITOR
            Debug.Log($"[Review] {reviewUrl}");
#else
            Application.OpenURL(reviewUrl);
#endif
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
            if (initialized) SavePlayTime();
            Game.Pause();
            levels.CloseSet();
            gameplay.gameObject.SetActive(false);
            Time.timeScale = 1;
            mainMenu.SetActive(true);
        }
    }
}
