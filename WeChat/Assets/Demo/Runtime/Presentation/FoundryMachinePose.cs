using UnityEngine;

namespace NightShift
{
    internal sealed class FoundryMachinePose : MonoBehaviour
    {
        private Transform tool;
        private Vector3 rest, recoilAxis;
        private float cock, impact, pull, elevation;

        internal static bool Build(string role, Transform body)
        {
            string toolName;
            float y, z, pitch;
            switch (role)
            {
                case "CableHound": toolName = "HoundJaw"; y = .63f; z = .62f; pitch = 25; break;
                case "KilnCrawler": toolName = "KilnMouth"; y = .91f; z = .66f; pitch = 17; break;
                case "ArcSpider": toolName = "ArcArray"; y = 1.07f; z = .39f; pitch = 32; break;
                case "ClampWalker": toolName = "ClampHook"; y = .73f; z = .58f; pitch = -28; break;
                case "YardEngine": toolName = "EnginePress"; y = 1.07f; z = 1.06f; pitch = -15; break;
                default: return false;
            }
            body.localPosition = Vector3.zero;
            MachineModels.Build(role, body, Vector3.zero);
            var tool = MachineModels.Build(toolName, body, new Vector3(0, y, z));
            var rig = body.gameObject.AddComponent<FoundryMachinePose>();
            rig.tool = tool;
            rig.rest = tool.localPosition;
            rig.elevation = pitch;
            rig.recoilAxis = pitch < 0 ? Vector3.down * .28f + Vector3.forward * .1f : Vector3.back * .28f;
            return true;
        }

        internal void Wind(float amount) => cock = amount;

        internal void Strike()
        {
            cock = 0;
            impact = 1;
        }

        private void LateUpdate()
        {
            impact = Mathf.MoveTowards(impact, 0, Time.deltaTime * 3.7f);
            pull = Mathf.Lerp(pull, cock, 1f - Mathf.Exp(-18f * Time.deltaTime));
            tool.localRotation = Quaternion.Euler(-elevation * pull + elevation * .35f * impact, 0, 0);
            tool.localPosition = rest + Vector3.up * Mathf.Abs(elevation) * .0025f * pull +
                recoilAxis * Mathf.Sin(impact * Mathf.PI * .5f);
        }
    }
}
