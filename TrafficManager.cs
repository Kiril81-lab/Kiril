using System.Collections.Generic;
using UnityEngine;

public class TrafficManager : MonoBehaviour
{
    class Car
    {
        public Transform root;
        public int previous,current,next,after;
        public float progress,speed;
    }
    readonly List<Car> cars=new List<Car>();
    HashSet<int> roads=new HashSet<int>();
    System.Random random=new System.Random(1847);
    static readonly string[] Paint={"b65c43","537c91","d2c5a0","e1b64f","617b62","a4a9a5","805f79"};
    static Vector3 Center(int k)
    {
        return WorldArt.Point(k%YuvaGame.N+.5f,k/YuvaGame.N+.5f,.13f);
    }
    int Choose(int at,int avoid)
    {
        var choices=new List<int>();
        int x=at%YuvaGame.N,z=at/YuvaGame.N;
        foreach(var d in YuvaGame.D) {
            int a=x+d.x,b=z+d.y,k=YuvaGame.Key(a,b);
            if(YuvaGame.Valid(a,b)&&roads.Contains(k)&&k!=avoid) choices.Add(k);
        }
        if(choices.Count>0) return choices[random.Next(choices.Count)];
        return roads.Contains(avoid)?avoid:at;
    }
    public void Rebuild(Dictionary<int,Lot> lots,HashSet<int> connected)
    {
        if(roads.SetEquals(connected)) return;
        foreach(var c in cars) if(c.root) Destroy(c.root.gameObject);
        cars.Clear(); roads=new HashSet<int>(connected); random=new System.Random(1847);
        var starts=new List<int>();
        foreach(int k in roads) if(Choose(k,k)!=k) starts.Add(k);
        starts.Sort(); if(starts.Count==0) return;
        int count=Mathf.Clamp(roads.Count/3,1,32);
        for(int i=0;i<count;i++) {
            int cur=starts[(i*starts.Count/count)%starts.Count],next=Choose(cur,cur);
            var c=new Car {current=cur,next=next,previous=cur,after=Choose(next,cur),
                progress=(float)random.NextDouble()*.65f,speed=2.7f+(float)random.NextDouble()*2.1f};
            c.root=MakeCar(i); cars.Add(c);
        }
    }
    Transform MakeCar(int i)
    {
        var go=new GameObject(i%5==4?"Teslimat araci":"Otomobil"); go.transform.SetParent(transform);
        Transform p=go.transform; Material paint=WorldArt.Mat(Paint[i%Paint.Length]);
        Material glass=WorldArt.Mat("436674"), tire=WorldArt.Mat("303633");
        WorldArt.Box(p,new Vector3(0,.43f,0),new Vector3(1.08f,.36f,2.18f),paint);
        if(i%5==4) {
            WorldArt.Box(p,new Vector3(0,.86f,-.48f),new Vector3(1.02f,.75f,1.12f),WorldArt.Mat("d5c8a8"));
            WorldArt.Box(p,new Vector3(0,.78f,.49f),new Vector3(.93f,.45f,.68f),glass);
        } else {
            WorldArt.Box(p,new Vector3(0,.77f,-.09f),new Vector3(.91f,.40f,1.09f),glass);
            WorldArt.Box(p,new Vector3(0,.99f,-.13f),new Vector3(.91f,.09f,.88f),paint);
        }
        foreach(float x in new[]{-.55f,.55f}) foreach(float z in new[]{-.72f,.72f}) {
            var wheel=WorldArt.Shape(p,PrimitiveType.Cylinder,new Vector3(x,.25f,z),new Vector3(.43f,.12f,.43f),tire);
            wheel.transform.localRotation=Quaternion.Euler(0,0,90);
        }
        foreach(float x in new[]{-.34f,.34f}) {
            WorldArt.Box(p,new Vector3(x,.48f,1.10f),new Vector3(.24f,.13f,.035f),WorldArt.Mat("f0d58c"));
            WorldArt.Box(p,new Vector3(x,.48f,-1.10f),new Vector3(.22f,.12f,.035f),WorldArt.Mat("af4636"));
        }
        return p;
    }
    static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
    {
        return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
    }
    public void Tick(float dt,float hour)
    {
        foreach(var car in cars) {
            car.progress+=dt*car.speed/WorldArt.Cell;
            while(car.progress>=1) {
                car.progress-=1;car.previous=car.current;car.current=car.next;car.next=car.after;
                car.after=Choose(car.next,car.current);
            }
            Vector3 a=Center(car.previous),b=Center(car.current),c=Center(car.next),d=Center(car.after);
            Vector3 pos=Curve(a,b,c,d,car.progress);
            pos.y=WorldArt.Height(pos.x/WorldArt.Cell,pos.z/WorldArt.Cell)+.13f;
            Vector3 dir=Curve(a,b,c,d,Mathf.Min(1,car.progress+.01f))-Curve(a,b,c,d,car.progress);
            if(dir.sqrMagnitude<.00001f) dir=c-b;
            if(dir.sqrMagnitude>.00001f) {
                Vector3 right=Vector3.Cross(Vector3.up,dir).normalized;
                car.root.position=pos+right*.43f;
                car.root.rotation=Quaternion.LookRotation(dir,Vector3.up);
            }
        }
    }
}
