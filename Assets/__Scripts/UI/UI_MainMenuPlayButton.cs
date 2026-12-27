using BasketBounce.Gameplay.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace BasketBounce.UI
{
    public class UI_MainMenuPlayButton : MonoBehaviour
    {
        [SerializeField] Button button;
        GameController controller;
        LevelSet selectedSet;
        int selectedLevel;

        public void Init(GameController game) => controller = game;

        void OnEnable()
        {
            selectedSet = null;
            button.interactable = false;
        }

        public void CacheLevel(LevelSet section, int level)
        {
            selectedSet = section;
            selectedLevel = level;
            button.interactable = true;
        }

        public void StartGame()
        {
            if (selectedSet != null)
                controller.Play(selectedSet, selectedLevel);
        }
    }
}
