using UnityEngine;

namespace NightShift
{
    internal sealed class SkillPressureFront
    {
        internal const float WindUp = .090f;
        internal const float Sweep = .20f;
        internal const float Settle = .21f;
        internal const float Radius = DemoGame.PulseRadius;
        private readonly Transform hammer, piston;
        private readonly GroundPressure wave;

        internal SkillPressureFront(Transform parent, Transform operatorRig)
        {
            wave = GroundPressure.Create(parent, DemoEffects.GroundPressureMaterial);
            Transform arm = operatorRig.Find("Body/LeftArm");
            hammer = ShiftWorld.Node(arm, "Coupling hammer", new Vector3(-.034f, -.285f, .18f));
            Transform hardware = MachineModels.Build("ArmorHammer", hammer, new Vector3(0, -.22f, -.38f));
            hardware.localRotation = Quaternion.Euler(76, 0, 0);
            hardware.localScale = Vector3.one * .44f;
            piston = ShiftWorld.Node(hammer, "Impact shoe", new Vector3(0, -.22f, .13f));
            ShiftWorld.Part(piston, "Chrome driver", PrimitiveType.Cylinder, new Vector3(0, -.06f, -.04f),
                new Vector3(.11f, .16f, .11f), ShiftWorld.Ivory);
            ShiftWorld.Block(piston, "Forged shoe", Vector3.down * .21f, new Vector3(.38f, .09f, .28f), ShiftWorld.Steel);
            Hide();
        }

        internal void Brace()
        {
            hammer.gameObject.SetActive(true);
            Pose(0);
        }

        internal void Contact(Vector3 center)
        {
            wave.Begin(center, new Color(.31f, .88f, .94f, .96f), Radius, Sweep, Settle,
                followsSkillClock: true, form: GroundPressure.Form.Pulse);
            Pose(WindUp);
        }

        internal void Pose(float age)
        {
            float cock = Mathf.SmoothStep(0, 1, age / (WindUp * .71f));
            float extension = Mathf.SmoothStep(0, 1, (age - .051f) / (WindUp - .051f));
            float settle = Mathf.SmoothStep(0, 1, (age - WindUp) / .17f);
            hammer.localRotation = Quaternion.Euler(-22 * cock + 31 * extension - 9 * settle, 3, -11);
            piston.localPosition = new Vector3(0, -.17f - .26f * extension * (1 - settle), .10f);
        }

        internal void Draw(float seconds) => wave.Draw(seconds);

        internal void Hide()
        {
            wave.Hide();
            hammer.gameObject.SetActive(false);
        }
    }
}
