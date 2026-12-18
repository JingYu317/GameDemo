using UnityEngine;

namespace NightShift
{
    // The same bearings run from the scaled combat clock or the unscaled inspection clock.
    internal sealed partial class BeastMotion : MonoBehaviour
    {
        struct Bearing
        {
            internal Transform Pin;
            internal Vector3 Home;
            internal int Mode;
        }
        Bearing[] joints;
        int count, id;
        bool exhibition;
        float size, phase, spin, lastLoad, snap;
        internal bool BearingFailure;

        internal void Bind(int index,float scale,bool display,int capacity)
        {
            id=index;
            rest=transform.localPosition;
            size=scale;
            exhibition=display;
            joints=new Bearing[capacity];
            phase=index*1.73f;
            enabled=display;
        }
        internal void Attach(Transform pin,int mode)
        {
            joints[count++]=new Bearing {Pin=pin,Home=pin.localPosition,Mode=mode};
        }

        internal Transform Head {get; private set;}
        internal void LinkJaw()
        {
            for(int i=0;i<count;i++)
                if(joints[i].Mode==8) Head=joints[i].Pin;
            if(Head==null || !(id is 16 or 21 or 29))return;
            for(int i=0;i<count;i++) if(joints[i].Mode==2)
                joints[i].Pin.SetParent(Head,true);
        }

        Vector3 facing, travel, rest, stepAxis;
        float yaw, pitch, gait, stride, brace, attack, stagger;
        bool aiming;
        int hand=1;
        float anticipation;
        int contacts;
        bool ram, boxing, sting;
        internal void Prepare(float load,int hits,bool bull,bool boxer,bool scorpion)
        {
            anticipation=load;
            contacts=hits;
            ram=bull;
            boxing=boxer;
            sting=scorpion;
        }
        internal void Direct(Vector3 direction,Vector3 velocity,bool stunned,bool rushing)
        {
            facing=direction;
            aiming=direction.sqrMagnitude>.001f;
            travel=transform.InverseTransformDirection(velocity);
            travel.y=0;
            if(rushing) travel=Vector3.forward*8;
            stagger=stunned?1f:0f;
        }
        internal void Locomotion(Vector3 local)
        {
            if(id>30)travel=new Vector3(local.x,0,local.z);
        }
        internal void Fire(int ordinal)
        {
            hand=(ordinal&1)==1?1:-1;
            attack=1f;
        }
        internal Vector3 Nozzle(float sign)
        {
            if(arthropod && id==20)return beast["Socket_Tesla_Tip"].position;
            if(Imported)return beast.TryGetValue(sign<0?"Socket_Exhaust_01":"Socket_Exhaust_02",out var tip)?tip.position:exhaust.Point;
            if(eye)return eye.position;
            // Top lip of an exhaust stack, or the articulated contact on the scorpion tail.
            if (id==20 && count>0)
                return joints[0].Pin.TransformPoint((new Vector3(0f,3.01f,.42f)*size)-joints[0].Home);
            return transform.TransformPoint(new Vector3(.51f*sign,2.75f,-1.14f)*size);
        }

