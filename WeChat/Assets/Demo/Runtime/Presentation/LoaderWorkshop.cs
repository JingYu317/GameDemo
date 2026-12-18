using UnityEngine;
using System.Collections.Generic;

namespace NightShift
{
    public static partial class DemoVisualFactory
    {
        internal static Transform CreateBalingPress(Transform parent, Vector3 position, out Transform lamps)
        {
            Transform press = Node(parent,"Scrap baler",position);
            MachineModels.Build("BalingFrame", press, Vector3.zero);
            var bed = press.gameObject.AddComponent<BoxCollider>();
            bed.center = Vector3.up * .19f;
            bed.size = new Vector3(3.77f, .38f, 3.25f);
            lamps = Node(press, "Feed indicator", Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    var column = press.gameObject.AddComponent<BoxCollider>();
                    column.center = new Vector3(side * 1.57f, 1.38f, end * 1.26f);
                    column.size = new Vector3(.32f, 2.78f, .34f);
                    Part(lamps, "Feed lamp", "bevel", column.center + Vector3.up * 1.53f,
                        new Vector3(.24f, .125f, .29f), "energy");
                }
            }

            Transform die = MachineModels.Build("BalingDie", press, Vector3.up * 2.32f);
            Transform rams = MachineModels.Build("BalingRams", die, Vector3.up * .16f);
            rams.gameObject.AddComponent<BalingRamFollow>();
            lamps.gameObject.SetActive(false);
            return die;
        }
    }

    internal sealed class BalingRamFollow : MonoBehaviour
    {
        void LateUpdate()
        {
            transform.localScale = new Vector3(1, Mathf.Max(.1f, 2.92f - transform.parent.localPosition.y - .16f), 1);
        }
    }

    internal sealed class LoaderSight
    {
        internal const float Height = .20f;
        static readonly Color GripColor = new Color32(122, 231, 215, 245);
        static readonly Color BlastColor = new Color(1f, .60f, .24f, .93f);
        readonly FloorStamp[] first, second;
        readonly FloorStamp[] targets = new FloorStamp[9];
        readonly FloorStamp contact, landing, grip;
        readonly GroundOutline blast;
        readonly Transform cargoShadow, pressLamps;
        bool committedToPress, hasBlastCenter;
        Vector3 lastBlastCenter;
        internal bool AimingAtPress { get; private set; }
        internal bool AimingAtBank => contact.Visible;

        internal LoaderSight(Transform parent, Transform pressLamps)
        {
            this.pressLamps = pressLamps;
            first = Route(parent, "Throw direction");
            second = Route(parent, "Rebound direction");
            contact = new FloorStamp(parent, "Wall contact", 14);
            landing = new FloorStamp(parent, "Throw landing", 13);
            grip = new FloorStamp(parent, "Fork jaws", 13);
            blast = new GroundOutline(parent, "Blast reach", BlastColor, .115f);
            for (int i = 0; i < targets.Length; i++)
                targets[i] = new FloorStamp(parent, "Predicted hit", 13);
            cargoShadow = DemoVisualFactory.Contact(parent, 1.5f, 1.7f);
            if (cargoShadow != null) cargoShadow.name = "Airborne machine shadow";
            ClearCargo();
        }

        static FloorStamp[] Route(Transform parent, string name)
        {
            var stamps = new FloorStamp[10];
            for (int i = 0; i < stamps.Length; i++)
                stamps[i] = new FloorStamp(parent, name, 12);
            return stamps;
        }

        static void HideRoute(FloorStamp[] stamps)
        {
            foreach (FloorStamp arrow in stamps) arrow.Hide();
        }

        static void ShowRoute(FloorStamp[] stamps, Vector3 from, Vector3 to, Color color)
        {
            Vector3 forward = to - from;
            forward.y = 0;
            float distance = forward.magnitude;
            int count = distance < .45f ? 0 : Mathf.Clamp(Mathf.FloorToInt(distance / .85f), 1, stamps.Length);
            for (int i = 0; i < count; i++)
            {
                float fraction = (i + 1f) / (count + 1f);
                Vector3 center = Vector3.Lerp(from, to, fraction) + Vector3.up * Height;
                float size = Mathf.Min(.46f + .06f * fraction, distance * .59f);
                stamps[i].Show(center, forward, size, size * 1.06f, color);
            }
            for (int i = count; i < stamps.Length; i++) stamps[i].Hide();
        }

        internal void ShowFork(DemoEnemy target, Vector3 forward)
        {
            ClearPath();
            if (target == null) { grip.Hide(); return; }
            bool ready = PlayerLoader.CanLift(target);
            Color color = ready ? GripColor : DemoGame.Yellow;
            float size = target.IsForklift ? 3.25f : ready ? 1.55f : 1.75f;
            grip.Show(target.transform.position + Vector3.up * Height, forward, size, size * .77f, color);
        }

        internal void Show(LoaderFlight.AimPath path)
        {
            grip.Hide();
            AimingAtPress = path.Crushed;
            if (pressLamps != null) pressLamps.gameObject.SetActive(path.Crushed);
            Vector3 end = path.Landing;
            Vector3 firstEnd = path.Bank ? path.Turn : end;
            ShowRoute(first, path.Start, firstEnd, path.Fed ? DemoGame.Yellow : GripColor);

            if (path.Bank)
            {
                ShowRoute(second, path.Turn, end, DemoGame.Yellow);
                contact.Show(path.Turn + Vector3.up * Height, path.ReturnStart - path.Turn,
                    .88f, .55f, DemoGame.Yellow);
            }
            else
            {
                contact.Hide();
                HideRoute(second);
            }

            landing.Show(end + Vector3.up * Height, end - (path.Bank ? path.Turn : path.Start),
                1.38f, 1.15f, path.Burst ? BlastColor : DemoGame.Yellow);
            if (!path.Burst)
            {
                blast.Hide();
                hasBlastCenter = false;
            }
            else if (!hasBlastCenter || (end - lastBlastCenter).sqrMagnitude > .0025f)
            {
                lastBlastCenter = end;
                hasBlastCenter = true;
                blast.ClippedCircle(end, LoaderFlight.BlastRadius);
            }
        }

        internal void MarkTargets(LoaderFlight.AimPath path, DemoEnemy cargo, List<DemoEnemy> enemies)
        {
            int visible = 0;
            foreach (DemoEnemy unit in enemies)
            {
                if (unit == null || unit == cargo || unit.Body.IsDead || unit.ForkControlled) continue;
                RecoveryHit? hit = path.Predict(unit);
                if (!hit.HasValue) continue;

                Color color = hit == RecoveryHit.Throw ? GripColor : DemoGame.Yellow;
                float size = Mathf.Max(1.5f, 2 * unit.HitRadius + .5f);
                targets[visible++].Show(unit.transform.position + Vector3.up * .24f,
                    path.Turn - path.Start, size, size * .80f, color);
                if (visible == targets.Length) break;
            }
            for (int i = visible; i < targets.Length; i++) targets[i].Hide();
        }

        internal void CargoShadow(Vector3 ground,float altitude)
        {
            if (cargoShadow==null) return;
            cargoShadow.gameObject.SetActive(true);
            cargoShadow.position=ground+Vector3.up*.052f;
            float scale=Mathf.Lerp(1f,.64f,Mathf.Clamp01(altitude/2.2f));
            cargoShadow.localScale=new Vector3(1.65f*scale,1f,1.85f*scale);
        }

        internal void ClearCargo()
        {
            if (cargoShadow!=null) cargoShadow.gameObject.SetActive(false);
            committedToPress=false;
            if (pressLamps!=null) pressLamps.gameObject.SetActive(false);
        }

        internal void Launch()
        {
            committedToPress=AimingAtPress;
            Hide();
        }

        private void ClearPath()
        {
            HideRoute(first);
            HideRoute(second);
            foreach (FloorStamp marker in targets) marker.Hide();
            contact.Hide();
            landing.Hide();
            blast.Hide();
            hasBlastCenter = AimingAtPress = false;
            if (pressLamps != null && !committedToPress) pressLamps.gameObject.SetActive(false);
        }

        internal void Hide()
        {
            ClearPath();
            grip.Hide();
        }
    }
}
