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

		public int LevelSetId => currentLevelSet.LevelSetId;
		int NextSetIndex => currentLevelSet.transform.GetSiblingIndex() + 1;
		public int SetCount => transform.childCount;
		public LevelSet GetSet(int index) => transform.GetChild(index).GetComponent<LevelSet>();

		GameManager game;

		public void Init(GameManager gameManager)
		{
			RestoreLibraryOrder();
			game = gameManager;
			foreach (Transform section in transform)
			{
				section.gameObject.SetActive(false);
				foreach (Transform level in section)
					level.gameObject.SetActive(false);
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
			GameAnalytics.Restart();
			CurrentLevelData.ResetLevel();
			OnLevelSetupEvent.Invoke(CurrentLevelData);
			game.ResumeGame();
		}

		public void OnFinishedLevel(ScoreData scoreData)
		{
			GameAnalytics.Complete(scoreData.stars, scoreData.bounces);
			TrySaveStars(scoreData.stars);
			int unlockedSet = LevelSetId;
			if (CurrentLevel + 1 < currentLevelSet.LevelCount)
				TrySaveLastDiscoveredLevel();
			else if (NextSetIndex < SetCount)
				unlockedSet = GetSet(NextSetIndex).LevelSetId;

			if (unlockedSet > PlayerPrefs.GetInt(GetLastLevelSetIdKey(), 0))
				PlayerPrefs.SetInt(GetLastLevelSetIdKey(), unlockedSet);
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
				PlayerPrefs.SetInt(earnedStarsKey, stars);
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
