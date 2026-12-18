using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    public static partial class DemoVisualFactory
    {
        internal static Transform FreightDoor(Transform parent, Vector3 exit)
        {
            var frame=Node(parent,"Freight shutter",exit+new Vector3(0,0,1.35f));
            for(int s=-1;s<=1;s+=2)
            {
                Part(frame,"Sideway","bevel",new Vector3(s*1.69f,1.14f,0),new Vector3(.38f,2.32f,.52f),"steel");
                Part(frame,"Drive box","bevel",new Vector3(s*1.67f,.51f,-.23f),new Vector3(.56f,.86f,.61f),"loaderTeal");
                for(int j=0;j<3;j++) Part(frame,"Guard chevron","cube",new Vector3(s*1.69f,1.16f+j*.34f,-.27f),new Vector3(.26f,.14f,.03f),"ochre",new Vector3(0,0,s*19));
            }
            Part(frame,"Hood","bevel",new Vector3(0,2.32f,0),new Vector3(3.85f,.33f,.58f),"dark");
            var door=Node(frame,"Retracting leaf",Vector3.zero);
            for(int i=0;i<5;i++)
            {
                Part(door,"Folded iron slat","bevel",new Vector3(0,.32f+i*.39f,0),new Vector3(3.05f,.39f,.20f),i==3?"ochre":"marine");
                Part(door,"Rolled edge","bevel",new Vector3(0,.13f+i*.39f,-.10f),new Vector3(2.98f,.064f,.08f),"brightSteel");
            }
            return door;
        }

        internal static void FinishShop(Transform t,ShiftLeg leg)
        {
            if(leg!=ShiftLeg.Bridge)
            {
                // Surface meshes follow the ground. These paint marks are outside the attack footprints.
                for(int s=-1;s<=1;s+=2)
                    for(int j=0;j<7;j++)
                    {
                        float x=s*8.7f;
                        Part(t,"Service aisle edge","cube",new Vector3(x,.028f,-6+j*2.35f),new Vector3(.10f,.016f,1.41f),"paint");
                        if(j%3==0) Part(t,"Inspection hatch","bevel",new Vector3(x+s*.96f,.027f,-6+j*2.35f),new Vector3(1.36f,.069f,.87f),"steel");
                    }
                string hue=leg==ShiftLeg.Shear?"oxide":leg==ShiftLeg.Prism?"marine":leg==ShiftLeg.Echo?"loaderTeal":"dark";
                for(int i=0;i<4;i++)
                {
                    float x=-7.2f+i*4.8f;
                    Part(t,"Retaining wall","bevel",new Vector3(x,.55f,10.9f),new Vector3(4.66f,1.23f,.61f),hue);
                    Part(t,"Hot pipe","cylinder",new Vector3(x,1.48f,10.86f),new Vector3(.19f,4.62f,.19f),"brass",new Vector3(0,0,90));
                    for(int k=-1;k<=1;k+=2)
                        Part(t,"Pipe flange","cylinder",new Vector3(x+k*1.82f,1.48f,10.86f),new Vector3(.35f,.10f,.35f),"steel",new Vector3(0,0,90));
                }
            }
            if(leg==ShiftLeg.Shear)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var line=Node(t,"Coil stock feeder",new Vector3(s*7.2f,.09f,-.8f+s*2));
                    Part(line,"Feeder bed","bevel",new Vector3(0,.28f,0),new Vector3(1.74f,.51f,4.15f),"marine");
                    for(int j=0;j<7;j++)
                        Part(line,"Feed roller","cylinder",new Vector3(0,.61f,-1.51f+.5f*j),new Vector3(.30f,1.47f,.30f),"brightSteel",new Vector3(0,0,90));
                    Part(line,"Steel coil","ring",new Vector3(0,1.26f,1.27f),new Vector3(1.43f,.68f,1.43f),"steel",new Vector3(0,0,90));
                    for(int j=0;j<3;j++) Part(line,"Banded strip","bevel",new Vector3(0,.87f+.079f*j,-.42f),new Vector3(1.15f,.065f,1.45f),j==2?"ochre":"brightSteel");
                }
            }
            if(leg==ShiftLeg.Prism)
            {
                for(int i=0;i<2;i++)
                {
                    float x=i==0?-3:5;
                    Part(t,"Cable trench","bevel",new Vector3(x,.04f,2.45f),new Vector3(.44f,.08f,5.5f),"dark");
                    for(int j=0;j<8;j++) Part(t,"Removable grille","cube",new Vector3(x,.091f,j*.67f),new Vector3(.48f,.018f,.13f),"brightSteel");
                }
            }
            if(leg==ShiftLeg.Echo)
            {
                for(int j=0;j<3;j++)
                {
                    var bin=Node(t,"Hopper valve",new Vector3(1.4f+j*2.46f,0,7.45f));
                    Part(bin,"Rosette hopper","hopper",new Vector3(0,1.04f,0),new Vector3(2.19f,1.67f,2.07f),"oxide");
                    for(int s=-1;s<=1;s+=2)
                        Part(bin,"Cradle","bevel",new Vector3(s*.83f,.37f,0),new Vector3(.16f,.79f,1.18f),"steel");
                    Part(bin,"Evacuation pipe","cylinder",new Vector3(0,.34f,-.61f),new Vector3(.31f,1.17f,.31f),"brass",new Vector3(90,0,0));
                }
            }
            if(leg==ShiftLeg.Bell)
            {
                for(int j=0;j<20;j++)
                {
                    float a=j*Mathf.PI*.1f;
                    Part(t,"Rounded foundry plate","bevel",new Vector3(5.71f*Mathf.Sin(a),.014f,1+5.71f*Mathf.Cos(a)),
                        new Vector3(1.68f,.056f,.65f),j%5==0?"brass":"steel",new Vector3(0,a*Mathf.Rad2Deg,0));
                }
            }
            t.gameObject.AddComponent<ShopBatches>().Bake();
        }
    }

    internal sealed class ShopBatches : MonoBehaviour
    {
        private readonly List<Mesh> owned=new List<Mesh>();
        internal void Bake()
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var f in GetComponentsInChildren<MeshFilter>())
            {
                var r=f.GetComponent<MeshRenderer>();
                if(r==null || f.sharedMesh==null || r.sharedMaterials.Length!=1 || r.sharedMaterial==null) continue;
                if(!groups.TryGetValue(r.sharedMaterial,out var group)) groups[r.sharedMaterial]=group=new List<CombineInstance>();
                group.Add(new CombineInstance{mesh=f.sharedMesh,transform=transform.worldToLocalMatrix*f.transform.localToWorldMatrix});
                r.enabled=false;
            }
            foreach(var pair in groups)
            {
                var batch=new Mesh { name="Shop static "+pair.Key.name };
                int count=0; foreach(var bit in pair.Value) count+=bit.mesh.vertexCount;
                if(count>65535) batch.indexFormat=IndexFormat.UInt32;
                batch.CombineMeshes(pair.Value.ToArray(),true,true); owned.Add(batch);
                var go=ShiftWorld.Node(transform,batch.name,Vector3.zero).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh=batch; go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }
        private void OnDestroy(){ foreach(var mesh in owned) if(mesh!=null) Destroy(mesh); }
    }
}
