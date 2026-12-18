using UnityEngine;

namespace NightShift
{
    public static partial class DemoVisualFactory
    {
        internal static ForkliftRig CreateForklift(Transform parent, bool operatorCab = false, bool showcase = false)
        {
            Transform root = Node(parent, operatorCab ? "YardLoader" : "IronOx", Vector3.zero);
            var rig = new ForkliftRig { Root = root };
            if (!showcase) Contact(root, 3.65f, 4.65f);
            Transform body = rig.Body = Node(root, "Suspension", Vector3.up * .77f);
            MachineModels.Build("LoaderBody", body, Vector3.zero, !operatorCab);
            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float size = i < 2 ? 1f : 1.24f / 1.45f;
                var wheel = Node(root, "Tyre", new Vector3(side * 1.29f, .71f * size, i < 2 ? 1.12f : -1.12f));
                rig.Wheels[i] = wheel;
                MachineModels.Build("TractionWheel", wheel, Vector3.zero).localScale = Vector3.one * size;
            }

            rig.Beacon = Node(body, "Revolving lamp", new Vector3(-.68f, 2.40f, -.56f));
            MachineModels.Build("RotatingBeacon", rig.Beacon, Vector3.zero);
            Transform mast = rig.Mast = Node(body, "Steering head", new Vector3(0, -.08f, .94f));
            MachineModels.Build("LiftUprights", mast, Vector3.zero);
            Transform carriage = rig.Carriage = Node(mast, "Fork carriage", Vector3.zero);
            MachineModels.Build("LiftCarriage", carriage, Vector3.zero);
            rig.Mount = Node(carriage, "WeaponMount", new Vector3(0, .56f, .98f));

            FactorySculpt.RetrofitLoader(body,mast);
            if (showcase) return rig;
            for (int i = 0; i < rig.Trails.Length; i++)
            {
                int side = i == 0 ? -1 : 1;
                Transform toe = Node(carriage, "Fork tip trace", new Vector3(side * .89f, -.35f, 2.83f));
                rig.Trails[i] = ForkliftRig.Trail(toe.gameObject, operatorCab ? DemoGame.Energy : DemoGame.Danger, .31f, .19f);
            }
            if (operatorCab)
            {
                rig.Driver = Node(body, "Driver", new Vector3(0, 1.08f, -.11f));
                Transform seated = MachineModels.Build("OperatorBody", rig.Driver, new Vector3(0, .23f, -.06f));
                seated.localScale = new Vector3(.92f, .79f, .77f);
                Transform helmet = MachineModels.Build("OperatorHelmet", rig.Driver, new Vector3(0, .73f, .01f));
                helmet.localScale = new Vector3(.91f, .93f, .91f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform arm = MachineModels.Build("OperatorSleeve", rig.Driver, new Vector3(.257f * side, .46f, .005f));
                    arm.localScale = new Vector3(.77f * side, .74f, .77f);
                    arm.localRotation = Quaternion.Euler(-57, -side * 15, -side * 8);
                }
                rig.Driver.gameObject.SetActive(false);
                return rig;
            }

