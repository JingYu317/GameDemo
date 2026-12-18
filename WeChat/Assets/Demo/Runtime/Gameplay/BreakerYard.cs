using UnityEngine;

namespace NightShift
{
    internal sealed class BreakerYard
    {
        internal enum Step { Hunt, Loose, Carry, Delivered }
        internal static readonly EnemyRole[] Kinds = { EnemyRole.RailCrab, EnemyRole.BellowsMoth, EnemyRole.SlagSnail };
        internal static readonly string[] Names = { "钳口蟹", "风箱蛾", "炉渣螺" };
        internal static readonly string[] Parts = { "棘爪", "导风叶轮", "耐火衬芯" };
        internal static readonly string[] Method = {
            "贴墙引它冲锋，侧闪让钳口咬住墙。",
            "等风束锁定再绕到挡板后，风箱会停转。",
            "躲开热圈，等炉壳泄压。震锤也能截断蓄压。"
        };
        internal static readonly string[] Benefit = {
            "甩出的货物多造成 20% 撞击伤害", "每秒额外散去 4 点热量", "进场时抵消第一次伤害"
        };
        internal static readonly Vector3 Bench = new Vector3(-3.7f,0,-6.8f);
        private static readonly Vector3[] Nests = {
            new Vector3(-6.8f,0,1.8f), new Vector3(4.4f,0,6.1f), new Vector3(7.9f,0,-.1f)
        };
        private readonly DemoGame game;
        private readonly DemoSettings book;
        private readonly DemoEnemy[] live = new DemoEnemy[2];
        private readonly int[] slot = new int[2];
        private readonly GroundOutline benchLight;
        private Transform spare;
        private float idle, relayLeft;
        private int waiting = -1;
        private bool heatShield;

        internal int Index { get; }
        internal bool Linked => Index == Kinds.Length;
        internal Step Phase { get; private set; }
        internal bool Intact { get; private set; }
        internal bool FirstComplete { get; private set; }
        internal bool OpenedPair { get; private set; }
        internal int ActiveCount => Linked ? 2 : 1;
        internal DemoEnemy Unit(int i) => live[i];
        internal int Slot(int i) => slot[i];
        internal bool Relaying => waiting >= 0;
        internal int Seconds => Mathf.CeilToInt(relayLeft);
        internal Vector3 LoosePoint => spare == null ? Bench : spare.position;
        internal string PartName => Linked ? "联控继电器" : Parts[Index];
        internal bool HasPerk(int index) => (book.BreakerIntact & (1 << index)) != 0;
        internal static string SpareModel(EnemyRole kind) => kind == EnemyRole.RailCrab ? "ShearJaw" :
            kind == EnemyRole.BellowsMoth ? "DuctImpeller" : "KilnRosette";

        internal BreakerYard(DemoGame game, DemoSettings book, int index)
        {
            this.game = game;
            this.book = book;
            Index = index;
            heatShield = HasPerk(2);
            slot[0] = Linked ? book.BreakerPairs % Kinds.Length : index;
            slot[1] = (slot[0]+1)%Kinds.Length;
            benchLight = new GroundOutline(game.RunWorld, "Weighbridge", DemoGame.Energy, .085f);
            ShiftWorld.Workstation(game.RunWorld,Bench + Vector3.back*.85f,0);
            for (int i=0; i<ActiveCount; i++) Wake(i,false);
            // A broken light chassis is immediately available for a throw even on a first visit.
            game.Spawn(EnemyRole.Chaser,new Vector3(-.4f,0,-3.1f));
        }

        private void Wake(int i, bool repaired)
        {
            int k=slot[i];
            var spec=EnemyCatalog.Get(Kinds[k]);
            if (repaired) { spec.Health *= .5f; spec.Armor=0; }
            var point=game.FindFreePosition(Nests[k],.86f);
            live[i]=game.Spawn(Kinds[k],point,configuration:spec);
            if (live[i] == null)
                live[i]=game.Spawn(Kinds[k],game.FindFreePosition(Vector3.zero,1.2f),configuration:spec);
            if (live[i] == null) throw new System.InvalidOperationException("No free breaker machine station");
            if (repaired) DemoEffects.FuseBridge(live[i].Center+Vector3.up,live[i].Center);
        }

        internal bool BlockImpact(Vector3 origin)
        {
            if (!heatShield) return false;
            heatShield=false;
            DemoEffects.Impact(game.PlayerCenter,(game.PlayerCenter-origin).normalized,DemoGame.Energy,.92f);
            game.Sound.Play("shield",.66f);
            return true;
        }

