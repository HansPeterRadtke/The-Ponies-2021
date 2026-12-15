using System.Collections.Generic;
using Assets.Scripts.Controllers;
using Model.Property;
using UnityEngine;
using UnityEngine.Rendering;
using static Briar.Carve;
using Item = Briar.CottageKit.Item;

namespace Briar {
    // One dynamic batch for grounding furniture and hooves and scattering light in the air.
    public sealed class Atmosphere : MonoBehaviour {
        private Mesh mesh;
        private Material paint;
        private readonly List<Vector3> pos=new List<Vector3>();
        private readonly List<Color> colors=new List<Color>();
        private readonly List<Vector2> uv=new List<Vector2>();
        private readonly List<int> indices=new List<int>();
        private static readonly System.Guid Tall=CottageKit.Key(Item.Lamp);
        private static readonly System.Guid ClassicTall=CottageKit.Key(Item.ClassicLamp), Bottle=CottageKit.Key(Item.BottleLamp);
        private static readonly System.Guid Lantern=CottageKit.Key(Item.Lantern);
        private static readonly System.Guid Hearth=CottageKit.Key(Item.Hearth);
        private float clock;
        private Transform lens;

        private void Start() {
            var surface=new GameObject("Contact and glow",typeof(MeshFilter),typeof(MeshRenderer));
            surface.transform.SetParent(transform,false);
            var view=surface.GetComponent<MeshRenderer>();
            mesh=new Mesh {name="Orchard lighting",indexFormat=IndexFormat.UInt32};
            mesh.MarkDynamic();
            surface.GetComponent<MeshFilter>().sharedMesh=mesh;
            paint=new Material(Resources.Load<Shader>("BriarAtmosphere"));
            view.sharedMaterial=paint;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.lightProbeUsage=LightProbeUsage.Off;
            lens=Camera.main.transform;
        }

        private void OnDestroy() {
            if(paint) Destroy(paint);
            if(mesh) Destroy(mesh);
        }

        private void Spot(Vector3 p,Vector3 x,Vector3 y,Color ink) {
            int k=pos.Count;
            pos.Add(p-x-y); pos.Add(p-x+y); pos.Add(p+x+y); pos.Add(p+x-y);
            uv.Add(new Vector2(-1,-1)); uv.Add(new Vector2(-1,1));
            uv.Add(new Vector2(1,1)); uv.Add(new Vector2(1,-1));
            for(int i=0;i<4;i++) colors.Add(ink);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k+2); indices.Add(k+3); indices.Add(k);
        }

        private void Shade(Vector3 p,Vector3 x,Vector3 z,float weight) {
            Spot(V(p.x,.012f,p.z),x,z,new Color(.048f*weight,.019f*weight,.081f*weight,weight));
        }

        private void Glow(Vector3 p,float size,float intensity) {
            var amber=new Color(1,.55f,.15f,0)*intensity;
            Spot(p,lens.right*size,lens.up*size,amber);
        }

        private void LateUpdate() {
            if(!lens) return;
            clock+=Time.deltaTime;
            var lot=PropertyController.Property;
            float dark=1-DayCycleController.Instance.Daylight;
            pos.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            foreach(var o in lot.propertyObjects.Values) {
                if(!o || !o.preset.BuiltIn || (o.IsChild && o.Type!="lamp") || o.Type=="door" || o.Type=="window" ||
                    o.Type=="puddle") continue;
                var m=o.Model;
                if(!m.gameObject.activeInHierarchy) continue;
                var at=m.position;
                var span=o.preset.GetTileSize();
                float size=o.preset.category==ObjectCategory.Gardening?.92f:.72f;
                if(!o.IsChild)Shade(at,m.right*(size*span.x),m.forward*(size*span.y),.4f);
                var id=o.preset.guid;
                if(id==Tall || id==ClassicTall || id==Bottle || id==Lantern) {
                    var p=m.TransformPoint(V(0,id==ClassicTall?1.87f:id==Bottle?.51f:id==Tall?1.57f:.95f,0));
                    Glow(p,1.28f,.05f+dark*.23f);
                    Glow(p-lens.forward*.22f,.52f,.044f+dark*.165f);
                } else if(id==Hearth) {
                    var p=at+Vector3.up*.39f+m.forward*.32f;
                    Glow(p,.92f,.22f+dark*.18f+.036f*Mathf.Sin(10.3f*clock));
                    for(int i=0;i<5;i++) {
                        float t=Mathf.Repeat(clock*.61f+i*.21f,1);
                        var ember=p+m.right*(.168f*Mathf.Sin(t*4.6f+7*i))+Vector3.up*(t*.52f);
                        Glow(ember,.062f,(1-t)*.94f);
                    }
                }
            }
            foreach(var pony in lot.ponies.Values) {
                if(!pony) continue;
                var m=pony.model;
                Shade(m.position,m.right*.56f,m.forward*.92f,.43f);
                if(pony.TryGetComponent<MeadowPony>(out var rig)) {
                    for(int i=0;i<4;i++) {
                        var foot=rig.Hoof(i);
                        if(foot.y<.22f) Shade(foot,Vector3.right*.202f,Vector3.forward*.209f,
                            .57f*Mathf.Clamp01(1-(foot.y-.125f)*9));
                    }
                }
            }
            mesh.Clear();
            if(pos.Count==0) return;
            mesh.SetVertices(pos);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
        }
    }
}
