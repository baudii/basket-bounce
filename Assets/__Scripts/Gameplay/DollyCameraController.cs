
using DG.Tweening;
using UnityEngine;
using KK.Common;
using BasketBounce.Gameplay.Levels;

namespace BasketBounce.Gameplay
{
	public class DollyCameraController : MonoBehaviour
	{
		[SerializeField] float offsetFromFin;
		[SerializeField] Unity.Cinemachine.CinemachineSmoothPath dolly;
		[SerializeField] Unity.Cinemachine.CinemachineVirtualCamera cvc;

		Unity.Cinemachine.CinemachineTrackedDolly ctd;
		Transform followTarget;
		LevelManager levelManager;
		Tween intro;

		public float PathLength { get; private set; }
		public bool IsShowingFinish => intro != null;

		public void Init(LevelManager levelManager, Transform followTarget)
		{
			this.followTarget = followTarget;
			this.levelManager = levelManager;
			
			var waypoints = new Unity.Cinemachine.CinemachineSmoothPath.Waypoint[2];
			waypoints[0] = new Unity.Cinemachine.CinemachineSmoothPath.Waypoint();
			waypoints[0].position = Vector3.zero.WhereY(2);
			waypoints[1] = new Unity.Cinemachine.CinemachineSmoothPath.Waypoint();
			waypoints[1].position = Vector3.zero.WhereY(2 + 0.001f);

			dolly.m_Waypoints = waypoints;

			ctd = cvc.GetCinemachineComponent<Unity.Cinemachine.CinemachineTrackedDolly>();

			levelManager.OnLevelSetupEvent.AddListener(OnLevelSetup);
			levelManager.OnLevelIsLoadedEvent.AddListener(ShowFinish);

			EnableFollow();
		}

		private void OnDestroy()
		{
			if (levelManager != null)
			{
				levelManager.OnLevelSetupEvent.RemoveListener(OnLevelSetup);
				levelManager.OnLevelIsLoadedEvent.RemoveListener(ShowFinish);
			}
		}

		void OnDisable()
		{
			intro?.Kill();
		}

		private void OnApplicationQuit()
		{
			if (ctd != null)
			{
				ctd.m_PathPosition = 0;
			}
		}

		public void UpdateDollyWaypoint(Vector3 finPos)
		{
			var desiredPos = Vector2.zero.WhereY(2 + 0.001f);
			var desiredY = finPos.y - offsetFromFin - 2 + 0.001f;
			if (finPos.y > 10)
			{
				desiredPos = desiredPos.WhereY(desiredY);
			}
			// this.Log("desiredY:", desiredY, "desiredPos.y:", desiredPos.y, "finPos.y:", finPos.y);
			dolly.m_Waypoints[1].position = desiredPos;
			PathLength = desiredPos.y - 2;
			dolly.InvalidateDistanceCache();
		}

		public void ResetDollyPathPos()
		{
			if (ctd == null)
				ctd = cvc.GetCinemachineComponent<Unity.Cinemachine.CinemachineTrackedDolly>();

			cvc.gameObject.SetActive(false);
			ctd.m_PathPosition = 0;
			cvc.gameObject.SetActive(true);
		}

		public void SetPathPosition(float value)
		{
			ctd.m_PathPosition = value;
		}

		public void EnableFollow()
		{
			cvc.Follow = followTarget;
		}

		public void DisableFollow()
		{
			cvc.Follow = null;
		}

		void OnLevelSetup(LevelData levelData)
		{
			intro?.Kill();
			ResetDollyPathPos();
			UpdateDollyWaypoint(levelData.GetFinPos());
		}

		void ShowFinish(LevelData level)
		{
			// The camera may still be showing the previous level until Cinemachine updates.
			float top = dolly.EvaluatePosition(0).y + cvc.m_Lens.OrthographicSize;
			if (level.FinishPosition.y <= top)
				return;

			DisableFollow();
			SetIntroPosition(1);
			intro = DOVirtual.Float(1, 0, 1.5f, SetIntroPosition)
				.SetDelay(0.4f)
				.SetEase(Ease.InOutSine)
				.OnKill(() =>
				{
					intro = null;
					SetIntroPosition(0);
					EnableFollow();
				});
		}

		void SetIntroPosition(float position)
		{
			SetPathPosition(position);
			// Use the tween's easing without adding the normal ball-follow damping.
			cvc.PreviousStateIsValid = false;
		}

		public bool TrySkipIntro()
		{
			if (!IsShowingFinish)
				return false;

			intro.Kill();
			return true;
		}
	}
}