        internal void Tick(float dt)
        {
            if (HasPerk(1)) game.Heat.Recover(4f*dt);
            if (Phase == Step.Hunt)
            {
                for (int i=0; i<ActiveCount; i++)
                    if (live[i] != null && live[i].Body.IsDead) Down(i,false);
                if (Phase == Step.Hunt && waiting >= 0)
                {
                    relayLeft-=dt;
                    if (relayLeft<=0)
                    {
                        int reboot=waiting;
                        waiting=-1;
                        Wake(reboot,true);
                        game.Sound.Play("dispatch_latch",.6f);
                        game.ShowHint("另一台还在供电，停机的搭档重启了。",2.2f);
                    }
                }
            }
            if (spare == null) return;
            idle += dt;
            if (Phase == Step.Carry)
            {
                Transform carrier=game.Player;
                spare.position = carrier.position + Vector3.up*(game.DrivingLoader ? 1.10f : .86f) +
                    (game.DrivingLoader ? carrier.forward*.98f : -carrier.forward*.36f);
                spare.rotation=carrier.rotation*Quaternion.Euler(12f,25f,18f);
            }
            else if (Phase == Step.Loose)
            {
                var p=spare.position;
                spare.position=new Vector3(p.x,.35f+.062f*Mathf.Sin(idle*3.2f),p.z);
                spare.Rotate(0,26f*dt,0,Space.World);
            }
        }

        private bool Reach(Vector3 p, float distance)
        {
            var at=game.Player.position;
            Vector3 target=new Vector3(p.x,at.y,p.z);
            return (at-target).sqrMagnitude<=distance*distance &&
                !Physics.Linecast(at+Vector3.up*.76f,target+Vector3.up*.76f,-1,QueryTriggerInteraction.Ignore);
        }

        internal string Prompt(out Vector3 point, out int machine)
        {
            point=Bench;
            machine=-1;
            switch (Phase)
            {
                case Step.Carry: return Reach(Bench,2.65f) ? "过磅交件" : null;
                case Step.Loose:
                    point=LoosePoint;
                    return Reach(point,2.65f) ? "捡起"+PartName : null;
                case Step.Hunt:
                    for (int i=0;i<ActiveCount;i++)
                    {
                        var unit=live[i];
                        if (unit == null || unit.Body.IsDead || unit.ForkControlled || !unit.ServiceOpen || !Reach(unit.transform.position,3.05f)) continue;
                        machine=i;
                        point=unit.transform.position;
                        return Linked ? "拆掉接线" : "卸下"+PartName;
                    }
                    break;
            }
            return null;
        }

        internal bool Use()
        {
            if (Prompt(out _,out int which)==null) return false;
            if (Phase==Step.Hunt)
            {
                Down(which,true);
                if (Phase==Step.Loose && !Linked) Take();
            }
            else if (Phase==Step.Loose) Take();
            else if (Phase==Step.Carry) Ship();
            return true;
        }

        private void Down(int i, bool stripped)
        {
            var unit=live[i];
            Vector3 at=unit.transform.position;
            if (stripped)
            {
                DemoEffects.Unlatch(unit.Center,game.PlayerCenter);
                game.Enemies.Remove(unit);
                unit.gameObject.SetActive(false);
                Object.Destroy(unit.gameObject);
            }
            live[i]=null;
            if (Linked && waiting<0)
            {
                waiting=i;
                relayLeft=12;
                Intact=stripped;
                game.Sound.Play("dispatch_switch",.7f);
                return;
            }
            Intact=Linked ? Intact && stripped : stripped;
            waiting=-1;
            Phase=Step.Loose;
            Transform anchor=ShiftWorld.Node(game.RunWorld,"RecoveredPart",at);
            if (Linked)
            {
                MachineModels.Build("DuctImpeller",anchor,Vector3.up*.13f);
                MachineModels.Build("KilnRosette",anchor,Vector3.zero).localRotation=Quaternion.Euler(0,0,90);
            }
            else MachineModels.Build(SpareModel(Kinds[Index]),anchor,Vector3.zero);
            spare=anchor;
            spare.position=game.FindFreePosition(at,.42f)+Vector3.up*.35f;
            spare.localScale=Vector3.one*1.3f;
            game.Sound.Play("dispatch_latch",.77f);
        }

        private void Take()
        {
            Phase=Step.Carry;
            benchLight.Circle(Bench,1.45f);
            game.Sound.Play("reel_in",.68f);
        }

        private void Ship()
        {
            Phase=Step.Delivered;
            if (Linked) book.BreakerPairs=Mathf.Min(book.BreakerPairs,int.MaxValue-1)+1;
            else
            {
                int bit=1<<Index;
                FirstComplete=Intact && (book.BreakerIntact&bit)==0;
                bool previouslyLinked=book.BreakerCollected==7;
                book.BreakerCollected|=bit;
                if (Intact) book.BreakerIntact|=bit;
                OpenedPair=!previouslyLinked && book.BreakerCollected==7;
            }
            book.Save();
            game.FinishBreaker();
        }
    }
}
