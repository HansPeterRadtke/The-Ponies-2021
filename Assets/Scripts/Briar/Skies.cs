using System.Collections.Generic;
using Assets.Scripts.Controllers;
using Controllers.Playmode;
using Model.Property;
using UnityEngine;
using UnityEngine.Rendering;
using static Briar.Carve;

namespace Briar {
    public sealed class Skies : MonoBehaviour {
        // Four-day forecast. A preview is purely visual and cannot irrigate a crop or advance time.
        private static readonly int[] StartAt={820,505,-1,991};
        public static int FirstShower(int from,int to) {
            if(from<0 || to<from) return -1;
            int day=from/1440;
            for(int i=0;i<3;i++,day++) {
                int start=StartAt[day%4];
                if(start<0) continue;
                int at=day*1440+start;
                if(at>to) return -1;
                if(from<at+95) return Mathf.Max(at,from);
            }
            return -1;
        }
        public static bool Exposed(Vector2Int p) {
            var lot=PropertyController.Property;
            if(p.x<0 || p.y<0 || p.x>=lot.TerrainWidth || p.y>=lot.TerrainHeight) return true;
            if(lot.GetFloorTile(p.x,p.y) || lot.IsInsideRoom(p)) return false;
            if(lot.roofs!=null) foreach(var r in lot.roofs)
                if(p.x>=r.x1 && p.x<=r.x2 && p.y>=r.y1 && p.y<=r.y2) return false;
            return true;
        }

        public int Preview { get; private set; }
        public float Rain { get; private set; }
        public bool Wet {
            get {
                int t=(int)PropertyController.Property.GameTime;
                return FirstShower(t,t)>=0;
            }
        }
        public string Forecast {
            get {
                if(Preview==1) return "Rain preview";
                if(Preview==2) return "Sun preview";
                if(Wet) return "Showers";
                int t=(int)PropertyController.Property.GameTime;
                int next=FirstShower(t,t+1440);
                return next<0 || next-t>180 ? "Clear" : "Cloudy";
            }
        }
        public void Cycle() {
            Preview=(Preview+1)%3;
            var actor=HouseholdController.Instance.selectedPony;
            if(actor) actor.friends.Say(Preview==0?"Following the forecast.":"Weather preview only. Crops follow the clock.");
        }
        private struct Drop { public float x,z,seed,speed; }
        private readonly Drop[] drops=new Drop[990];
        private readonly List<Vector3> pos=new List<Vector3>(4300);
        private readonly List<Vector2> uv=new List<Vector2>(4300);
        private readonly List<Color> colors=new List<Color>(4300);
        private readonly List<int> tris=new List<int>(6500);
        private readonly Dictionary<Vector2Int,bool> open=new Dictionary<Vector2Int,bool>();
        private Mesh mesh;
        private Material paint;
        private float clock;
        private Camera lens;
        private static readonly System.Guid Spring=CottageKit.Key(CottageKit.Item.Spring);