        internal Vector3 MantisEdge(int side,float along){
            if(pelvis&&along>=1)return tips[side<0?0:1].position;
            for(int i=0;i<count;i++)if(joints[i].Mode==7*side){
                var offset=Vector3.Lerp(new Vector3(.16f*side,-.69f,.41f),new Vector3(.312f*side,-1.49f,.736f),along);
                return joints[i].Pin.TransformPoint(offset*size);
            }
            return transform.position;
        }
        int move02;
        float time02,load02;
        internal void MantisPose(int move,float time,float warm){
            move02=move;time02=time;load02=Mathf.Clamp01(1+time/warm);
        }
        void LateUpdate()
        {
            if(!exhibition || DemoHud.Active==null || !DemoHud.Active.InspectionMotion) return;
            Pose(Time.unscaledDeltaTime,0f,0f,0f);
        }
        internal void Pose(float dt,float speed,float load,float recoil)
        {
            if(dt<=0f) return;
            load=Mathf.Max(load,anticipation);
            if(lastLoad>.35f && load<lastLoad-.22f) snap=1f;
            lastLoad=load;
            float strike=Mathf.Max(snap,Mathf.Clamp01(recoil));
            snap=Mathf.MoveTowards(snap,0f,dt*4.8f);
            float clock=exhibition ? .57f : 1f;
            phase+=dt*clock*(2.5f+id%5*.46f+speed*.66f+load*3f);
            spin=Mathf.Repeat(spin+dt*clock*(id==32 ? speed*106f : (55f+id%7*13f)+load*235f+strike*345f),360f);
            float idle=Mathf.Sin(phase);
            float push=attack;
            attack=Mathf.MoveTowards(attack,0,dt*4.5f);
            float beat=Mathf.Max(strike,push);
            brace=Mathf.MoveTowards(brace,stagger,dt*6);
            Vector3 aim=transform.InverseTransformDirection(facing);
            float limit=id switch {2 or 14 or 19 or 28 or 29=>42, 8 or 10 or 13 or 16 or 20 or 21 or 22=>14, _=>31};
            float turn=aiming ? Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg : Mathf.Sin(phase*.58f)*limit*.58f;
            float nod=aiming ? Mathf.Atan2(-aim.y,Mathf.Max(2, new Vector2(aim.x,aim.z).magnitude))*Mathf.Rad2Deg : 0;
            if(Mathf.Abs(turn)>158 && Mathf.Abs(yaw)>5) turn=Mathf.Sign(yaw)*limit;
            yaw=Mathf.MoveTowards(yaw,Mathf.Clamp(turn,-limit,limit)*(1-brace),dt*235);
            pitch=Mathf.MoveTowards(pitch,Mathf.Clamp(nod,-7,10),dt*95);
            float pace=Mathf.Min(8f,travel.magnitude);
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(pace*.6f),dt*7);
            gait=Mathf.Repeat(gait+dt*Mathf.Min(19,pace*3.45f),Mathf.PI*2);
            if(pace>.01f) stepAxis=travel.normalized;
            if(celestial){PoseZenith(dt,load,beat,stride*Mathf.Sin(gait));return;}
            if(prismatic){PosePrism(dt,load,beat,stride*Mathf.Sin(gait));return;}
            if(aerial){PoseAero(dt,load,beat,stride*Mathf.Sin(gait));return;}
            if(arthropod){PoseArthro(dt,load,beat,stride*Mathf.Sin(gait));return;}
            if(industrial){PoseIndustrial(dt,load,beat,stride*Mathf.Sin(gait));return;}
            if(Imported){PoseBeast(load,beat,stride*Mathf.Sin(gait));return;}
            if(pelvis && foundry && !exhibition){PoseForge(dt);return;}
            bool plantPose=!exhibition && exhaust.pivot;
            if(plantPose)PosePlant(ref load,ref beat,stride*Mathf.Sin(gait));
            else if(!exhibition)
            {
                float sway=id>30 ? Mathf.Clamp01(speed*.35f)*idle : stride*Mathf.Sin(gait);
                float weight=id>30 ? .7f : 1f;
                float twist=(id is 3 or 14 or 28) ? hand*push*9 : push*hand*3;
                if(boxing)twist+=load*(contacts==0?-10:contacts==1?10:0);
                transform.localRotation=Quaternion.Euler(weight*(beat*4+load*(ram?9:-3)+brace*4),twist+sway*2,-sway*1.7f-brace*2);
                transform.localPosition=rest+size*Vector3.up*(.046f*Mathf.Abs(sway)+.018f*(1+idle)+.034f*load);
            }
            if(move02==2){
                float u=Mathf.Clamp01((time02+.59f)/.59f);
                transform.position+=Vector3.up*(4.8f*Mathf.Sin(u*Mathf.PI)-.36f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(load02*3.8f)));
            }
            if(move02==3)transform.localRotation*=Quaternion.Euler(0,Mathf.Max(0,time02)*1008,0);
            float swing=Mathf.Clamp(.21f*idle+load*.89f-beat*1.1f,-1f,1f);
            for(int i=0;i<count;i++)
            {
                var pin=joints[i].Pin;
                int m=joints[i].Mode, side=m<0?-1:1;
                Quaternion angle;
                switch(Mathf.Abs(m))
                {
                    case 12: angle=Quaternion.Euler(3*idle+load*8-beat*6,3*swing,0); break;
                    case 13: angle=Quaternion.Euler(-6*load+beat*8,side*(6*load+3*idle),0); break;
                    case 14: angle=Quaternion.Euler(-7*load+beat*10,side*(3*idle+6*beat),0); break;
                    case 15: angle=Quaternion.Euler(-side*stride*5*Mathf.Sin(gait),0,0); break;
                    case 16: angle=Quaternion.Euler(side*stride*8*Mathf.Sin(gait),0,0); break;
                    case 17: angle=Quaternion.Euler(-side*stride*3*Mathf.Sin(gait),0,0); break;
                    case 8:
                        float prep=(id is 1 or 6 or 19)?13:-9;
                        float tilt=(ram?load*9:0)+pitch+idle*2.3f+load*prep-beat*prep+brace*17;
                        angle=Quaternion.Euler(tilt*(limit<16?.46f:1f),yaw,-yaw*.12f+brace*7);
                        break;
                    case 9:
                        float step=Mathf.Sin(gait)*side;
                        float liftFoot=Mathf.Max(0,Mathf.Cos(gait)*side);
                        pin.localPosition=joints[i].Home+size*stride*(id>30?.48f:1f)*(stepAxis*(step*.19f)+Vector3.up*(liftFoot*.19f));
                        if(ram && side==1)
                        {
                            float paw=load*Mathf.Sin(load*13f);
                            pin.localPosition+=size*(Vector3.forward*.27f*paw+Vector3.up*.15f*Mathf.Abs(paw));
                        }
                        continue;
                    case 10:
                        if(sting)
                            angle=side<0 ? Quaternion.Euler(-load*13,contacts==0 ? -load*24 : 27,0)
                                : Quaternion.Euler(-11,27,6);
                        else angle=Quaternion.Euler(-load*16+beat*11,side*(load*18-beat*22+idle*4),0);
                        break;
                    case 1:
                        angle=Quaternion.AngleAxis(side*spin,Vector3.up);
                        if(BearingFailure && (id==1 || id==31))
                            angle*=Quaternion.Euler(7f*Mathf.Sin(phase*5),0,6f*Mathf.Cos(phase*4));
                        break;
                    case 2: angle=Quaternion.AngleAxis(side*swing*(id==1 || id==6 ? 12f : id==3 ? -7f : -14f),Vector3.right); break;
                    case 3:
                        // Fold idle flap out of the power stroke, regardless of the idle phase.
                        float flap=idle*9f*(1f-.8f*Mathf.Max(load,beat));
                        float lift=id==35 ? 5f : 15f;
                        if(id==35)flap=5f*stride*Mathf.Sin(gait);
                        angle=Quaternion.AngleAxis(side*(flap+(load-beat)*lift),Vector3.forward);
                        break;
                    case 4: pin.localPosition=joints[i].Home+Vector3.up*(side*.28f*swing*size); continue;
                    case 5: angle=Quaternion.AngleAxis(side*spin,Vector3.forward); break;
                    case 6: angle=Quaternion.AngleAxis(side*spin,Vector3.right); break;
                    case 7 when id==34:
                        pin.localPosition=joints[i].Home+size*(Vector3.forward*(.16f*beat+.07f*load)-Vector3.up*(load*.11f));
                        angle=Quaternion.Euler(-load*8+beat*12,3*idle,0);break;
                    case 7 when id==33:
                        angle=Quaternion.Euler(-beat*11,16*idle*(1-load),0);break;
                    case 7: angle=Quaternion.AngleAxis(side*(idle*5f+load*14f-beat*17f),Vector3.up); break;
                    default: continue;
                }
                if(m!=9 && m!=4)
                {
                    bool fist=(id is 3 or 14 or 28) && Mathf.Abs(m)==2;
                    float thrust=fist ? (hand==side || (boxing && contacts>=3) ? beat : .26f*beat) : 0;
                    if(fist)
                    {
                        float wind=boxing ? load*(contacts>=2 ? 2.6f : (contacts==0?1:-1)==side ? 1.6f:.2f) : load;
                        angle=Quaternion.Euler(-wind*18f-thrust*32f+stride*side*9f*Mathf.Sin(gait),side*(9*load-12*thrust),0);
                        pin.localPosition=joints[i].Home+size*(Vector3.forward*(thrust*.32f-.12f*wind)+Vector3.up*(wind*.14f+thrust*.1f));
                    }
                    else if(id==20 && m==7) angle*=Quaternion.Euler(sting ? (contacts==0?-load*9:contacts==1?-load*18:24) : load*19f-beat*23f,0,0);
                }
                if(move02!=0 && Mathf.Abs(m)==7){
                    float k=Mathf.SmoothStep(0,1,time02/.125f);
                    float lift=move02==3?22+27*k:(move02==4&&side<0?0:68)*load02*(1-k);
                    angle=Quaternion.Euler(-lift,side*(move02==3?58*k-12:19*load02-52*k),0);
                }
                pin.localRotation=plantPose?angle*PlantJoint(m,side,load,beat):angle;
            }
        }
    }
}
