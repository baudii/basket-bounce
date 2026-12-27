using UnityEngine;
using UnityEngine.EventSystems;

namespace BasketBounce.UI
{
	public class UI_Button_Handler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
	{
		[SerializeField, Tooltip("Needed to adjust size. If none given - this gameobject's rectTransform will be taken by default")] RectTransform iconRect;
		[SerializeField] bool scaleIcon;

		UI_Manager uiManager;
		GameController Controller => uiManager.Controller;

		private void Awake()
		{
			uiManager = GetComponentInParent<UI_Manager>();
			if (iconRect == null)
			{
				iconRect = (RectTransform)transform;
			}
		}

		public void OnPointerDown(PointerEventData eventData)
		{
			if (scaleIcon)
			{
				iconRect.transform.localScale *= 0.95f;
				return;
			}
			iconRect.sizeDelta += new Vector2(0, -3);
		}

		public void OnPointerUp(PointerEventData eventData)
		{
			if (scaleIcon)
			{
				// 20/19 = 1/0.95f - умножаем на обратную дробь, чтобы вернуть изначальный скейл
				iconRect.transform.localScale *= (20f / 19f);
				return;
			}
			iconRect.sizeDelta += new Vector2(0, 3);
			uiManager.PlayButtonClickSound();
		}

		public void LevelSelect()
		{
			uiManager.ShowLevelSelectScreen();
		}

		public void SubmitLevelLoad()
		{
			uiManager.SubmitUiLevelSelector();
		}

		public void Restart() => Controller.Levels.Restart();
		public void Home() => Controller.Home();
		public void NextLevel() => Controller.Levels.NextLevel();
		public void ResumeGame() => Controller.Game.ResumeGame();

		public void Back()
		{
			uiManager.Back();
		}

		public void Pause()
		{
			uiManager.ShowPauseScreen();
		}
	}
}
