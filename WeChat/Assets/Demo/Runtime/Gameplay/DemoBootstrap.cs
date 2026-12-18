using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift
{
	public sealed class DemoBootstrap : MonoBehaviour
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void StartDemoScene()
		{
			if (!(SceneManager.GetActiveScene().name != "NightShiftDemo") && !(Object.FindFirstObjectByType<DemoBootstrap>() != null))
			{
				new GameObject("NightShiftDemo").AddComponent<DemoBootstrap>();
			}
		}

		private void Awake()
		{
			bool mobile = ShiftTouch.Platform;
			Application.targetFrameRate = mobile ? 30 : 60;
			Application.runInBackground = !mobile;
			QualitySettings.vSyncCount = mobile ? 0 : 1;
			base.gameObject.AddComponent<DemoGame>();
		}
	}
}
