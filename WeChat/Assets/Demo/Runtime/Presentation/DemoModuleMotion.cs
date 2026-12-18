using UnityEngine;

namespace NightShift
{
	public sealed class DemoModuleMotion : MonoBehaviour
	{
		public Transform Rotor;

		public float Rpm = 420f;

		private void Update()
		{
			if (Rotor != null)
			{
				Rotor.Rotate(0f, Rpm * 6f * Time.deltaTime, 0f, Space.Self);
			}
		}
	}
}
