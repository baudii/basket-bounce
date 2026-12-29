using BasketBounce.Models;
using BasketBounce.Systems;
using UnityEngine;
using UnityEngine.Events;

namespace BasketBounce.Gameplay.Levels
{
	public class LevelManager : MonoBehaviour
	{
		#region Unity Events

		[HideInInspector]
		public UnityEvent<LevelData> OnLevelSetupEvent;
		[HideInInspector]
		public UnityEvent<LevelData> OnLevelIsLoadedEvent;
		[HideInInspector]
		public UnityEvent OnFinishedGameEvent;
		[HideInInspector]
		public UnityEvent<ScoreData> OnFinishedLevelEvent;
		[HideInInspector]
		public UnityEvent<LevelSet> OnLevelSetAvailable;

		#endregion

		LevelSet currentLevelSet;
		public LevelData CurrentLevelData { get; private set; }
		public int CurrentLevel { get; private set; }
		const int LaserIntroIndex = 3;
		const int InitialCharges = 3;
		const int StarsPerCharge = 10;
		const string SpentKey = "Laser.Spent";
		enum LaserState { Locked, On, Off }
		LaserState laser;
		int laserStars, spent;
		string LaserKey => $"Laser.{LevelSetId}.{CurrentLevel}";
		// Library 4 introduces the button. Only levels after the tutorial count toward rewards.
		static bool CountsForLaser(int setId, int index) => setId != 0 || index > LaserIntroIndex;
		public bool LaserAvailable => CurrentLevelData != null && (LevelSetId != 0 || CurrentLevel >= LaserIntroIndex);
		public bool LaserUnlocked => laser != LaserState.Locked;
		public bool HasLaser => laser == LaserState.On;
		public bool LaserTutorial => LaserAvailable && LevelSetId == 0 && CurrentLevel == LaserIntroIndex && !LaserUnlocked;
		public bool EarnedLaserCharge { get; private set; }
		int TotalCharges => InitialCharges + laserStars / StarsPerCharge;
		public int LaserCharges => testingLaserAd ? 0 : TotalCharges - spent;
		public bool NeedsLaserAd => LaserAvailable && !LaserUnlocked && !LaserTutorial && LaserCharges == 0;
		bool testingLaserAd;

#if UNITY_EDITOR
		[ContextMenu("Test laser ad for this visit")]
		void TestLaserAd()
		{
			if (!Application.isPlaying || !LaserAvailable || (LevelSetId == 0 && CurrentLevel == LaserIntroIndex))
			{
				Debug.Log("Start Library 5 or a later level in Play Mode first.");
				return;
			}
			testingLaserAd = true;
			laser = LaserState.Locked;
		}
#endif

		public void ToggleLaser()
		{
			if (!LaserAvailable || NeedsLaserAd) return;
			if (!LaserUnlocked && LaserCharges > 0)
				PlayerPrefs.SetInt(SpentKey, ++spent);
			SaveLaser(HasLaser ? LaserState.Off : LaserState.On);
		}

		public void UnlockLaserFromAd()
		{
			if (!NeedsLaserAd) return;
			SaveLaser(LaserState.On);
			GameAnalytics.LaserUnlocked();
		}

		void SaveLaser(LaserState state)
		{
			laser = state;
			if (testingLaserAd) return;
			PlayerPrefs.SetInt(LaserKey, (int)state);
			PlayerPrefs.Save();
		}

		public int LevelSetId => currentLevelSet.LevelSetId;
		int NextSetIndex => currentLevelSet.transform.GetSiblingIndex() + 1;
		public int SetCount => transform.childCount;
		public LevelSet GetSet(int index) => transform.GetChild(index).GetComponent<LevelSet>();

		GameManager game;

		public void Init(GameManager gameManager)
		{
			RestoreLibraryOrder();
			game = gameManager;
			laserStars = 0;
			foreach (Transform section in transform)
			{
				int setId = section.GetComponent<LevelSet>().LevelSetId;
				section.gameObject.SetActive(false);
				foreach (Transform level in section)
				{
					int index = level.GetSiblingIndex();
					if (CountsForLaser(setId, index))
						laserStars += PlayerPrefs.GetInt(GetEarnedStarsKey(index, setId));
					level.gameObject.SetActive(false);
				}
			}

			// Older saves could spend charges earned from Library 1–4. Keep the unlocks
			// without making the player pay for it again at the next milestone.
			int savedSpent = PlayerPrefs.GetInt(SpentKey);
			spent = Mathf.Clamp(savedSpent, 0, TotalCharges);
			if (spent != savedSpent)
			{
				PlayerPrefs.SetInt(SpentKey, spent);
				PlayerPrefs.Save();
			}
		}

		public void OpenSet(LevelSet section, int level)
		{
			CloseSet();
			currentLevelSet = section;
			section.gameObject.SetActive(true);
			OnLevelSetAvailable.Invoke(section);
			LoadLevel(level);
		}

		public void CloseSet()
		{
			EarnedLaserCharge = false;
			laser = LaserState.Locked;
			testingLaserAd = false;
			GameAnalytics.LeaveLevel();
			if (CurrentLevelData != null)
				CurrentLevelData.gameObject.SetActive(false);
			if (currentLevelSet != null)
				currentLevelSet.gameObject.SetActive(false);
			CurrentLevelData = null;
			currentLevelSet = null;
		}

