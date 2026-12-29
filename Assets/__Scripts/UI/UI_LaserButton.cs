using BasketBounce.Gameplay;
using BasketBounce.Gameplay.Levels;
using BasketBounce.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BasketBounce.UI
{
    public class UI_LaserButton : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] Image videoBadge;
        [SerializeField] TMP_Text count;
        [SerializeField] TMP_Text tutorial;
        [SerializeField] GameObject tutorialBackdrop;
        [SerializeField] Image flash;

        Button button;
        CanvasGroup group;
        LevelManager levels;
        GameManager game;
        GameplayEntry gameplay;
        UI_LevelNameController title;
        int losses, displayedCount = -1;
        bool hintPending;
        float hintUntil;

        public void Init(GameController controller, GameplayEntry entry, UI_LevelNameController levelTitle)
        {
            levels = controller.Levels;
            game = controller.Game;
            gameplay = entry;
            title = levelTitle;
            button = GetComponent<Button>();
            group = GetComponent<CanvasGroup>();
            button.onClick.AddListener(OnClick);
        }

        public void ResetHint()
        {
            losses = 0;
            hintPending = false;
            hintUntil = 0;
        }

        public void RegisterLoss() => hintPending = ++losses == 2 && !levels.HasLaser;

        public void Show()
        {
            gameObject.SetActive(levels.LaserAvailable && (!levels.NeedsLaserAd || gameplay.Ads != null));
            if (!gameObject.activeSelf) return;
            if (hintPending)
            {
                hintUntil = Time.time + 1.8f;
                hintPending = false;
            }
            Refresh();
        }

        // Run after the title tween and input so the hint appears in the same frame.
        void LateUpdate() => Refresh();

        void OnDisable() => tutorialBackdrop.SetActive(false);

        void Refresh()
        {
            var ads = gameplay.Ads;
            bool preparing = gameplay.Ball.CurrentState == Ball.BallState.Preparation;
            bool needsAd = levels.NeedsLaserAd;
            bool teach = levels.LaserTutorial && !title.isActiveAndEnabled;
            button.interactable = preparing && (!needsAd || (ads != null && !ads.LoadingLaser));
            group.alpha = preparing ? 1f : .5f;
            icon.color = levels.HasLaser ? new Color32(56, 149, 66, 255) : new Color32(164, 146, 95, 255);
            videoBadge.enabled = needsAd;
            videoBadge.color = needsAd && ads != null && ads.LaserReady ? Color.white : new Color(.7f, .7f, .7f, .8f);
            int charges = levels.LaserUnlocked ? 0 : levels.LaserCharges;
            if (charges != displayedCount)
            {
                displayedCount = charges;
                count.transform.parent.gameObject.SetActive(charges > 0);
                count.text = charges.ToString();
            }
            var panel = tutorial.transform.parent.gameObject;
            if (panel.activeSelf != teach) panel.SetActive(teach);
            if (tutorialBackdrop.activeSelf != teach) tutorialBackdrop.SetActive(teach);
            flash.enabled = preparing && (teach || Time.time < hintUntil);
            if (flash.enabled)
                flash.color = new Color(1, 1, 1, Mathf.PingPong(Time.time / .45f, 1));
        }

        void OnClick()
        {
            if (!game.IsPlaying || gameplay.Gestures.SkippedIntro ||
                gameplay.Ball.CurrentState != Ball.BallState.Preparation) return;
            hintUntil = 0;
            if (!levels.NeedsLaserAd)
            {
                levels.ToggleLaser();
                Refresh();
            }
            else if (gameplay.Ads.LaserReady) gameplay.Ads.ShowLaser();
            else gameplay.Ads.RequestLaser();
        }
    }
}
