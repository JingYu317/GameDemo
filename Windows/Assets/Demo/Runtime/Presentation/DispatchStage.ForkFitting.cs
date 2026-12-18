using UnityEngine;

namespace NightShift
{
    internal sealed partial class DispatchStage
    {
        private Transform forkBench, forkFixture, forkCarriage;
        private readonly Transform[] forkParts = new Transform[2];
        private int inspectedFit = -1;
        private float fittedAt;

        private void OpenForkBench(float now)
        {
            inspectedFit = -1;
            fittedAt = now;
            if (forkBench != null) return;

            forkBench = Node(root, "Fork service station", Vector3.zero);
            MachineModels.Build("InspectionStand", forkBench, Vector3.zero);
            forkFixture = Node(forkBench, "Mast fixture", new Vector3(0, .91f, -.90f));
            MachineModels.Build("LiftUprights", forkFixture, Vector3.zero);
            forkCarriage = Node(forkFixture, "Sliding carriage", Vector3.zero);
            MachineModels.Build("LiftCarriage", forkCarriage, Vector3.zero);
            forkParts[0] = MachineModels.Install(LoaderFit.Rebound, forkCarriage);
            forkParts[1] = MachineModels.Install(LoaderFit.Burst, forkCarriage);
            var finish = new MaterialPropertyBlock();
            finish.SetFloat("_SurfaceGrain", .64f);
            foreach (MeshRenderer renderer in forkBench.GetComponentsInChildren<MeshRenderer>())
                renderer.SetPropertyBlock(finish);
            SetLayer(forkBench);
        }

        private void PoseForkBench(int tool, float now, bool motion, out Vector3 focus, out Vector3 offset,
            out float lens, out float shift, out float rise)
        {
            int fit = tool == 10 ? 1 : 0;
            if (inspectedFit != fit)
            {
                fittedAt = now;
                inspectedFit = fit;
                forkParts[0].gameObject.SetActive(fit == 0);
                forkParts[1].gameObject.SetActive(fit == 1);
            }
            float age = now - fittedAt;
            float stroke = motion ? 1 - Mathf.SmoothStep(0, 1, age / .40f) : 0;
            forkCarriage.localPosition = new Vector3(0, .23f + .18f * stroke, 0);
            float travel = motion ? Mathf.Sin(age * .57f) * 1.5f : 0;
            forkFixture.localRotation = Quaternion.Euler(0, -6f + travel, 0);

            focus = new Vector3(0, 1.83f, .21f);
            offset = new Vector3(3.55f, 2.86f, 5.8f);
            lens = LensForAspect(31.5f);
            shift = .36f;
            rise = .04f;
            key.transform.rotation = Quaternion.Euler(43, 151, 0);
            key.color = new Color32(233, 231, 221, 255);
            key.intensity = 1.35f;
            SetSpot(fill, new Vector3(2.5f, 3.8f, 4.9f), new Vector3(.1f, 1.6f, 0),
                11, 48, 17.2f, new Color32(204, 224, 234, 255));
            SetSpot(rim, new Vector3(-2, 3.3f, -3.3f), new Vector3(0, 1.7f, 0),
                10, 53, 16f, new Color32(255, 174, 102, 255));
        }

        internal Vector3 ForkFittingAnchor(bool burst, bool latch)
        {
            Vector3 point = burst
                ? latch ? new Vector3(.76f, .87f, .065f) : new Vector3(0, 1.48f, .05f)
                : latch ? new Vector3(-.36f, .99f, .44f) : new Vector3(.62f, .75f, .25f);
            return forkParts[burst ? 1 : 0].TransformPoint(point);
        }
    }
}