		public void LoadLevel(int index)
		{
			var next = currentLevelSet.GetLevel(index);
			if (CurrentLevelData != null)
				CurrentLevelData.gameObject.SetActive(false);

			CurrentLevel = index;
			CurrentLevelData = next;
			EarnedLaserCharge = false;
			testingLaserAd = false;
			laser = (LaserState)PlayerPrefs.GetInt(LaserKey, next.isReflectionMode ? (int)LaserState.On : 0);
			next.LevelNum = index;
			next.gameObject.SetActive(true);
			next.Init();
			GameAnalytics.StartLevel(currentLevelSet.LevelSetName, index + 1);
			OnLevelSetupEvent.Invoke(next);
			if (PlayerPrefs.GetInt(GetEarnedStarsKey(index, LevelSetId)) == 0)
				next.OnFirstTimeLoad();
			game.ResumeGame();
			OnLevelIsLoadedEvent.Invoke(next);
		}

		public void Restart()
		{
			EarnedLaserCharge = false;
			GameAnalytics.Restart();
			CurrentLevelData.ResetLevel();
			OnLevelSetupEvent.Invoke(CurrentLevelData);
			game.ResumeGame();
		}

		public void OnFinishedLevel(ScoreData scoreData)
		{
			GameAnalytics.Complete(scoreData.stars, scoreData.bounces);
			int before = TotalCharges;
			TrySaveStars(scoreData.stars);
			EarnedLaserCharge = TotalCharges > before;
			int unlockedSet = LevelSetId;
			if (CurrentLevel + 1 < currentLevelSet.LevelCount)
				TrySaveLastDiscoveredLevel();
			else if (NextSetIndex < SetCount)
				unlockedSet = GetSet(NextSetIndex).LevelSetId;

			if (unlockedSet > PlayerPrefs.GetInt(GetLastLevelSetIdKey(), 0))
				PlayerPrefs.SetInt(GetLastLevelSetIdKey(), unlockedSet);
			PlayerPrefs.Save();
			OnFinishedLevelEvent.Invoke(scoreData);
		}

		public void OnBallReleased() => CurrentLevelData.OnBallReleased();

		public void NextLevel()
		{
			if (CurrentLevel + 1 < currentLevelSet.LevelCount)
			{
				LoadLevel(CurrentLevel + 1);
				return;
			}

			int next = NextSetIndex;
			if (next < SetCount)
				OpenSet(GetSet(next), 0);
			else
				OnFinishedGameEvent.Invoke();
		}

		#region Save
		// ==================================================================================================================
		public static string GetEarnedStarsKey(int currentLevel, int levelSetId) => "Level-Stars-" + currentLevel + "Set-" + levelSetId;

		public static string GetLastDiscoveredLevelKey(int levelSetId) => "Player-Last-Level-" + levelSetId;

		public static string GetLastLevelSetIdKey() => "Last-Played-Level-Set";

		static void RestoreLibraryOrder()
		{
			const string migrated = "Library-Order-Restored";
			if (PlayerPrefs.HasKey(migrated))
				return;

			// Old level numbers in the restored Library order. Save keys are zero-based.
			int[] previousNumbers = { 7, 8, 9, 6, 10, 14, 13, 11, 12 };
			const int firstIndex = 5;
			var stars = new int[previousNumbers.Length];
			for (int i = 0; i < stars.Length; i++)
				stars[i] = PlayerPrefs.GetInt(GetEarnedStarsKey(previousNumbers[i] - 1, 0));

			string progressKey = GetLastDiscoveredLevelKey(0);
			int unlocked = PlayerPrefs.GetInt(progressKey);
			for (int i = 0; i < stars.Length; i++)
			{
				int index = firstIndex + i;
				string key = GetEarnedStarsKey(index, 0);
				if (stars[i] == 0)
					PlayerPrefs.DeleteKey(key);
				else
				{
					PlayerPrefs.SetInt(key, stars[i]);
					// Keep completed puzzles playable even if they moved further ahead.
					unlocked = Mathf.Max(unlocked, index);
				}
			}

			if (unlocked > 0)
				PlayerPrefs.SetInt(progressKey, unlocked);
			PlayerPrefs.SetInt(migrated, 1);
			PlayerPrefs.Save();
		}

		void TrySaveStars(int stars)
		{
			var earnedStarsKey = GetEarnedStarsKey(CurrentLevel, currentLevelSet.LevelSetId);
			int savedProgress = PlayerPrefs.GetInt(earnedStarsKey, 0);
			if (stars > savedProgress)
			{
				if (CountsForLaser(LevelSetId, CurrentLevel))
					laserStars += stars - savedProgress;
				PlayerPrefs.SetInt(earnedStarsKey, stars);
			}
		}

		void TrySaveLastDiscoveredLevel()
		{
			var lastLevelKey = GetLastDiscoveredLevelKey(currentLevelSet.LevelSetId);
			int savedProgress = PlayerPrefs.GetInt(lastLevelKey, 0);
			if (CurrentLevel + 1 > savedProgress)
				PlayerPrefs.SetInt(lastLevelKey, CurrentLevel + 1);
		}

		// ==================================================================================================================
		#endregion

	}
}
