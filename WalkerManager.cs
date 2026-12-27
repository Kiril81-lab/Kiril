using System.Collections.Generic;
using UnityEngine;

public class WalkerManager : MonoBehaviour
{
    class Walker
    {
        public Transform root, body, leftLeg, rightLeg, leftArm, rightArm;
        public List<Vector3> path;
        public List<float> lengths;
        public float distance, phase, speed, stay;
    }
    readonly List<Walker> agents=new List<Walker>();
    static readonly string[] coats={"a6523e","426b86","d0aa55","527d59","825d84","c7784e","536475","d6c7a1"};
    static readonly string[] skins={"d7a47b","b87e58","88583e","edbb92"};
    public void Rebuild(Dictionary<int,Lot> lots, HashSet<int> connected)
    {
        foreach(var a in agents) if(a.root) Destroy(a.root.gameObject);
        agents.Clear();
        var homes=new List<Lot>(); var shops=new List<Lot>();
        foreach(var l in lots.Values) {
            if(YuvaGame.Prices[l.type].capacity>0) homes.Add(l);
            if(YuvaGame.Prices[l.type].revenue>0) shops.Add(l);
        }
        foreach(var home in homes) {
            if(agents.Count>=70) break;
            var previous=new Dictionary<int,int>(); var queue=new Queue<int>();
            foreach(var d in YuvaGame.D) {
                int x=home.x+d.x,z=home.z+d.y,k=YuvaGame.Key(x,z);
                if(YuvaGame.Valid(x,z)&&connected.Contains(k)) { previous[k]=-1; queue.Enqueue(k); }
            }
            while(queue.Count>0) {
                int k=queue.Dequeue(),x=k%YuvaGame.N,z=k/YuvaGame.N;
                foreach(var d in YuvaGame.D) {
                    int nx=x+d.x,nz=z+d.y,n=YuvaGame.Key(nx,nz);
                    if(YuvaGame.Valid(nx,nz)&&connected.Contains(n)&&!previous.ContainsKey(n)) { previous[n]=k;queue.Enqueue(n); }
                }
            }
            var paths=new List<KeyValuePair<Lot,List<int>>>();
            var destinations=shops.Count>0?shops:homes;
            foreach(var dest in destinations) {
                if(dest==home) continue;
                foreach(var d in YuvaGame.D) {
                    int x=dest.x+d.x,z=dest.z+d.y,k=YuvaGame.Key(x,z);
                    if(!YuvaGame.Valid(x,z)||!previous.ContainsKey(k)) continue;
                    var path=new List<int>();
                    while(k>=0) { path.Add(k); k=previous[k]; }
                    path.Reverse(); paths.Add(new KeyValuePair<Lot,List<int>>(dest,path));
                }
            }
            paths.Sort((a,b)=>a.Value.Count.CompareTo(b.Value.Count));
            if(paths.Count==0) continue;
            int count=Mathf.Min(6,YuvaGame.Prices[home.type].capacity*home.level);
            for(int i=0;i<count&&agents.Count<70;i++) {
                float seed=WorldArt.Hash(home.x*17+i,home.z+21);
                var choice=paths[Mathf.Min(paths.Count-1,(int)(seed*Mathf.Min(paths.Count,6)))];
                var route=choice.Value; var dest=choice.Key;
                int first=route[0],last=route[route.Count-1];
                var points=new List<Vector3>();
                AddEntrance(points,home,first%YuvaGame.N,first/YuvaGame.N);
                for(int j=0;j<route.Count;j++) {
                    int k=route[j],x=k%YuvaGame.N,z=k/YuvaGame.N;
                    int pk=j>0?route[j-1]:YuvaGame.Key(home.x,home.z);
                    int nk=j+1<route.Count?route[j+1]:YuvaGame.Key(dest.x,dest.z);
                    Vector2 dir=new Vector2(nk%YuvaGame.N-pk%YuvaGame.N,nk/YuvaGame.N-pk/YuvaGame.N).normalized;
                    points.Add(WorldArt.Point(x+.5f-dir.y*.20f,z+.5f+dir.x*.20f,.16f));
                }
                var end=new List<Vector3>(); AddEntrance(end,dest,last%YuvaGame.N,last/YuvaGame.N);
                end.Reverse(); points.AddRange(end);
                Make(points,seed,i);
            }
        }
    }
    static void AddEntrance(List<Vector3> p,Lot l,int rx,int rz)
    {
        int target=0;
        for(int i=0;i<4;i++) if(l.x+YuvaGame.D[i].x==rx&&l.z+YuvaGame.D[i].y==rz) target=i;
        int r=(2+l.rot)%4,step=(target-r+4)%4<=2?1:-1;
        Vector2Int d=YuvaGame.D[r];
        p.Add(WorldArt.Point(l.x+.5f+d.x*.46f,l.z+.5f+d.y*.46f,.16f));
        while(r!=target) {
            int n=(r+step+4)%4; var a=YuvaGame.D[r]; var b=YuvaGame.D[n];
            p.Add(WorldArt.Point(l.x+.5f+(a.x+b.x)*.46f,l.z+.5f+(a.y+b.y)*.46f,.16f)); r=n;
        }
        d=YuvaGame.D[target];
        p.Add(WorldArt.Point(l.x+.5f+d.x*.46f,l.z+.5f+d.y*.46f,.16f));
    }
    static Transform Part(Transform parent,PrimitiveType type,Vector3 pos,Vector3 scale,string color)
    {
        return WorldArt.Shape(parent,type,pos,scale,WorldArt.Mat(color)).transform;
    }
    static Transform Joint(Transform parent,Vector3 pos,Vector3 end,Vector3 size,string color)
    {
        var joint=new GameObject("Eklemlı uzuv").transform;
        joint.SetParent(parent,false);joint.localPosition=pos;
        Part(joint,PrimitiveType.Capsule,end,size,color);
        return joint;
    }
    void Make(List<Vector3> path,float seed,int index)
    {
        var w=new Walker {path=path,lengths=new List<float>(),phase=seed*50,speed=1.1f+seed*.5f,stay=4+seed*18};
        w.lengths.Add(0);
        for(int i=1;i<path.Count;i++) w.lengths.Add(w.lengths[i-1]+Vector3.Distance(path[i-1],path[i]));
        w.distance=w.lengths[w.lengths.Count-1];
        var root=new GameObject("Yaya"); root.transform.SetParent(transform); w.root=root.transform;
        string coat=coats[Mathf.Min(7,(int)(seed*8))],skin=skins[index%4];
        w.body=Part(w.root,PrimitiveType.Capsule,new Vector3(0,1.04f,0),new Vector3(.36f,.37f,.29f),coat);
        Part(w.root,PrimitiveType.Sphere,new Vector3(0,1.55f,0),Vector3.one*.27f,skin);
        Part(w.root,PrimitiveType.Sphere,new Vector3(0,1.64f,-.035f),new Vector3(.28f,.17f,.27f),index%2==0?"594331":"332e28");
        if(index%3==0) Part(w.root,PrimitiveType.Cylinder,new Vector3(0,1.70f,0),new Vector3(.31f,.025f,.31f),coat);
        foreach(float x in new[]{-.055f,.055f})
            Part(w.root,PrimitiveType.Sphere,new Vector3(x,1.57f,.122f),Vector3.one*.033f,"35342b");
        w.leftLeg=Joint(w.root,new Vector3(-.10f,.77f,0),new Vector3(0,-.35f,0),new Vector3(.14f,.35f,.14f),"39454b");
        w.rightLeg=Joint(w.root,new Vector3(.10f,.77f,0),new Vector3(0,-.35f,0),new Vector3(.14f,.35f,.14f),"485258");
        foreach(var leg in new[]{w.leftLeg,w.rightLeg})
            Part(leg,PrimitiveType.Cube,new Vector3(0,-.72f,.045f),new Vector3(.15f,.12f,.27f),"343735");
        w.leftArm=Joint(w.root,new Vector3(-.22f,1.25f,0),new Vector3(0,-.25f,0),new Vector3(.12f,.26f,.12f),coat);
        w.rightArm=Joint(w.root,new Vector3(.22f,1.25f,0),new Vector3(0,-.25f,0),new Vector3(.12f,.26f,.12f),coat);
        foreach(var arm in new[]{w.leftArm,w.rightArm})
            Part(arm,PrimitiveType.Sphere,new Vector3(0,-.49f,0),Vector3.one*.13f,skin);
        if(index%2==1) Part(w.root,PrimitiveType.Cube,new Vector3(.24f,.75f,-.10f),new Vector3(.22f,.28f,.13f),"b08b57");
        agents.Add(w);
    }
    public void Tick(float time,float hour)
    {
        bool night=hour<5||hour>=22;
        for(int n=0;n<agents.Count;n++) {
            Walker w=agents[n]; if(!w.root||w.distance<.01f) continue;
            w.root.gameObject.SetActive(!night||n%6==0);
            float travel=w.distance/w.speed, t=(time+w.phase)%(2*travel+w.stay+7);
            bool reverse=false,moving=true; float d;
            if(t<travel) d=t*w.speed;
            else if(t<travel+w.stay) {d=w.distance;moving=false;}
            else if(t<2*travel+w.stay) {d=(2*travel+w.stay-t)*w.speed;reverse=true;}
            else {d=0;moving=false;}
            int j=1; while(j<w.lengths.Count-1&&w.lengths[j]<d) j++;
            float f=(d-w.lengths[j-1])/Mathf.Max(.001f,w.lengths[j]-w.lengths[j-1]);
            w.root.position=Vector3.Lerp(w.path[j-1],w.path[j],f);
            Vector3 dir=w.path[j]-w.path[j-1]; if(reverse) dir=-dir; dir.y=0;
            if(dir.sqrMagnitude>.001f) w.root.rotation=Quaternion.LookRotation(dir);
            float step=moving?Mathf.Sin(time*8+w.phase)*28:0;
            w.leftLeg.localRotation=Quaternion.Euler(step,0,0); w.rightLeg.localRotation=Quaternion.Euler(-step,0,0);
            w.leftArm.localRotation=Quaternion.Euler(-step*.7f,0,0); w.rightArm.localRotation=Quaternion.Euler(step*.7f,0,0);
        }
    }
}
