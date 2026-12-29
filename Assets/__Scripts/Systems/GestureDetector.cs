using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using KK.Common;

namespace BasketBounce.Systems
{
	public class GestureDetector : MonoBehaviour
	{
#if UNITY_EDITOR
		[SerializeField] bool debugDragUpdate;
#endif
		private Camera cam;

		public static UnityAction<Vector2> OnSwipePerformed;

		public event Action OnPress;
		public bool SkippedIntro { get; private set; }
		public Action<Vector2> OnDragStart;
		public Action<Vector2> OnDragEnd;
		public Func<Vector2, bool> OnDragUpdate;

		private InputMaster input;

		private GameManager gameManager;
		private EventSystem eventSystem;
		readonly List<RaycastResult> hits = new();

		bool isDragging;

		public void Init(GameManager gameManager, EventSystem eventSystem, Func<bool> trySkipIntro)
		{
			input = new InputMaster();

			this.eventSystem = eventSystem;
			this.gameManager = gameManager;

			gameManager.OnInGameEnterEvent.AddListener(EnableInput);
			gameManager.OnInGameExitEvent.AddListener(DisableInput);

			cam = Camera.main == null ? throw new Exception("Wrong operation order. Camera is null.") : Camera.main;

			InitDrag(trySkipIntro);
			input.Disable();
		}

		private void OnDestroy()
		{
			if (gameManager != null)
			{
				gameManager.OnInGameEnterEvent.RemoveListener(EnableInput);
				gameManager.OnInGameExitEvent.RemoveListener(DisableInput);
			}

			input?.Dispose();
			OnDragStart = null;
			OnDragUpdate = null;
			OnDragEnd = null;
		}

		private void InitDrag(Func<bool> trySkipIntro)
		{
			input.Gesture.FingerPressed.performed += ctx =>
			{
				OnPress?.Invoke();
				SkippedIntro = trySkipIntro();
				if (!SkippedIntro && ctx.control.device is UnityEngine.InputSystem.Pointer pointer &&
					!PressedButton(pointer.position.ReadValue()))
					StartCoroutine(DragUpdate());
			};
			input.Gesture.FingerPressed.canceled += ctx =>
			{
				isDragging = false;
			};
		}

		// Disabled buttons don't become selected, but taps on them still belong to the HUD.
		bool PressedButton(Vector2 position)
		{
			var pointer = new PointerEventData(eventSystem) { position = position };
			eventSystem.RaycastAll(pointer, hits);
			return hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != null;
		}

		private Vector2 GetTouchPosition()
		{
			Vector3 screenPos = input.Gesture.Position.ReadValue<Vector2>();
			if (screenPos.magnitude == Mathf.Infinity)
				return Vector2.zero;

			return cam.ScreenToWorldPoint(screenPos.WhereZ(cam.nearClipPlane));
		}


		IEnumerator DragUpdate()
		{
			isDragging = true;

			yield return null;

			Vector2 startPos = GetTouchPosition();

			if (EventSystem.current.currentSelectedGameObject != null)
			{
				this.Log("Touching UI element");
				yield break;
			}

			OnDragStart?.Invoke(startPos);

			Vector2 direction = Vector2.zero;

			bool isUpdateSuccessful = true;

			while (isDragging && isUpdateSuccessful)
			{

				direction = (startPos - GetTouchPosition());

#if UNITY_EDITOR
				if (debugDragUpdate)
				{
					this.Log("Inside drag update while loop");
					this.Log("Direction:", direction);
				}
#endif
				if (OnDragUpdate != null)
					isUpdateSuccessful = OnDragUpdate.Invoke(direction);

				yield return null;
			}

			if (isUpdateSuccessful)
				OnDragEnd?.Invoke(direction);

			this.Log("Exiting drag update coroutine");
		}

		public void EnableInput() => input.Enable();
		public void DisableInput()
		{
			StopAllCoroutines();
			isDragging = false;
			input.Disable();
		}

		public void SetActive(bool isActive)
		{
			this.Log("Setting input to: ", isActive);
			if (isActive)
				input.Enable();
			else
				input.Disable();
		}
	}
}
