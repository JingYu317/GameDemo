using UnityEngine;

namespace NightShift
{
    // The damage window and the removable assembly follow the same mechanical phase.
    internal sealed class BreakerMachine
    {
        private enum Cycle { Seek, Prime, Travel, Open }
        private readonly DemoGame game;
        private readonly DemoEnemy unit;
        private readonly EnemyDefinition data;
        private readonly BreakerRig rig;
        private readonly GroundOutline guide;
        private Cycle cycle;
        private float remaining = 1.1f, lostSight;
        private Vector3 heading;
        private bool contacted;
        internal bool Open => cycle == Cycle.Open;
        internal bool Active => cycle != Cycle.Seek;

        internal BreakerMachine(DemoGame game, DemoEnemy unit, EnemyDefinition data)
        {
            this.game = game;
            this.unit = unit;
            this.data = data;
            rig = unit.GetComponent<BreakerRig>();
            guide = new GroundOutline(unit.transform, "AttackTrace", DemoGame.Yellow, .065f);
            guide.Root.SetParent(game.RunWorld, true);
        }

        internal void Clear()
        {
            if (guide.Root != null) Object.Destroy(guide.Root.gameObject);
        }

        internal void Cancel()
        {
            guide.Hide();
            if (!Open) { cycle = Cycle.Seek; remaining = 1.25f; }
            rig.SetDrive(Open ? 0 : .25f, Open ? 1f : 0f);
        }

        private void Unload()
        {
            cycle = Cycle.Open;
            remaining = 4.6f;
            guide.Hide();
            rig.SetDrive(.04f, 1f);
            DemoEffects.Vent(unit.Center, -unit.transform.forward);
            game.Sound.Play("forklift_gear", .58f);
        }

        internal void StruckByCargo(bool direct)
        {
            if (direct && !Open && cycle != Cycle.Seek) Unload();
        }

        internal void Shock()
        {
            if (cycle == Cycle.Prime && data.Role == EnemyRole.SlagSnail) Unload();
        }

        internal void Tick(float dt)
        {
            if (data.Speed <= 0 || dt <= 0) return;
            Transform body = unit.transform;
            Vector3 at = body.position;
            Vector3 delta = game.Player.position - at;
            delta.y = 0;
            float distance = delta.magnitude;
            Vector3 direction = distance > .02f ? delta / distance : body.forward;
            bool crab = data.Role == EnemyRole.RailCrab;
            bool moth = data.Role == EnemyRole.BellowsMoth;
            remaining -= dt;
            if (Open)
            {
                if (remaining <= 0) { cycle = Cycle.Seek; remaining = 1f; rig.SetDrive(.38f, 0); }
                return;
            }
            bool sight = !Physics.Linecast(at + Vector3.up*.8f, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore);
            if (cycle == Cycle.Seek)
            {
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(direction), 5f*dt);
                float reach = crab ? 6.4f : moth ? 8.2f : 4.65f;
                if (distance > reach || !sight)
                {
                    Vector3 dest = game.NavigationPoint(at, game.Player.position);
                    body.position = game.MoveBody(at, (dest-at).normalized * data.Speed * dt, .46f);
                }
                if (remaining > 0 || distance > reach + .3f || !sight) return;
                cycle = Cycle.Prime;
                lostSight = 0;
                remaining = crab ? .95f : moth ? 1.9f : 1.65f;
                heading = direction;
                contacted = false;
                rig.SetDrive(1f, crab ? 1f : .25f);
                game.Sound.Play("dispatch_switch", .46f);
            }
            if (cycle == Cycle.Prime)
            {
                if (crab) guide.Lane(at, heading, 8.5f, .56f);
                else if (moth)
                {
                    if (sight) heading = direction;
                    lostSight = sight ? 0f : lostSight + dt;
                    float length = BeamLength(heading);
                    guide.Lane(at, heading, length, .22f);
                    if (lostSight >= .16f) { Unload(); return; }
                }
                else guide.Circle(at, 4.65f);
                if (remaining > 0) return;
                guide.Hide();
                if (crab)
                {
                    rig.SetDrive(1,.05f);
                    cycle = Cycle.Travel;
                    remaining = .82f;
                    return;
                }
                if (moth)
                {
                    float length = BeamLength(heading);
                    DemoEffects.Beam(unit.Center, unit.Center+heading*length, DemoGame.Energy, .17f);
                    float along = Vector3.Dot(delta,heading);
                    if (sight && along >= 0 && along <= length+.12f && (delta-heading*along).sqrMagnitude < .65f*.65f)
                        game.DamagePlayer(data.Damage, at, data.Name);
                    cycle = Cycle.Seek;
                    remaining = 2.1f;
                    rig.SetDrive(.35f,0);
                }
                else
                {
                    DemoEffects.PressStrike(at+Vector3.up*.12f, 4.65f, true);
                    if (sight && distance < 4.65f) game.DamagePlayer(data.Damage, at, data.Name);
                    Unload();
                }
                return;
            }
            if (cycle != Cycle.Travel) return;
            float step = 11f * dt;
            bool wall = Physics.SphereCast(at+Vector3.up*.70f,.49f,heading,out RaycastHit stop,step+.028f,-1,QueryTriggerInteraction.Ignore);
            body.position = game.MoveBody(at, heading * (wall ? Mathf.Max(0,stop.distance-.02f) : step), .49f);
            if (wall)
            {
                DemoEffects.CounterBreak(stop.point,stop.normal);
                Unload();
                return;
            }
            if (!contacted && sight && Vector3.Distance(body.position,game.Player.position)<1.25f)
            {
                contacted = true;
                game.DamagePlayer(data.Damage, at, data.Name);
            }
            if (remaining<=0) { cycle=Cycle.Seek; remaining=1.65f; rig.SetDrive(.3f,0); }
        }

