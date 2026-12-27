using System.Collections.Generic;
using UnityEngine;

public class WildlifeManager : MonoBehaviour
{
    class Animal
    {
        public Transform root;
        public Transform[] legs;
        public Vector3 position, destination;
        public float speed, phase, wait;
        public int species;
    }
    readonly List<Animal> animals=new List<Animal>();
    Dictionary<int,Lot> lots;
    System.Random rng=new System.Random(8351);
    float previousTime;
    float Rand() { return (float)rng.NextDouble(); }
    bool Clear(Vector3 p)
    {
        float x=p.x/WorldArt.Cell,z=p.z/WorldArt.Cell;
        int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(z);
        if(!YuvaGame.Valid(a,b)||WorldArt.Height(x,z)>24) return false;
        if(lots.ContainsKey(YuvaGame.Key(a,b))) return false;
        return WorldArt.Hash(a+39,b+17)>=WorldArt.TreeDensity(a+.5f,b+.5f);
    }
    bool ClearPath(Vector3 a,Vector3 b)
    {
        for(int i=0;i<=12;i++) if(!Clear(Vector3.Lerp(a,b,i/12f))) return false;
        return true;
    }
    public void SetWorld(Dictionary<int,Lot> worldLots)
    {
        lots=worldLots;
        if(animals.Count>0) return;
        for(int attempt=0;attempt<600&&animals.Count<36;attempt++) {
            float x=1+Rand()*(YuvaGame.N-2),z=1+Rand()*(YuvaGame.N-2);
            float c=YuvaGame.N*.5f,edge=Mathf.Max(Mathf.Abs(x-c),Mathf.Abs(z-c))/c;
            if(edge<.36f) continue;
            Vector3 p=WorldArt.Point(x,z);
            if(!Clear(p)) continue;
            int species=animals.Count%4;
            Animal a=Create(species); a.position=p; a.destination=p; a.phase=Rand()*6.28f;
            a.speed=new[]{1.25f,1.55f,.95f,.70f}[species]*(.8f+Rand()*.4f);
            a.root.position=p; animals.Add(a);
        }
    }
    static Transform Shape(Transform p,PrimitiveType type,Vector3 pos,Vector3 size,string color)
    {
        return WorldArt.Shape(p,type,pos,size,WorldArt.Mat(color)).transform;
    }
    static void Oval(Transform p,Vector3 pos,Vector3 size,string color)
    {
        Shape(p,PrimitiveType.Sphere,pos,size,color);
    }
    static void Rod(Transform p,Vector3 a,Vector3 b,float width,string color)
    {
        Vector3 d=b-a;
        Transform t=Shape(p,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(width,d.magnitude*.5f,width),color);
        t.rotation=Quaternion.FromToRotation(Vector3.up,d.normalized);
    }
    Animal Create(int species)
    {
        var root=new GameObject(new[]{"Geyik","Tilki","Tavsan","Koyun"}[species]);root.transform.SetParent(transform);
        Transform p=root.transform; var a=new Animal {root=p,species=species,legs=new Transform[4]};
        float scale=new[]{1f,.68f,.38f,.78f}[species];p.localScale=Vector3.one*scale;
        string col=new[]{"ad7546","ba6335","a9967a","d4cdb5"}[species];
        Oval(p,new Vector3(0,.86f,0),new Vector3(.48f,.57f,1.03f),col);
        Oval(p,new Vector3(0,1.04f,.39f),new Vector3(.34f,.46f,.40f),col);
        Oval(p,new Vector3(0,1.19f,.57f),new Vector3(.34f,.33f,.47f),col);
        Oval(p,new Vector3(0,1.15f,.78f),new Vector3(.24f,.19f,.24f),species==0?"d3a778":"76624d");
        foreach(float x in new[]{-.16f,.16f}) {
            Oval(p,new Vector3(x,1.25f,.70f),Vector3.one*.055f,"292d29");
            if(species==2) {
                Transform ear=Shape(p,PrimitiveType.Sphere,new Vector3(x*.55f,1.60f,.51f),new Vector3(.14f,.58f,.13f),col);
                ear.localRotation=Quaternion.Euler(-12,0,-x*90);
            } else {
                Transform ear=Shape(p,PrimitiveType.Sphere,new Vector3(x,1.38f,.49f),new Vector3(.14f,.25f,.13f),col);
                ear.localRotation=Quaternion.Euler(0,0,-x*140);
            }
        }
        int n=0;
        foreach(float x in new[]{-.15f,.15f}) foreach(float z in new[]{-.31f,.31f}) {
            var joint=new GameObject("Bacak");joint.transform.SetParent(p,false);
            joint.transform.localPosition=new Vector3(x,.75f,z);a.legs[n++]=joint.transform;
            Shape(joint.transform,PrimitiveType.Cylinder,new Vector3(0,-.33f,0),new Vector3(.115f,.33f,.115f),col);
            Oval(joint.transform,new Vector3(0,-.67f,.035f),new Vector3(.14f,.13f,.21f),species==0?"514536":col);
        }
        if(species==0) foreach(float x in new[]{-.12f,.12f}) {
            Vector3 b=new Vector3(x,1.32f,.48f),tip=new Vector3(x*2.1f,1.85f,.36f);
            Rod(p,b,tip,.055f,"805e3d");
            Rod(p,Vector3.Lerp(b,tip,.55f),new Vector3(x*3,1.72f,.48f),.04f,"805e3d");
        }
        if(species==1) {
            Transform tail=Shape(p,PrimitiveType.Sphere,new Vector3(0,.69f,-.67f),new Vector3(.29f,.34f,.74f),col);
            tail.localRotation=Quaternion.Euler(-20,0,0);
            Oval(p,new Vector3(0,.58f,-.97f),new Vector3(.20f,.22f,.28f),"e1d2b4");
        } else Oval(p,new Vector3(0,.90f,-.53f),Vector3.one*.19f,col);
        if(species==3) for(int i=0;i<6;i++) {
            float t=i*Mathf.PI/3;
            Oval(p,new Vector3(Mathf.Cos(t)*.19f,.91f,Mathf.Sin(t)*.33f),Vector3.one*.40f,"e0d8c3");
        }
        return a;
    }
    void Destination(Animal a)
    {
        for(int i=0;i<12;i++) {
            float angle=Rand()*Mathf.PI*2,dist=2+Rand()*9;
            Vector3 p=a.position+new Vector3(Mathf.Cos(angle)*dist,0,Mathf.Sin(angle)*dist);
            p.y=WorldArt.Height(p.x/WorldArt.Cell,p.z/WorldArt.Cell);
            if(ClearPath(a.position,p)) { a.destination=p; return; }
        }
        a.wait=2;
    }
    public void Tick(float time,float hour)
    {
        float dt=Mathf.Clamp(time-previousTime,0,2);previousTime=time;
        if(lots==null) return;
        foreach(var a in animals) {
            if(!Clear(a.position)) {
                bool found=false;
                for(int i=0;i<20;i++) {
                    Vector3 p=a.position+new Vector3((Rand()-.5f)*18,0,(Rand()-.5f)*18);
                    if(Clear(p)) { a.position=p;a.destination=p;a.wait=1;found=true;break; }
                }
                if(!found) { a.root.gameObject.SetActive(false);continue; }
            }
            a.root.gameObject.SetActive(true);
            if(a.wait>0) a.wait-=dt;
            else {
                if(Vector3.Distance(a.position,a.destination)<.20f) { a.wait=.5f+Rand()*3;Destination(a); }
                else if(!Clear(a.destination)) Destination(a);
                Vector3 next=Vector3.MoveTowards(a.position,a.destination,a.speed*dt);
                if(Clear(next)) a.position=next; else { a.destination=a.position;a.wait=1; }
            }
            a.position.y=WorldArt.Height(a.position.x/WorldArt.Cell,a.position.z/WorldArt.Cell);
            a.root.position=a.position;
            Vector3 dir=a.destination-a.position;dir.y=0;
            if(dir.sqrMagnitude>.01f) a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(dir),Mathf.Min(1,dt*4));
            float step=a.wait>0?0:Mathf.Sin(time*7+a.phase)*18;
            for(int i=0;i<4;i++) a.legs[i].localRotation=Quaternion.Euler((i==0||i==3?step:-step),0,0);
        }
    }
}
