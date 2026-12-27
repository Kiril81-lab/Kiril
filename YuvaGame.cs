using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable] public class Lot
{
    public int x, z, level = 1, rot;
    public string type, baseColor;
    public Lot(int x,int z,string type,int rot=0) { this.x=x; this.z=z; this.type=type; this.rot=rot; }
}
[Serializable] public class ValleySave
{
    public double money = 1000000;
    public float hour = 8;
    public int days, month = 1;
    public int gateX = 24, gateZ = 27;
    public List<Lot> lots = new List<Lot>();
}
public class YuvaGame : MonoBehaviour
{
    public const int N=48;
    public const int DefaultGateX=N/2, DefaultGateZ=N/2+3;
    public static readonly Vector2Int[] D = {new Vector2Int(0,-1),new Vector2Int(1,0),new Vector2Int(0,1),new Vector2Int(-1,0)};
    static readonly string[] Homes={"house","cottage","duplex","villa","row","apart","residence"};
    static readonly string[] Shops={"market","produce","bakery","cafe","restaurant","pharmacy","hardware","fuel","supermarket","shop"};
    static readonly string[] Tools={"road","house","cottage","duplex","villa","row","apart","residence","market","produce","bakery","cafe","restaurant","pharmacy","hardware","fuel","supermarket","shop"};
    public class Economy
    {
        public int cost, upkeep, capacity, revenue, demand;
        public Economy(int c,int u,int cap=0,int rev=0,int dem=0) { cost=c;upkeep=u;capacity=cap;revenue=rev;demand=dem; }
    }
    public static readonly Dictionary<string,Economy> Prices=new Dictionary<string,Economy> {
        {"road",new Economy(1800,25)}, {"house",new Economy(45000,180,4)},
        {"cottage",new Economy(32000,130,3)}, {"duplex",new Economy(85000,340,8)},
        {"villa",new Economy(125000,480,7)}, {"row",new Economy(110000,420,12)},
        {"apart",new Economy(210000,850,24)}, {"residence",new Economy(390000,1500,48)},
        {"market",new Economy(35000,220,0,1800,8)}, {"produce",new Economy(42000,250,0,2400,10)},
        {"bakery",new Economy(58000,350,0,3400,14)}, {"cafe",new Economy(65000,420,0,3700,16)},
        {"restaurant",new Economy(92000,580,0,5600,24)}, {"pharmacy",new Economy(78000,430,0,4400,20)},
        {"hardware",new Economy(72000,410,0,4000,18)}, {"fuel",new Economy(185000,1050,0,10500,45)},
        {"supermarket",new Economy(165000,880,0,9000,38)}, {"shop",new Economy(150000,900,0,8500,40)}
    };
    public ValleySave data;
    public readonly Dictionary<int,Lot> lots=new Dictionary<int,Lot>();
    public HashSet<int> connected=new HashSet<int>();
    public int population, net, revenue, costs;
    public static int Key(int x,int z) { return x+z*N; }
    public static bool Valid(int x,int z) { return x>=0&&z>=0&&x<N&&z<N; }
    public static Vector2Int Front(int rot) { return new Vector2Int[]{new Vector2Int(0,1),new Vector2Int(-1,0),new Vector2Int(0,-1),new Vector2Int(1,0)}[rot%4]; }
    GameObject world, structures, preview, marker;
    Collider ground;
    Camera cam; Light sun;
    readonly List<Light> lamps=new List<Light>();
    WalkerManager walkers;
    string tool="inspect", message="";
    int rotation, speedIndex, selected=-1, hoverX=-1, hoverZ=-1, previewKey=-999;
    readonly int[] speeds={1,2,4,8,16};
    readonly float[] revenueBonuses={1f,1.125f,1.25f,1.375f,1.5f};
    static readonly string[] WallColors={"d7bd91","b97858","a5b9a0","8faaba","d8a9a0","b4a5c8"};
    bool paused;
    float yaw=45, distance=57, noticeUntil, walkTime;
    Vector3 focus=new Vector3(DefaultGateX*WorldArt.Cell,0,DefaultGateX*WorldArt.Cell);
    TrafficManager traffic;
    WildlifeManager wildlife;
    Transform nature;
    readonly Dictionary<int,GameObject> trees=new Dictionary<int,GameObject>();
    Rect panel=new Rect(0,72,245,100);
    Vector2 scroll;
    GUIStyle heading, small;
    string search="";
    string SavePath { get { return Path.Combine(Application.persistentDataPath,"valley.json"); } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (!FindObjectOfType<YuvaGame>()) new GameObject("Yuva").AddComponent<YuvaGame>(); }
    void Awake()
    {
        Application.targetFrameRate=60;
        world=new GameObject("Yuva Vadisi");
        ground=WorldArt.Terrain(world.transform).GetComponent<Collider>();
        var cameraObject=new GameObject("Kamera"); cam=cameraObject.AddComponent<Camera>(); cameraObject.tag="MainCamera";
        cam.orthographic=true; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.60f,.73f,.71f);
        cam.farClipPlane=500; cam.nearClipPlane=.1f;
        sun=new GameObject("Gunes").AddComponent<Light>(); sun.type=LightType.Directional; sun.shadows=LightShadows.Soft;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        walkers=new GameObject("Yayalar").AddComponent<WalkerManager>();
        traffic=new GameObject("Trafik").AddComponent<TrafficManager>();
        wildlife=new GameObject("Yaban hayati").AddComponent<WildlifeManager>();
        nature=new GameObject("Bitki ortusu").transform; nature.SetParent(world.transform);
        for(int z=0;z<N;z++) for(int x=0;x<N;x++) {
            if(WorldArt.Hash(x+39,z+17)<WorldArt.TreeDensity(x+.5f,z+.5f))
                trees[Key(x,z)]=WorldArt.Tree(nature,x,z);
            else if(WorldArt.Hash(x+71,z+93)<.26f&&WorldArt.Height(x+.5f,z+.5f)<16)
                trees[Key(x,z)]=WorldArt.Grass(nature,x,z);
        }
        NewGame(); PositionCamera();
    }
    void NewGame()
    {
        data=new ValleySave(); lots.Clear();
        for(int z=DefaultGateZ-4;z<=DefaultGateZ;z++) Put(new Lot(DefaultGateX,z,"road"));
        Put(new Lot(DefaultGateX-1,DefaultGateZ-3,"house")); Put(new Lot(DefaultGateX+1,DefaultGateZ-2,"market"));
        Refresh();
    }
    void Put(Lot l) { lots[Key(l.x,l.z)]=l; }
    public bool IsRoad(int x,int z)
    {
        return Valid(x,z)&&lots.TryGetValue(Key(x,z),out Lot l)&&l.type=="road";
    }
    void EconomyRefresh()
    {
        connected.Clear(); var q=new Queue<int>();
        if(Valid(data.gateX,data.gateZ)) q.Enqueue(Key(data.gateX,data.gateZ));
        while(q.Count>0) {
            int k=q.Dequeue(),x=k%N,z=k/N;
            if(!IsRoad(x,z)||!connected.Add(k)) continue;
            foreach(var d in D) if(Valid(x+d.x,z+d.y)) q.Enqueue(Key(x+d.x,z+d.y));
        }
        population=0; costs=0; revenue=0;
        foreach(var l in lots.Values) {
            Economy e=Prices[l.type]; costs+=e.upkeep*l.level;
            if(e.capacity>0&&Linked(l)) population+=e.capacity*l.level;
        }
        foreach(var l in lots.Values) {
            Economy e=Prices[l.type];
            if(e.revenue>0&&Linked(l)) revenue+=Mathf.RoundToInt(e.revenue*l.level*Mathf.Min(1f,(float)population/(e.demand*l.level)));
        }
        net=revenue-costs;
    }
    public bool Linked(Lot l)
    {
        if(l.type=="road") return connected.Contains(Key(l.x,l.z));
        foreach(var d in D) if(Valid(l.x+d.x,l.z+d.y)&&connected.Contains(Key(l.x+d.x,l.z+d.y))) return true;
        return false;
    }
    void Refresh()
    {
        EconomyRefresh();
        if(structures) { WorldArt.ReleaseMeshes(structures); Destroy(structures); }
        structures=new GameObject("Yapilar"); structures.transform.SetParent(world.transform);
        lamps.Clear();
        foreach(var l in lots.Values) {
            if(l.type=="road") {
                if((l.x+l.z)%2==0) AddLamp(l.x,l.z);
            } else WorldArt.Building(structures.transform,l.x,l.z,l.type,l.level,l.rot,l.baseColor);
        }
        WorldArt.Roads(structures.transform,lots.Values,IsRoad);
        foreach(var tree in trees) if(tree.Value) tree.Value.SetActive(!lots.ContainsKey(tree.Key));
        walkers.Rebuild(lots,connected);
        traffic.Rebuild(lots,connected);
        wildlife.SetWorld(lots);
        selected=-1; InvalidatePreview();
    }
    void AddLamp(int x,int z)
    {
        var root=new GameObject("Sokak lambasi"); root.transform.SetParent(structures.transform);
        root.transform.position=WorldArt.Point(x+.77f,z+.75f);
        WorldArt.Box(root.transform,new Vector3(0,1.5f,0),new Vector3(.10f,3,.10f),WorldArt.Mat("58605b"));
        WorldArt.Box(root.transform,new Vector3(-.24f,3,0),new Vector3(.58f,.13f,.26f),WorldArt.Mat("d9b66c"));
        if(lamps.Count<24) {
            var light=new GameObject("Isik").AddComponent<Light>(); light.transform.SetParent(root.transform,false);
            light.transform.localPosition=new Vector3(-.24f,2.9f,0); light.type=LightType.Point;
            light.color=new Color(1,.68f,.30f); light.range=7; lamps.Add(light);
        }
    }
    void PositionCamera()
    {
        Quaternion q=Quaternion.Euler(48,yaw,0);
        cam.transform.rotation=q; cam.transform.position=focus-q*Vector3.forward*125;
        cam.orthographicSize=distance;
    }
    void Update()
    {
        float dt=Time.deltaTime;
        bool typing=GUI.GetNameOfFocusedControl()=="search";
        if(!paused) {
            float sim=dt*speeds[speedIndex]; data.hour+=sim*24/30f; walkTime+=sim;
            data.money+=(revenue*revenueBonuses[speedIndex]-costs)*sim/90f;
            while(data.hour>=24) { data.hour-=24; data.days++; if(data.days%3==0) data.month++; }
        }
        float daylight=Mathf.Clamp01(Mathf.Sin((data.hour-6)/12*Mathf.PI)*3);
        daylight=daylight*daylight*(3-2*daylight);
        sun.transform.rotation=Quaternion.Euler(15+Mathf.Sin((data.hour-6)/12*Mathf.PI)*60, data.hour*15,0);
        sun.intensity=.12f+daylight*1.15f;
        sun.color=Color.Lerp(new Color(1,.65f,.39f),new Color(1,.96f,.84f),daylight);
        RenderSettings.ambientLight=Color.Lerp(new Color(.17f,.22f,.38f),new Color(.70f,.74f,.66f),daylight);
        WorldArt.Night(1-daylight);
        foreach(var l in lamps) if(l) { l.enabled=daylight<.75f; l.intensity=(1-daylight)*2.1f; }
        walkers.Tick(walkTime,data.hour);
        traffic.Tick(paused?0:dt*speeds[speedIndex],data.hour);
        wildlife.Tick(walkTime,data.hour);
        if(!typing) {
            Vector3 f=Quaternion.Euler(0,yaw,0)*Vector3.forward, r=Quaternion.Euler(0,yaw,0)*Vector3.right;
            Vector3 move=f*(Input.GetAxisRaw("Vertical"))+r*(Input.GetAxisRaw("Horizontal"));
            focus+=move.normalized*dt*distance*.65f;
            focus.x=Mathf.Clamp(focus.x,0,N*WorldArt.Cell); focus.z=Mathf.Clamp(focus.z,0,N*WorldArt.Cell);
        }
        if(!typing&&Input.GetKeyDown(KeyCode.Q)) yaw-=90;
        if(!typing&&Input.GetKeyDown(KeyCode.E)) yaw+=90;
        if(!typing&&Input.GetKeyDown(KeyCode.R)) Rotate();
        if(Input.GetKeyDown(KeyCode.Escape)) { GUI.FocusControl(null); tool="inspect"; selected=-1; InvalidatePreview(); }
        bool overUI=Input.mousePosition.x<245&&Screen.height-Input.mousePosition.y>72 || Screen.height-Input.mousePosition.y<72;
        if(!overUI) distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*4,9,95);
        if(Input.GetMouseButton(2)||Input.GetMouseButton(1)) {
            Vector3 delta=Quaternion.Euler(0,yaw,0)*new Vector3(-Input.GetAxis("Mouse X"),0,-Input.GetAxis("Mouse Y"));
            focus+=delta*distance*.06f;
        }
        PositionCamera();
        if(overUI) { HidePreview(); return; }
        Ray ray=cam.ScreenPointToRay(Input.mousePosition);
        if(ground.Raycast(ray,out RaycastHit hit,500)) {
            int x=Mathf.FloorToInt(hit.point.x/WorldArt.Cell), z=Mathf.FloorToInt(hit.point.z/WorldArt.Cell);
            if(Valid(x,z)) {
                hoverX=x; hoverZ=z; ShowPreview(x,z);
                if(Input.GetMouseButtonDown(0)) Click(x,z);
                return;
            }
        }
        HidePreview();
    }
    void Notify(string text) { message=text; noticeUntil=Time.unscaledTime+3; }
    void Rotate()
    {
        if(tool=="inspect"&&selected>=0&&lots.TryGetValue(selected,out Lot l)&&l.type!="road") {
            l.rot=(l.rot+1)%4; int k=selected; Refresh(); selected=k; Notify("Yapı döndürüldü.");
        } else if(Prices.ContainsKey(tool)&&tool!="road") {
            rotation=(rotation+1)%4; InvalidatePreview(); Notify("Yerleştirme yönü değişti.");
        }
    }
    void Click(int x,int z)
    {
        int k=Key(x,z); lots.TryGetValue(k,out Lot l);
        if(tool=="inspect") { selected=l==null?-1:k; InvalidatePreview(); return; }
        if(tool=="erase") {
            if(k==Key(data.gateX,data.gateZ)) { Notify("Ana yol kaldırılamaz."); return; }
            if(l!=null) { data.money+=Prices[l.type].cost*.25; lots.Remove(k); Refresh(); Notify("Yapı kaldırıldı."); }
            return;
        }
        if(l!=null) { Notify("Bu alan dolu."); return; }
        if(!Prices.ContainsKey(tool)) return;
        if(data.money<Prices[tool].cost) { Notify("Sermaye yetersiz."); return; }
        data.money-=Prices[tool].cost; Put(new Lot(x,z,tool,rotation)); Refresh();
        Notify("Yerleştirildi.");
    }
    void InvalidatePreview() { previewKey=-999; HidePreview(); }
    void HidePreview() { if(preview) { WorldArt.ReleaseMeshes(preview); Destroy(preview); } if(marker) Destroy(marker); preview=null;marker=null;previewKey=-999; }
    void ShowPreview(int x,int z)
    {
        int k=Key(x,z), target=tool=="inspect"?selected:k;
        int signature=(target+1)*100+rotation*4+speedIndex;
        if(previewKey==signature) return;
        HidePreview(); previewKey=signature;
        if(tool=="inspect") {
            if(selected<0) return;
            x=selected%N; z=selected/N; k=selected;
        } else if(tool=="erase") { if(!lots.ContainsKey(k)) return; }
        else if(!Prices.ContainsKey(tool)) return;
        bool ok=tool=="inspect"||tool=="erase"||!lots.ContainsKey(k)&&data.money>=Prices[tool].cost;
        marker=GameObject.CreatePrimitive(PrimitiveType.Cube); marker.name="Secim";
        Destroy(marker.GetComponent<Collider>());
        marker.transform.position=WorldArt.Point(x+.5f,z+.5f,.14f);
        marker.transform.localScale=new Vector3(3.9f,.08f,3.9f);
        marker.GetComponent<Renderer>().sharedMaterial=WorldArt.Mat(ok?"e4c779":"d66d55");
        if(ok&&tool!="inspect"&&tool!="erase"&&tool!="road") {
            preview=WorldArt.Building(world.transform,x,z,tool,1,rotation);
            preview.transform.position+=Vector3.up*.10f;
        }
    }
    void Save()
    {
        data.lots=new List<Lot>(lots.Values);
        try { File.WriteAllText(SavePath,JsonUtility.ToJson(data,true)); Notify("Oyun kaydedildi."); }
        catch(Exception) { Notify("Kayıt yapılamadı."); }
    }
    void Load()
    {
        try {
            if(!File.Exists(SavePath)) { Notify("Kayıt bulunamadı."); return; }
            ValleySave s=JsonUtility.FromJson<ValleySave>(File.ReadAllText(SavePath));
            if(s==null||s.lots==null) throw new Exception();
            var valid=new List<Lot>();
            foreach(var l in s.lots) if(l!=null&&Valid(l.x,l.z)&&l.type!=null&&Prices.ContainsKey(l.type)&&l.level>=1&&l.level<=3) valid.Add(l);
            if(!valid.Exists(l=>l.x==s.gateX&&l.z==s.gateZ&&l.type=="road") &&
                valid.Exists(l=>l.x==12&&l.z==16&&l.type=="road")) {
                foreach(var l in valid) { l.x+=DefaultGateX-12;l.z+=DefaultGateZ-16; }
                valid.RemoveAll(l=>!Valid(l.x,l.z));s.gateX=DefaultGateX;s.gateZ=DefaultGateZ;
            }
            data=s; lots.Clear(); foreach(var l in valid) Put(l); Refresh();
            focus=WorldArt.Point(data.gateX+.5f,data.gateZ+.5f); Notify("Kayıt açıldı.");
        } catch(Exception) { Notify("Kayıt açılamadı."); }
    }
    string NameOf(string id) { return id=="road"?"Yol":WorldArt.Specs[id].Name; }
    void OnGUI()
    {
        if(heading==null) {
            heading=new GUIStyle(GUI.skin.label) {fontSize=21,fontStyle=FontStyle.Bold};
            heading.normal.textColor=new Color(1,.85f,.53f);
            small=new GUIStyle(GUI.skin.label) {fontSize=12,wordWrap=true};
        }
        GUI.Box(new Rect(0,0,Screen.width,72),"");
        GUI.Label(new Rect(14,7,115,30),"YUVA",heading);
        GUI.Label(new Rect(14,40,130,22),"KÖY TYCOON",small);
        GUI.Label(new Rect(135,12,190,25),"Sermaye  ₺"+Math.Round(data.money).ToString("N0"));
        GUI.Label(new Rect(135,39,190,24),"Net / ay  ₺"+Mathf.RoundToInt(net+revenue*(revenueBonuses[speedIndex]-1)).ToString("N0"));
        GUI.Label(new Rect(330,12,130,25),"Nüfus  "+population);
        int h=(int)data.hour, min=(int)((data.hour-h)*60);
        GUI.Label(new Rect(330,39,155,25),string.Format("Y{0} A{1}  {2:00}:{3:00}",1+(data.month-1)/12,1+(data.month-1)%12,h,min));
        if(GUI.Button(new Rect(490,19,76,34),paused?"Devam":"Duraklat")) paused=!paused;
        if(GUI.Button(new Rect(573,19,48,34),speeds[speedIndex]+"×")) speedIndex=(speedIndex+1)%speeds.Length;
        if(GUI.Button(new Rect(629,19,65,34),"Kaydet")) Save();
        if(GUI.Button(new Rect(700,19,55,34),"Aç")) Load();
        GUI.Label(new Rect(765,15,215,24),"Gelir bonusu  +%"+Mathf.RoundToInt((revenueBonuses[speedIndex]-1)*100));
        GUI.Label(new Rect(765,39,250,24),"Gerçek zaman: "+speeds[speedIndex]+"×",small);
        panel.height=Screen.height-72; GUI.Box(panel,"");
        GUI.Label(new Rect(12,80,225,30),"İnşaat menüsü",heading);
        GUI.SetNextControlName("search");
        search=GUI.TextField(new Rect(12,114,219,26),search);
        if(GUI.Button(new Rect(12,146,106,27),"İncele")) { tool="inspect"; selected=-1; InvalidatePreview(); }
        if(GUI.Button(new Rect(124,146,107,27),"Kaldır")) { tool="erase"; InvalidatePreview(); }
        GUILayout.BeginArea(new Rect(10,180,225,Mathf.Max(80,Screen.height-315)));
        scroll=GUILayout.BeginScrollView(scroll);
        foreach(string id in Tools) {
            string label=NameOf(id);
            if(search.Length>0&&label.IndexOf(search,StringComparison.CurrentCultureIgnoreCase)<0) continue;
            if(GUILayout.Button((tool==id?"▶ ":"")+label+"  ₺"+Prices[id].cost.ToString("N0"),GUILayout.Height(29))) {
                tool=id; selected=-1; InvalidatePreview();
            }
        }
        GUILayout.EndScrollView(); GUILayout.EndArea();
        float bottom=Screen.height-124;
        GUI.Label(new Rect(12,bottom,220,24),"R: yönü döndür · Q/E: kamera",small);
        GUI.Label(new Rect(12,bottom+23,220,23),"WASD: kaydır · Tekerlek: yakınlaş",small);
        if(selected>=0&&lots.TryGetValue(selected,out Lot l)&&l.type!="road") {
            GUI.Label(new Rect(12,bottom+45,220,23),NameOf(l.type)+" · Seviye "+l.level);
            if(l.level<3&&GUI.Button(new Rect(12,bottom+70,218,28),"Genişlet")) {
                int cost=(int)(Prices[l.type].cost*.65f*l.level);
                if(data.money>=cost) { data.money-=cost; l.level++; int k=selected; Refresh(); selected=k; }
                else Notify("Sermaye yetersiz.");
            }
            if(GUI.Button(new Rect(12,bottom+98,218,25),"Duvar rengini değiştir")) {
                int index=Array.IndexOf(WallColors,l.baseColor);
                l.baseColor=WallColors[(index+1)%WallColors.Length];
                int k=selected; Refresh(); selected=k;
            }
        }
        if(Time.unscaledTime<noticeUntil) GUI.Box(new Rect(Screen.width/2-150,Screen.height-45,300,32),message);
    }
}