            Transform receiver = Part(body, "Iron Ox control casing", "bevel",
                new Vector3(0, 1.26f, .16f), new Vector3(.87f, .55f, .55f), "visor").transform;
            Part(receiver, "Optic", "bevel", new Vector3(0, .08f, .51f), new Vector3(.71f, .24f, .09f), "warning");
            rig.ShiftLights = Node(carriage, "Gear indicators", Vector3.zero);
            for (int i = 0; i < rig.Doors.Length; i++)
            {
                int side = i == 0 ? -1 : 1;
                Part(rig.ShiftLights, "Shift lamp", "bevel", new Vector3(side * .92f, 1.38f, .44f),
                    new Vector3(.24f, .63f, .17f), "energy");
                var door = Node(body, "Radial armour door", new Vector3(side * 1.23f, .74f, -1.13f));
                rig.Doors[i] = door;
                Part(door, "Counterweight cover", "bevel", new Vector3(0, .12f, 0), new Vector3(.17f, .61f, .95f), "oxide");
            }
            rig.ShiftLights.gameObject.SetActive(false);
            rig.Cooler = Node(body, "Exposed intercooler", new Vector3(0, 1.39f, -1.25f));
            MachineModels.Build("CoolingCore", rig.Cooler, Vector3.zero).localScale = Vector3.one * .59f;
            Part(rig.Cooler, "Exposed coolant witness", "bevel", new Vector3(0, .38f, -.26f), new Vector3(.79f, .13f, .11f), "energy");
            rig.Cooler.gameObject.SetActive(false);
            return rig;
        }
    }

    internal sealed class ForkliftRig
    {
        internal Transform Root, Body, Mast, Carriage, Mount, Beacon, Cooler, Driver;
        internal readonly Transform[] Wheels = new Transform[4], Doors = new Transform[2];
        internal readonly FoundryWake[] Trails = new FoundryWake[2];
        private float tilt, lid;

        internal static FoundryWake Trail(GameObject obj, Color color, float width, float lifetime) =>
            FoundryWake.Attach(obj, color, width, lifetime);

        internal void Pose(ForkliftMove move, float dt, float speed, float progress, float yaw, bool hot)
        {
            bool exposed = move == ForkliftMove.Exposed;
            bool strike = move == ForkliftMove.Charge || move == ForkliftMove.Sweep;
            float pitch = exposed ? -18f + 5f * Mathf.Sin(progress * 14) * (1 - progress) :
                move == ForkliftMove.LineUp ? -7f * progress : strike ? 6 : 0;
            tilt = Mathf.Lerp(tilt, pitch, 1 - Mathf.Exp(-20 * dt));
            Body.localRotation = Quaternion.Euler(tilt, 0, exposed ? 7 * (1 - progress) : 0);
            Mast.localRotation = Quaternion.Euler(exposed ? -24 : move == ForkliftMove.WindSweep ? -9 * progress : 0, yaw, 0);
            Carriage.localPosition = Vector3.up * (exposed ? .65f : move == ForkliftMove.WindSweep || move == ForkliftMove.Sweep ? .38f : .03f);
            lid = Mathf.MoveTowards(lid, exposed ? 71 : hot ? 21 : 0, dt * 360);
            Doors[0].localRotation = Quaternion.Euler(0, 0, lid);
            Doors[1].localRotation = Quaternion.Euler(0, 0, -lid);
            Cooler.gameObject.SetActive(exposed || hot);
            Beacon.Rotate(0, (hot ? 880 : 530) * dt, 0);
            for (int i = 0; i < Wheels.Length; i++) Wheels[i].Rotate(Vector3.right, speed * dt * 81, Space.Self);
            foreach (FoundryWake trail in Trails) trail.emitting = strike;
        }

        internal Transform ShiftLights;

        internal void DrivePose(float dt, float forwardTravel, float yawChange, float lift, float kick, bool rush)
        {
            tilt = Mathf.Lerp(tilt, -5.5f * lift + 8f * kick + (rush ? 3f : 0f), 1-Mathf.Exp(-20*dt));
            Body.localRotation = Quaternion.Euler(tilt,0,0);
            Carriage.localPosition = Vector3.up * (.03f + lift * .85f + kick*.25f);
            Mast.localRotation = Quaternion.Euler(-lift*12f-kick*14f,0,0);
            for (int i=0;i<Wheels.Length;i++)
            {
                float side=i%2==0 ? -1 : 1;
                float travel=forwardTravel-side*yawChange*Mathf.Deg2Rad*1.07f;
                Wheels[i].Rotate(Vector3.right,travel*(i<2 ? 95f : 112f),Space.Self);
            }
            Beacon.Rotate(0,dt*(rush ? 1100f : 340f),0);
            foreach (var trail in Trails) trail.emitting = rush;
        }

        internal void Stop()
        {
            foreach (FoundryWake trail in Trails) trail.emitting = false;
        }

        internal void BreakAxle(DemoGame game)
        {
            Stop();
            for (int i=0;i<2;i++)
            {
                Transform wheel=Wheels[i];
                Vector3 outward=Root.right*(i==0 ? -1 : 1);
                wheel.SetParent(game.RunWorld,true);
                wheel.gameObject.AddComponent<LooseForkliftWheel>().Kick(game,outward*4.4f-Root.forward*1.1f+Vector3.up*4.1f);
                DemoEffects.Vent(wheel.position,outward);
            }
            Mast.localRotation=Quaternion.Euler(24,Mast.localEulerAngles.y,14);
        }
    }

    internal sealed class LooseForkliftWheel : MonoBehaviour
    {
        private DemoGame game;
        private Vector3 velocity;
        private float age;
        internal void Kick(DemoGame owner,Vector3 kick) { game=owner; velocity=kick; }
        private void Update()
        {
            if (!game.Playing) return;
            float dt=Time.deltaTime;
            age+=dt;
            if (age>=3.4f) { Destroy(gameObject); return; }
            velocity.y-=13f*dt;
            Vector3 pos=transform.position;
            Vector3 step=velocity*dt;
            if (Physics.Raycast(pos,step.normalized,out RaycastHit wall,step.magnitude+.18f,~0,QueryTriggerInteraction.Ignore)
                && Mathf.Abs(wall.normal.y)<.7f)
                velocity=Vector3.Reflect(velocity,wall.normal)*.54f;
            pos+=velocity*dt;
            if (pos.y<.68f)
            {
                if (velocity.y< -1.5f) DemoEffects.Impact(pos,Vector3.up,DemoGame.Yellow,.66f);
                pos.y=.68f; velocity.y=Mathf.Abs(velocity.y)*.38f;
                float friction=Mathf.Exp(-2.8f*dt); velocity.x*=friction; velocity.z*=friction;
            }
            transform.position=pos;
            transform.Rotate(220*dt,0,27*dt,Space.Self);
        }
    }
}
