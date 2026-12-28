using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BasketBounce.Gameplay;
using BasketBounce.Systems;
using KK.Common;
namespace BasketBounce.UI
{
	public class UI_LevelNameController : MonoBehaviour
	{
		[SerializeField] MaskableGraphic target;
		[SerializeField] float targetAlpha;
		[SerializeField] float duration;
		[SerializeField] float delay;

		[Header("Level text animation")]
		[SerializeField] RectTransform textRect;
		[SerializeField] TextMeshProUGUI levelSetTextField;
		[SerializeField] TextMeshProUGUI levelTextField;
		[SerializeField] TextMeshProUGUI headerTextField;
		[SerializeField] float textAnimDuration;
		[SerializeField, Tooltip("Excluding level text duration")] float delayBetweenAppear, delayToDissapear;
		float initialAlpha;
		// float initialTextXPos; - old

		GameplayEntry gameplay;
		bool isShowingLevelSetName;
		public void Init(GameplayEntry gameplay)
		{
			this.gameplay = gameplay;
			levelTextField.DOFade(0, 0);
			headerTextField.DOFade(0, 0);
			levelSetTextField.DOFade(0, 0);
            initialAlpha = target.color.a;
			gameplay.Gestures.OnPress += SlowStop;
		}

		private void OnDestroy()
		{
			if (gameplay != null)
			{
				gameplay.Gestures.OnPress -= SlowStop;
			}
		}

		public void ShowLevelSetName(string name)
		{
			isShowingLevelSetName = true;
			levelSetTextField.text = GameLanguage.SectionName(name);
        }

        public void StartAnimation(string header, int level)
		{
			target.DOKill();
			levelTextField.DOKill();
			headerTextField.DOKill();
			levelSetTextField.DOKill();
			levelSetTextField.alpha = levelTextField.alpha = headerTextField.alpha = 0;
			levelTextField.text = (GameLanguage.IsRussian ? "Уровень " : "Level ") + level;
			headerTextField.text = header;

			// Let the hoop move clear of the title before fading in the text.
			float appearDelay = gameplay.Dolly.IsShowingFinish ? 1f : 0f;
			target.DOFade(targetAlpha, duration).SetDelay(appearDelay).SetUpdate(true);
			if (isShowingLevelSetName)
			{
                levelSetTextField.DOFade(1, textAnimDuration).SetDelay(appearDelay).SetUpdate(true);
				appearDelay += delayBetweenAppear;
                isShowingLevelSetName = false;
                levelSetTextField.DOFade(0, duration).SetDelay(delay - delayBetweenAppear + textAnimDuration).SetUpdate(true);
            }
			levelTextField.DOFade(1, textAnimDuration).SetDelay(appearDelay).SetUpdate(true);
			headerTextField.DOFade(1, textAnimDuration).SetDelay(appearDelay + delayBetweenAppear).SetUpdate(true);

			// Dissapear
			// textRect.DOLocalMoveX(initialTextXPos, duration).SetDelay(duration + delay).SetUpdate(true); Previous animation dissapear
			levelTextField.DOFade(0, duration).SetDelay(delay - delayBetweenAppear + textAnimDuration).SetUpdate(true);
			headerTextField.DOFade(0, duration).SetDelay(delay - delayBetweenAppear + textAnimDuration).SetUpdate(true);


            target.DOFade(initialAlpha, duration)
				.SetDelay(delay + duration)
				.SetUpdate(true)
				.OnComplete(() => gameObject.SetActive(false));
		}

		void SlowStop()
		{
			if (isActiveAndEnabled)
			{
				target.DOKill(false);
				levelTextField.DOKill(false);
				headerTextField.DOKill(false);
				levelSetTextField.DOKill(false);

				// Old animation
				// textRect.DOKill(false);
				// textRect.DOLocalMoveX(initialTextXPos, duration).SetUpdate(true);

				levelTextField.DOFade(0, duration).SetUpdate(true);
				headerTextField.DOFade(0, duration).SetUpdate(true);
				levelSetTextField.DOFade(0, duration).SetUpdate(true);

				target.DOFade(initialAlpha, duration)
					.SetUpdate(true)
					.OnComplete(() =>
					{
						gameObject.SetActive(false);
						DOTween.Kill(textRect);
					});
			}
		}
	}
}