        private void Start() {
            lens=Camera.main;
            var rng=new System.Random(35329);
            float Sample() => (float)rng.NextDouble();
            for(int i=0;i<drops.Length;i++) drops[i]=new Drop {x=Sample(),z=Sample(),seed=Sample(),speed=.69f+Sample()*.41f};
            var go=new GameObject("Briar weather",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            var view=go.GetComponent<MeshRenderer>();
            mesh=new Mesh {name="Rain, blossom and foam"};
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            paint=new Material(Resources.Load<Shader>("BriarAtmosphere"));
            view.sharedMaterial=paint;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            Rain=Wet?1:0;
        }
        private void Spot(Vector3 p,Vector3 r,Vector3 u,Color color) {
            int k=pos.Count;
            pos.Add(p-r-u);pos.Add(p-r+u);pos.Add(p+r+u);pos.Add(p+r-u);
            uv.Add(new Vector2(-1,-1));uv.Add(new Vector2(-1,1));
            uv.Add(new Vector2(1,1));uv.Add(new Vector2(1,-1));
            for(int i=0;i<4;i++) colors.Add(color);
            tris.Add(k);tris.Add(k+1);tris.Add(k+2);
            tris.Add(k+2);tris.Add(k+3);tris.Add(k);
        }
        private bool Clear(Vector3 p) {
            var tile=new Vector2Int(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.z));
            if(!open.TryGetValue(tile,out var value)) open[tile]=value=Exposed(tile);
            return value;
        }
        private void LateUpdate() {
            if(!lens) return;
            bool falling=Preview==0?Wet:Preview==1;
            Rain=Mathf.MoveTowards(Rain,falling?1:0,Time.unscaledDeltaTime*.88f);
            Shader.SetGlobalFloat("_BriarRain",Rain);
            clock+=Mathf.Min(Time.deltaTime,Time.unscaledDeltaTime*1.6f);
            float day=DayCycleController.Instance.Daylight;
            var center=CameraController.Instance.holder.position;
            float radius=Mathf.Clamp(lens.orthographicSize*2.35f,6,36);
            var right=lens.transform.right;
            var up=lens.transform.up;
            pos.Clear(); colors.Clear(); uv.Clear(); tris.Clear(); open.Clear();
            float t=clock;
            int count=Rain>0?drops.Length:85;
            for(int i=0;i<count;i++) {
                var d=drops[i];
                float x=center.x+Mathf.Repeat(d.x*2*radius-center.x,2*radius)-radius;
                float z=center.z+Mathf.Repeat(d.z*2*radius-center.z,2*radius)-radius;
                if(i<85) {
                    float f=Mathf.Repeat(t*.13f*d.speed+d.seed,1);
                    var p=V(x+f*2.2f+.31f*Mathf.Sin(12*f+i),3.7f*(1-f),z+Mathf.Cos(f*9+i)*.44f);
                    if(!Clear(p)) continue;
                    float a=Mathf.Sin(f*Mathf.PI)*(1-Rain)*day*.97f;
                    Color petal=i%3==0?new Color(1,.54f,.56f,.85f):new Color(1,.94f,.7f,.78f);
                    Spot(p,right*.068f+up*(.027f*Mathf.Sin(18*f)),up*(.044f+.026f*Mathf.Sin(41*f+i)),petal*a);
                } else {
                    float f=Mathf.Repeat(t*1.97f*d.speed+d.seed,1);
                    var p=V(x-.67f*(1-f),5.2f*(1-f),z);
                    if(!Clear(p)) continue;
                    float a=Rain*(.64f+.31f*day);
                    if(f<.95f) Spot(p,right*.019f,V(-.051f,.365f,0),new Color(.27f,.4f,.56f,.21f)*(a*Mathf.Min(1,9*f)));
                    else Spot(V(x,.04f,z),right*.11f,up*.036f,new Color(.49f,.65f,.7f,.16f)*a);
                }
            }
            foreach(var item in PropertyController.Property.propertyObjects.Values) {
                if(!item || item.preset.guid!=Spring || !item.Model.gameObject.activeInHierarchy) continue;
                for(int i=0;i<18;i++) {
                    float f=Mathf.Repeat(t*1.46f+i*.273f,1);
                    var q=item.Model.rotation*Quaternion.Euler(0,60*(i%6),0);
                    var p=item.Model.position+q*V(0,.935f+.64f*f-.968f*f*f,.33f*f);
                    Spot(p,right*.044f,up*.058f,new Color(.83f,.93f,.99f,.49f)*(.52f+.48f*day));
                }
            }
            mesh.Clear();
            if(pos.Count==0) return;
            mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        }
        private void OnDestroy() {
            if(paint) Destroy(paint);
            if(mesh) Destroy(mesh);
            Shader.SetGlobalFloat("_BriarRain",0);
        }
    }
}
