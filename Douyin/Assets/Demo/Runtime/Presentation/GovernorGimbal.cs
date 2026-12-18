using UnityEngine;

namespace NightShift
{
    // The inner rotor precesses on its pair of outboard trunnions.
    internal sealed class GovernorGimbal : MonoBehaviour
    {
        private float phase;

        private void OnEnable()
        {
            phase=.52f;
            transform.localRotation=Quaternion.Euler(48f,0f,0f);
        }

        private void LateUpdate()
        {
            var hud=DemoHud.Active;
            if (hud==null || !hud.InspectionMotion || (hud.CurrentScreen!="chapters" && hud.CurrentScreen!="hud")) return;
            phase+=Mathf.Min(Time.deltaTime,.05f)*2.6f;
            transform.localRotation=Quaternion.Euler(30f+Mathf.Sin(phase)*41f,0f,0f);
        }
    }
}