        private float BeamLength(Vector3 direction)
        {
            return Physics.Raycast(unit.Center,direction,out RaycastHit wall,10f,-1,QueryTriggerInteraction.Ignore)
                ? wall.distance : 10f;
        }
    }

    internal sealed class BreakerRig : MonoBehaviour
    {
        private EnemyRole role;
        private Transform left, right, frame;
        private float drive=.28f, opening, spread, angle, phase;
        private Vector3 rest;
        internal bool OnBench { get; set; }

        internal void Assemble(EnemyRole kind, Transform body)
        {
            role = kind;
            body.localPosition = kind == EnemyRole.BellowsMoth ? Vector3.up*.84f : Vector3.zero;
            frame = body;
            rest = frame.localPosition;
            MachineModels.Build(kind.ToString(),body,Vector3.zero);
            string part = BreakerYard.SpareModel(kind);
            if (kind == EnemyRole.RailCrab)
            {
                left = MachineModels.Build(part,body,new Vector3(-.43f,.56f,.39f));
                left.localScale = new Vector3(-1,1,1);
                right = MachineModels.Build(part,body,new Vector3(.43f,.56f,.39f));
            }
            else if (kind == EnemyRole.BellowsMoth)
            {
                left = MachineModels.Build(part,body,new Vector3(-.72f,.10f,.08f));
                right = MachineModels.Build(part,body,new Vector3(.72f,.10f,.08f));
            }
            else
            {
                left = MachineModels.Build(part,body,new Vector3(-.40f,.79f,-.10f));
                right = MachineModels.Build(part,body,new Vector3(.40f,.79f,-.10f));
            }
        }

        internal void SetDrive(float motor, float open) { drive=motor; opening=open; }

        private void Update()
        {
            if (left == null) return;
            float dt=OnBench ? Time.unscaledDeltaTime : Time.deltaTime;
            spread=Mathf.MoveTowards(spread,opening,dt*3);
            phase=(phase+dt*2.8f)%6.283185f;
            angle=Mathf.Repeat(angle+dt*(role==EnemyRole.BellowsMoth ? 910f : 116f)*drive,360f);
            if (role == EnemyRole.RailCrab)
            {
                float jaw=spread*33f+Mathf.Sin(phase)*2.3f;
                left.localRotation=Quaternion.Euler(0,-jaw,0);
                right.localRotation=Quaternion.Euler(0,jaw,0);
            }
            else if (role == EnemyRole.BellowsMoth)
            {
                left.localRotation=Quaternion.Euler(0,angle,0);
                right.localRotation=Quaternion.Euler(0,-angle,0);
                frame.localPosition=rest+Vector3.up*(Mathf.Sin(phase)*.058f-spread*.27f);
                frame.localRotation=Quaternion.Euler(Mathf.Sin(phase)*2f,0,Mathf.Cos(phase)*2.5f);
            }
            else
            {
                left.localRotation=Quaternion.Euler(0,180,0)*Quaternion.AngleAxis(-angle,Vector3.right);
                right.localRotation=Quaternion.AngleAxis(angle,Vector3.right);
                left.localPosition=new Vector3(-.4f-spread*.12f,.79f,-.10f);
                right.localPosition=new Vector3(.4f+spread*.12f,.79f,-.10f);
            }
        }
    }
}
