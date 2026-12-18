using UnityEngine;

namespace NightShift
{
    internal sealed class NightMachineRig : MonoBehaviour
    {
        internal static readonly EnemyRole[] Kinds = { EnemyRole.ShearHeron, EnemyRole.PrismRay,
            EnemyRole.ListeningWheel, EnemyRole.RailSkate, EnemyRole.FoundryBell };
        internal EnemyRole Kind { get; private set; }
        internal bool ThroatOpen;
        internal bool Anchored => Kind == EnemyRole.RailSkate || Kind == EnemyRole.FoundryBell;
        internal float Stress, Strike;
        private bool inspecting;
        private Transform mount, hull, left, right;
        private float axleAngle, lastRailX;
        private bool railPositionKnown;

        internal void Assemble(EnemyRole role, Transform pivot, bool preview = false)
        {
            Kind=role; mount=pivot; inspecting=preview;
            mount.localPosition=Vector3.zero;
            hull=MachineModels.Build(role.ToString(), mount, Vector3.zero);
            switch(role)
            {
                case EnemyRole.ShearHeron:
                    left=MachineModels.Build("HeronBlade",hull,new Vector3(-.095f,1.85f,.24f));
                    right=MachineModels.Build("HeronBlade",hull,new Vector3(.095f,1.85f,.24f));
                    break;
                case EnemyRole.ListeningWheel:
                    left=MachineModels.Build("CopperEar",hull,new Vector3(-.43f,1.4f,0));
                    right=MachineModels.Build("CopperEar",hull,new Vector3(.43f,1.4f,0));
                    break;
                case EnemyRole.RailSkate:
                    left=MachineModels.Build("RailSkateAxle",hull,new Vector3(0,BridgeLayout.PatrolAxleY,-BridgeLayout.PatrolAxleZ));
                    right=MachineModels.Build("RailSkateAxle",hull,new Vector3(0,BridgeLayout.PatrolAxleY,BridgeLayout.PatrolAxleZ));
                    break;
                case EnemyRole.FoundryBell:
                    mount.localScale=Vector3.one*1.43f;
                    for (int i=0;i<2;i++)
                    {
                        var cable=ShiftWorld.Block(mount,"Tension cable",new Vector3(i==0 ? -.13f:.13f,3.04f,0),new Vector3(.038f,2.06f,.038f),ShiftWorld.Steel);
                        cable.localRotation=Quaternion.Euler(0,0,i==0 ? -4:4);
                    }
                    break;
            }
            if (role == EnemyRole.FoundryBell) hull.localPosition = Vector3.up * .94f;
            if (role == EnemyRole.PrismRay) hull.localPosition = Vector3.up;
        }

        private void LateUpdate()
        {
            if (hull==null || Time.timeScale<=0 && !inspecting) return;
            float t=inspecting ? Time.unscaledTime : Time.time;
            float s=inspecting ? .23f + .18f*Mathf.Sin(t*1.8f) : Stress;
            switch(Kind)
            {
                case EnemyRole.ShearHeron:
                    hull.localRotation=Quaternion.Euler(5*s-16*Strike,0,2*Mathf.Sin(t*3));
                    float spread=9+24*s-9*Strike;
                    left.localRotation=Quaternion.Euler(-8*s,-spread,0);
                    right.localRotation=Quaternion.Euler(-8*s,spread,0);
                    break;
                case EnemyRole.PrismRay:
                    hull.localPosition=Vector3.up*(1+.13f*Mathf.Sin(t*2.8f)+.27f*s);
                    hull.localRotation=Quaternion.Euler(4*Mathf.Sin(t*2),0,11*Mathf.Sin(t*2.45f)+17*s);
                    break;
                case EnemyRole.ListeningWheel:
                    float scan=Mathf.Sin(t*(2+s*4))*20*(1-s);
                    left.localRotation=Quaternion.Euler(-16-20*s,-38+scan,0);
                    right.localRotation=Quaternion.Euler(-16-20*s,38+scan,0);
                    break;
                case EnemyRole.RailSkate:
                    float x=transform.position.x;
                    float distance=inspecting ? Time.unscaledDeltaTime*.23f : railPositionKnown ? x-lastRailX : 0;
                    axleAngle=Mathf.Repeat(axleAngle+distance/BridgeLayout.PatrolAxleY*Mathf.Rad2Deg,360);
                    left.localRotation=right.localRotation=Quaternion.Euler(axleAngle,0,0);
                    lastRailX=x;
                    railPositionKnown=true;
                    break;
                case EnemyRole.FoundryBell:
                    hull.localPosition=Vector3.up*(.94f+s*1.02f-.84f*Strike+(ThroatOpen ? .24f:0));
                    hull.localRotation=Quaternion.Euler((4+13*Strike)*Mathf.Sin(t*3),t*6,ThroatOpen ? -27:5*Mathf.Sin(t*2));
                    break;
            }
        }
    }
}
