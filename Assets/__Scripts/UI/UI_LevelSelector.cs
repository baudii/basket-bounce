using System.Collections.Generic;
using UnityEngine;
using BasketBounce.Gameplay.Levels;
using KK.Common;
using BasketBounce.Systems;

namespace BasketBounce.UI
{
	public class UI_LevelSelector : MonoBehaviour
	{
		[SerializeField] UI_LevelIcon levelIconPrefab;
		[SerializeField] Transform gridParent;

		List<UI_LevelIcon> levels;

		int levelAmount;
		public int MaxTotalStars;

		LevelManager levelManager;

        public void Init(LevelManager manager)
		{
			levelManager = manager;
			levelManager.OnLevelSetAvailable.AddListener(Setup);
		}

		public void Setup(LevelSet levelSet)
		{
			if (levels != null && levels.Count > 0)
			{
				foreach (var level in levels)
				{
					Destroy(level.gameObject);
				}
			}
			levelAmount = levelSet.LevelCount;
			levels = new List<UI_LevelIcon>();
			for (int i = 0; i < levelAmount; i++)
			{
				var levelIcon = Instantiate(levelIconPrefab, gridParent);
				levels.Add(levelIcon);
			}
		}

		public int GetTotalEarnedStars()
		{
			int totalStars = 0;

			MaxTotalStars = 0;
			for (int index = 0; index < levelManager.SetCount; index++)
			{
				var section = levelManager.GetSet(index);
				MaxTotalStars += section.LevelCount * 3;
				for (int i = 0; i < section.LevelCount; i++)
				{
					var key = LevelManager.GetEarnedStarsKey(i, section.LevelSetId);
					totalStars += PlayerPrefs.GetInt(key, 0);
				}
			}

			return totalStars;
		}

		public void UpdateLevelSelector()
		{
			int currentLevel = levelManager.CurrentLevel;

            var lastDiscoveredKey = LevelManager.GetLastDiscoveredLevelKey(levelManager.LevelSetId);

            int lastLevel = PlayerPrefs.GetInt(lastDiscoveredKey, 0);

            for (int i = 0; i < levels.Count; i++)
            {
                var earnedStarsKey = LevelManager.GetEarnedStarsKey(i, levelManager.LevelSetId);
                int stars = PlayerPrefs.GetInt(earnedStarsKey, 0);

                levels[i].UpdateCell(stars, i, i <= lastLevel, currentLevel == i);
            }
        }

		public void Submit()
		{
			int selectedLevel = UI_LevelIcon.SelectedLevel;
			this.Log("Loading level:", selectedLevel);

			if (selectedLevel == -1)
				return;

			levelManager.LoadLevel(selectedLevel);
		}
	}
}
