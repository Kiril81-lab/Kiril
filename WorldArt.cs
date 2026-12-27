using System.Collections.Generic;
using UnityEngine;

public static class WorldArt
{
    public const float Cell = 4f;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    public static Material Mat(string hex, bool texture = false)
    {
        string key = hex + (texture ? "T" : "");
        if (mats.TryGetValue(key, out Material m)) return m;
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        m = new Material(Shader.Find("Standard")) { color = c };
        m.SetFloat("_Glossiness", 0.15f);
        if (texture) m.mainTexture = Grain();
        mats[key] = m;
        return m;
    }
    static Texture2D grain;
    static readonly Dictionary<string,Material> patterns=new Dictionary<string,Material>();
    static Texture2D roofPattern, woodPattern;
    static Texture2D PatternTexture(bool wood)
    {
        if(wood&&woodPattern) return woodPattern;
        if(!wood&&roofPattern) return roofPattern;
        const int n=128; var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        var p=new Color[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
            int row=y/16,xx=(x+(row%2)*8)%16;
            float seam=wood?(y%16==0?.73f:1f):((y%16<2||xx<1)?.72f:1f);
            float g=seam*(.88f+Hash(x,y)*.10f+Mathf.PerlinNoise(x*.14f,y*.14f)*.08f);
            p[y*n+x]=new Color(g,g,g,1);
        }
        tex.SetPixels(p);tex.Apply(true);tex.wrapMode=TextureWrapMode.Repeat;
        if(wood) woodPattern=tex; else roofPattern=tex; return tex;
    }
    static Material Pattern(string hex,bool wood)
    {
        string key=hex+(wood?"wood":"tile");
        if(patterns.TryGetValue(key,out Material m)) return m;
        ColorUtility.TryParseHtmlString("#"+hex,out Color c);
        m=new Material(Shader.Find("Standard")) {color=c,mainTexture=PatternTexture(wood)};
        m.SetFloat("_Glossiness",.10f);patterns[key]=m;return m;
    }
    static Texture2D Grain()
    {
        if (grain) return grain;
        grain = new Texture2D(128, 128, TextureFormat.RGBA32, true);
        var pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) {
            float n = Mathf.PerlinNoise(x * .085f, y * .085f) * .22f + Hash(x, y) * .13f + .69f;
            pixels[y * 128 + x] = new Color(n, n, n);
        }
        grain.SetPixels(pixels); grain.Apply(); grain.wrapMode = TextureWrapMode.Repeat;
        return grain;
    }
    public static float Hash(int x, int z)
    {
        unchecked { uint n = (uint)(x * 374761393 + z * 668265263); n = (n ^ (n >> 13)) * 1274126177u; return (n ^ (n >> 16)) / 4294967295f; }
    }
    public static float Height(float x, float z)
    {
        float c=YuvaGame.N*.5f, e=Mathf.Max(Mathf.Abs(x-c),Mathf.Abs(z-c))/c;
        float h=Mathf.Pow(Mathf.Clamp01((e-.46f)/.54f),2);
        float ridge=1-Mathf.Abs(2*Mathf.PerlinNoise(x*.115f+8,z*.115f+3)-1);
        float mass=Mathf.PerlinNoise(x*.055f+21,z*.055f+7);
        return .192f+h*(3+17*ridge*ridge+5*mass);
    }
    public static float TreeDensity(float x,float z)
    {
        float forest=Mathf.PerlinNoise(x*.13f+9,z*.13f+5);
        float altitude=Height(x,z);
        return Mathf.Clamp01((forest-.36f)*.72f)*Mathf.Clamp01((23-altitude)/8f);
    }
    static Texture2D terrainTexture;
    static Texture2D TerrainTexture()
    {
        if(terrainTexture) return terrainTexture;
        const int size=1024;
        terrainTexture=new Texture2D(size,size,TextureFormat.RGBA32,true);
        var colors=new Color[size*size];
        Color meadow=new Color(.34f,.56f,.23f), moss=new Color(.20f,.40f,.19f),
              dry=new Color(.55f,.49f,.30f), rock=new Color(.49f,.49f,.43f);
        for(int j=0;j<size;j++) for(int i=0;i<size;i++) {
            float x=i/(float)(size-1)*YuvaGame.N,z=j/(float)(size-1)*YuvaGame.N;
            float broad=Mathf.PerlinNoise(x*.22f+4,z*.22f+8);
            float detail=Mathf.PerlinNoise(x*3.6f,z*3.6f);
            float height=Height(x,z);
            float slope=Mathf.Max(Mathf.Abs(Height(x+.16f,z)-height),Mathf.Abs(Height(x,z+.16f)-height))/.16f;
            Color c=Color.Lerp(moss,meadow,Mathf.Clamp01(broad*1.5f));
            c=Color.Lerp(c,dry,Mathf.Clamp01((broad-.67f)*2.7f)*.65f);
            c=Color.Lerp(c,rock,Mathf.Clamp01((slope-.9f)*.6f+(height-15)*.035f));
            float grain=.84f+detail*.20f+Hash(i,j)*.12f;
            colors[j*size+i]=new Color(c.r*grain,c.g*grain,c.b*grain,1);
        }
        terrainTexture.SetPixels(colors); terrainTexture.Apply(true); terrainTexture.wrapMode=TextureWrapMode.Clamp;
        return terrainTexture;
    }
    static Material terrainMat;
    static Material TerrainMaterial()
    {
        if(terrainMat) return terrainMat;
        terrainMat=new Material(Shader.Find("Standard")) {color=Color.white,mainTexture=TerrainTexture()};
        terrainMat.SetFloat("_Glossiness",.02f); return terrainMat;
    }
    public static Vector3 Point(float x, float z, float lift = 0) { return new Vector3(x * Cell, Height(x, z) + lift, z * Cell); }
    public static GameObject Box(Transform parent, Vector3 p, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false); go.transform.localPosition = p; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat; return go;
    }
    public static GameObject Shape(Transform parent, PrimitiveType type, Vector3 p, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false); go.transform.localPosition = p; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat; return go;
    }
    static Mesh CreateMesh(Vector3[] v, int[] triangles, Vector2[] uv)
    {
        Mesh m = new Mesh { name="YuvaGenerated" }; m.vertices = v; m.triangles = triangles; m.uv = uv; m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    public static GameObject Terrain(Transform parent)
    {
        int n = YuvaGame.N*3; var v = new Vector3[(n + 1) * (n + 1)]; var uv = new Vector2[v.Length]; var t = new List<int>();
        for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) {
            int i = z * (n + 1) + x; v[i] = Point(x * (float)YuvaGame.N / n, z * (float)YuvaGame.N / n); uv[i] = new Vector2(x/(float)n,z/(float)n);
            if (x < n && z < n) { int a = i, b = i + 1, c = i + n + 1, d = c + 1; t.AddRange(new[] { a, c, b, b, c, d }); }
        }
        var go = new GameObject("Arazi"); go.transform.SetParent(parent);
        Mesh mesh = CreateMesh(v, t.ToArray(), uv); go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = TerrainMaterial();
        go.AddComponent<MeshCollider>().sharedMesh = mesh; return go;
    }
    public static void Roads(Transform parent,IEnumerable<Lot> lots,System.Func<int,int,bool> isRoad)
    {
        for(int layer=0;layer<3;layer++) {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            float r=layer==0?.33f:.255f,lift=layer==0?.08f:layer==1?.105f:.13f;
            void Rect(float x,float z,float w,float d) {
                int k=v.Count;
                v.Add(Point(x,z,lift));v.Add(Point(x+w,z,lift));v.Add(Point(x,z+d,lift));v.Add(Point(x+w,z+d,lift));
                uv.Add(new Vector2(x,z));uv.Add(new Vector2(x+w,z));uv.Add(new Vector2(x,z+d));uv.Add(new Vector2(x+w,z+d));
                tris.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
            }
            foreach(var l in lots) {
                if(l.type!="road") continue;
                int x=l.x,z=l.z;bool n=isRoad(x,z-1),e=isRoad(x+1,z),s=isRoad(x,z+1),w=isRoad(x-1,z);
                if(layer<2) {
                    Rect(x+.5f-r,z+.5f-r,2*r,2*r);
                    if(n) Rect(x+.5f-r,z,2*r,.5f-r);
                    if(e) Rect(x+.5f+r,z+.5f-r,.5f-r,2*r);
                    if(s) Rect(x+.5f-r,z+.5f+r,2*r,.5f-r);
                    if(w) Rect(x,z+.5f-r,.5f-r,2*r);
                } else {
                    if(n) Rect(x+.485f,z+.10f,.03f,.23f);
                    if(e) Rect(x+.67f,z+.485f,.23f,.03f);
                    if(s) Rect(x+.485f,z+.67f,.03f,.23f);
                    if(w) Rect(x+.10f,z+.485f,.23f,.03f);
                }
            }
            if(v.Count==0) continue;
            var go=new GameObject("Yol katmani");go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=CreateMesh(v.ToArray(),tris.ToArray(),uv.ToArray());
            go.AddComponent<MeshRenderer>().sharedMaterial=Mat(layer==0?"b8b5a2":layer==1?"515956":"e1d5a5",layer<2);
        }
    }
    static Material window;
    public static Material Window
    {
        get {
            if (!window) { window = new Material(Shader.Find("Standard")); window.color = new Color(.27f,.48f,.51f); window.EnableKeyword("_EMISSION"); }
            return window;
        }
    }
    public static void Night(float n) { Window.SetColor("_EmissionColor", new Color(1f,.63f,.24f) * n * 1.8f); }
    public static void ReleaseMeshes(GameObject root)
    {
        if(!root) return;
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)) {
            // Primitive meshes are shared Unity assets. Only release generated meshes.
            if(f.sharedMesh && f.sharedMesh.name=="YuvaGenerated") Object.Destroy(f.sharedMesh);
        }
    }
    static void Roof(Transform p, float w, float d, float y, Material m, bool flat)
    {
        if (flat) { Box(p,new Vector3(0,y+.025f,0),new Vector3(w+.05f,.05f,d+.05f),m); return; }
        float a = w/2+.035f, b = d/2+.035f, rise = d*.35f;
        Vector3[] v = { new Vector3(-a,y,-b),new Vector3(a,y,-b),new Vector3(-a,y,b),new Vector3(a,y,b),
            new Vector3(-a,y+rise,0),new Vector3(a,y+rise,0) };
        var mesh = CreateMesh(v,new[] {0,4,1,1,4,5, 2,3,4,3,5,4, 0,2,4,1,5,3},
            new[] {Vector2.zero,Vector2.right,Vector2.up,Vector2.one,new Vector2(0,.5f),new Vector2(1,.5f)});
        var go = new GameObject("Cati"); go.transform.SetParent(p,false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
    }
    public static GameObject Tree(Transform parent,int x,int z)
    {
        var root=new GameObject("Agac"); root.transform.SetParent(parent);
        root.transform.position=Point(x+.5f,z+.5f); Transform p=root.transform;
        float h=1.5f+Hash(x+4,z)*1.3f;
        Shape(p,PrimitiveType.Cylinder,new Vector3(0,h*.28f,0),new Vector3(.23f,h*.28f,.23f),Mat("73533a"));
        if(Hash(z+5,x)>.48f) {
            Shape(p,PrimitiveType.Sphere,new Vector3(0,h*.80f,0),new Vector3(h*.68f,h*.95f,h*.68f),Mat(Hash(z,x)>.5f?"527e49":"416f43",true));
            Shape(p,PrimitiveType.Sphere,new Vector3(-h*.22f,h*.74f,0),Vector3.one*h*.43f,Mat("658e51",true));
        } else {
            Cone(p,new Vector3(0,h*.42f,0),h*.38f,h*.72f,Mat("376c43"));
            Cone(p,new Vector3(0,h*.76f,0),h*.27f,h*.65f,Mat("498451"));
        }
        return root;
    }
    static Mesh coneMesh;
    static void Cone(Transform p,Vector3 bottom,float radius,float height,Material mat)
    {
        if(!coneMesh) {
            var v=new Vector3[9]; var uv=new Vector2[9]; var tri=new int[24];
            for(int i=0;i<8;i++) {
                float a=i*Mathf.PI/4; v[i]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                uv[i]=new Vector2(i/8f,0); tri[i*3]=i;tri[i*3+1]=8;tri[i*3+2]=(i+1)%8;
            }
            v[8]=Vector3.up;uv[8]=new Vector2(.5f,1);
            coneMesh=CreateMesh(v,tri,uv);coneMesh.name="YuvaCone";
        }
        var go=new GameObject("Cam tacı");go.transform.SetParent(p,false);
        go.transform.localPosition=bottom;go.transform.localScale=new Vector3(radius,height,radius);
        go.AddComponent<MeshFilter>().sharedMesh=coneMesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    static readonly Mesh[] grassMeshes=new Mesh[3];
    public static GameObject Grass(Transform parent,int x,int z)
    {
        int variant=(x+z)%3;
        if(!grassMeshes[variant]) {
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int i=0;i<16;i++) {
                float a=Hash(i+variant*19,42)*Mathf.PI*2,r=Hash(i,variant+7)*.52f;
                Vector3 p=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                Vector3 side=new Vector3(-Mathf.Sin(a)*.035f,0,Mathf.Cos(a)*.035f);
                int k=v.Count;v.Add(p-side);v.Add(p+side);
                v.Add(p+new Vector3(Mathf.Cos(a)*.14f,.15f+Hash(i+4,variant)*.24f,Mathf.Sin(a)*.14f));
                uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);
                t.AddRange(new[]{k,k+1,k+2,k+2,k+1,k});
            }
            grassMeshes[variant]=CreateMesh(v.ToArray(),t.ToArray(),uv.ToArray());grassMeshes[variant].name="YuvaGrass";
        }
        var root=new GameObject("Cayir");root.transform.SetParent(parent);
        root.transform.position=Point(x+.2f+Hash(x,z)*.6f,z+.2f+Hash(z,x)*.6f);
        root.AddComponent<MeshFilter>().sharedMesh=grassMeshes[variant];
        var mat=Mat(variant==0?"71964a":variant==1?"87a85c":"628943");mat.enableInstancing=true;
        root.AddComponent<MeshRenderer>().sharedMaterial=mat;
        if(Hash(x+8,z+12)>.79f) {
            Shape(root.transform,PrimitiveType.Sphere,new Vector3(.10f,.22f,.04f),Vector3.one*.11f,Mat(variant==0?"eac758":"e9dfba"));
        }
        return root;
    }
    public class Spec
    {
        public string Name, Wall, Roof; public int Floors; public bool Home;
        public Spec(string name,string wall,string roof,int floors,bool home) { Name=name; Wall=wall; Roof=roof; Floors=floors; Home=home; }
    }
    public static readonly Dictionary<string,Spec> Specs = new Dictionary<string,Spec> {
        {"house",new Spec("Müstakil ev","e1c49a","a65c43",1,true)},
        {"duplex",new Spec("İki katlı ev","dcb588","914f42",2,true)},
        {"apart",new Spec("Apartman","c9b99c","657775",4,true)},
        {"cottage",new Spec("Kır evi","b18b62","876047",1,true)},
        {"villa",new Spec("Bahçeli villa","eee0be","b66c49",2,true)},
        {"row",new Spec("Sıra evler","d0a077","875345",2,true)},
        {"residence",new Spec("Rezidans","b2c3c3","536e70",6,true)},
        {"market",new Spec("Bakkal","dbb788","9c573a",1,false)},
        {"produce",new Spec("Manav","e0c18e","66824b",1,false)},
        {"bakery",new Spec("Fırın","dcb18c","a75039",1,false)},
        {"fuel",new Spec("Akaryakıt istasyonu","d5d4bf","4a7480",1,false)},
        {"cafe",new Spec("Kafe","b9a48e","755f51",1,false)},
        {"restaurant",new Spec("Lokanta","d6b18f","774b3c",2,false)},
        {"pharmacy",new Spec("Eczane","d9dbcb","54877b",1,false)},
        {"hardware",new Spec("Hırdavatçı","ad9677","626f68",1,false)},
        {"supermarket",new Spec("Süpermarket","b7c2b2","647976",1,false)},
        {"shop",new Spec("Ticaret merkezi","c5a98e","607779",3,false)}
    };
    public static GameObject Building(Transform parent, int x, int z, string type, int level, int rotation, string wallHex=null)
    {
        Spec s = Specs[type]; var root = new GameObject(s.Name); root.transform.SetParent(parent);
        root.transform.position = Point(x+.5f,z+.5f); root.transform.rotation = Quaternion.Euler(0,-90*rotation,0);
        root.transform.localScale = Vector3.one * Cell; Transform p = root.transform;
        string wallColor=s.Wall;
        if(wallHex!=null && wallHex.Length==6 && ColorUtility.TryParseHtmlString("#"+wallHex,out Color parsed)) wallColor=wallHex;
        Material wall = type=="cottage"?Pattern(wallColor,true):Mat(wallColor,true);
        Material roof = Pattern(s.Roof,false), wood = Mat("78583c"), glass = Window;
        Box(p,new Vector3(0,.018f,0),new Vector3(.96f,.036f,.96f),Mat(type=="villa"?"779652":"a89b7e",true));
        if (type == "fuel") {
            Box(p,new Vector3(-.25f,.2f,-.23f),new Vector3(.4f,.4f,.35f),wall);
            Box(p,new Vector3(-.25f,.42f,-.23f),new Vector3(.44f,.05f,.39f),roof);
            for (int i=0;i<2;i++) for(int j=0;j<2;j++) {
                float a=.05f+i*.30f,b=-.12f+j*.48f;
                Box(p,new Vector3(a,.34f,b),new Vector3(.035f,.68f,.035f),Mat("a8a99d"));
                Box(p,new Vector3(a+.04f,.14f,b),new Vector3(.08f,.25f,.09f),wall);
            }
            Box(p,new Vector3(.19f,.70f,.12f),new Vector3(.48f,.09f,.72f),roof);
            Box(p,new Vector3(.19f,.755f,.12f),new Vector3(.49f,.025f,.73f),Mat("e5bd65"));
            Box(p,new Vector3(-.43f,.30f,.32f),new Vector3(.045f,.60f,.045f),Mat("687571"));
            Box(p,new Vector3(-.43f,.61f,.32f),new Vector3(.18f,.18f,.09f),roof);
            return root;
        }
        float w=type=="cottage"?.62f:.76f, d=type=="villa"?.56f:.67f, fh=.43f;
        int floors=s.Floors+level-1; float h=floors*fh;
        Box(p,new Vector3(0,.04f+h/2,-.04f),new Vector3(w,h,d),wall);
        for(int f=0;f<floors;f++) {
            float y=.04f+f*fh+.23f, front=-.04f+d/2+.008f;
            if(f>0) Box(p,new Vector3(0,.04f+f*fh,-.04f),new Vector3(w+.025f,.025f,d+.025f),roof);
            for(int j=0;j<3;j++) {
                float xx=(j-1)*w*.27f;
                if(f==0 && j==0 && s.Home) Box(p,new Vector3(xx,.19f,front),new Vector3(.15f,.31f,.025f),wood);
                else {
                    Box(p,new Vector3(xx,y,front),new Vector3(w*.23f,.25f,.022f),wood);
                    Box(p,new Vector3(xx,y,front+.014f),new Vector3(w*.19f,.21f,.018f),glass);
                }
            }
            for(int j=0;j<2;j++) Box(p,new Vector3(w/2+.008f,y,-.04f+(j-.5f)*d*.45f),new Vector3(.025f,.22f,d*.29f),glass);
            for(int j=0;j<2;j++) Box(p,new Vector3((j-.5f)*w*.5f,y,-.04f-d/2-.008f),new Vector3(w*.24f,.22f,.025f),glass);
            if(s.Home && f>0) {
                float floor=.05f+f*fh;
                Box(p,new Vector3(0,floor,front+.06f),new Vector3(w*.8f,.035f,.15f),roof);
                Box(p,new Vector3(0,floor+.12f,front+.13f),new Vector3(w*.8f,.018f,.018f),wood);
                for(int rail=0;rail<5;rail++) Box(p,new Vector3((rail-2)*w*.19f,floor+.06f,front+.13f),new Vector3(.014f,.12f,.014f),wood);
            }
        }
        bool flat = !s.Home && type!="bakery" && type!="restaurant" && type!="hardware" || s.Floors>=4;
        Roof(p,w,d,.04f+h,roof,flat);
        if(type=="cottage" || type=="bakery") Box(p,new Vector3(-w*.25f,.04f+h+.16f,-.10f),new Vector3(.12f,.30f,.12f),Mat("95674e"));
        if(!s.Home) {
            Box(p,new Vector3(0,.39f,d/2-.02f),new Vector3(w+.02f,.14f,.035f),Mat("426b60"));
            var text = new GameObject("Tabela"); text.transform.SetParent(p,false);
            text.transform.localPosition=new Vector3(0,.39f,d/2+.003f); text.transform.localRotation=Quaternion.Euler(0,180,0);
            var tm=text.AddComponent<TextMesh>(); tm.text=s.Name.ToUpperInvariant(); tm.fontSize=48; tm.characterSize=.0035f;
            tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.color=new Color(1,.91f,.70f);
            if(type=="produce" || type=="market" || type=="bakery" || type=="cafe") {
                Box(p,new Vector3(0,.35f,d/2+.08f),new Vector3(w+.04f,.035f,.22f),Mat(type=="produce"?"478651":"bc7650"));
                for(int stripe=0;stripe<4;stripe++) Box(p,new Vector3((stripe-1.5f)*w/4,.371f,d/2+.08f),new Vector3(w/9,.012f,.22f),Mat("e5c998"));
            }
            if(type=="bakery") for(int loaf=0;loaf<4;loaf++) {
                Box(p,new Vector3((loaf-1.5f)*.16f,.065f,.39f),new Vector3(.14f,.10f,.13f),wood);
                Shape(p,PrimitiveType.Sphere,new Vector3((loaf-1.5f)*.16f,.13f,.39f),new Vector3(.13f,.065f,.085f),Mat("d9a252"));
            }
            if(type=="produce") for(int j=0;j<3;j++) {
                Box(p,new Vector3((j-1)*.27f,.08f,.38f),new Vector3(.23f,.13f,.15f),wood);
                for(int k=0;k<3;k++) Shape(p,PrimitiveType.Sphere,new Vector3((j-1)*.27f+(k-1)*.065f,.16f,.38f),
                    Vector3.one*.075f,Mat(new[]{"c74d38","d4af40","68a34b"}[j]));
            }
            if(type=="pharmacy") {
                Box(p,new Vector3(-w*.35f,.40f,d/2+.035f),new Vector3(.15f,.045f,.035f),Mat("b94b42"));
                Box(p,new Vector3(-w*.35f,.40f,d/2+.036f),new Vector3(.045f,.15f,.035f),Mat("b94b42"));
            }
            if(type=="cafe"||type=="restaurant") for(int j=0;j<2;j++) {
                float xx=(j-.5f)*.46f;
                Box(p,new Vector3(xx,.10f,.40f),new Vector3(.035f,.20f,.035f),wood);
                Box(p,new Vector3(xx,.21f,.40f),new Vector3(.19f,.035f,.16f),roof);
            }
            if(type=="hardware"||type=="supermarket") for(int j=0;j<3;j++)
                Box(p,new Vector3((j-1)*.27f,.09f,.37f),new Vector3(.22f,.15f,.14f),wood);
        }
        if(type=="villa") for(int j=0;j<3;j++)
            Box(p,new Vector3((j-1)*.28f,.09f,.46f),new Vector3(.24f,.15f,.035f),Mat("d5bd91"));
        if(type=="row") for(int j=0;j<2;j++)
            Box(p,new Vector3((j-.5f)*w/3,.04f+h/2,-.04f+d/2+.014f),new Vector3(.025f,h,.025f),roof);
        return root;
    }
}
