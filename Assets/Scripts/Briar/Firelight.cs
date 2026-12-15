using System.Collections.Generic;
using Assets.Scripts.Controllers;
using Controllers.Playmode;
using Model.Property;
using UnityEngine;
using UnityEngine.Rendering;
using static Briar.Carve;
using Item = Briar.CottageKit.Item;

namespace Briar {
    // Limit local lights to the nearest visible fittings even on heavily decorated lots.
    public sealed class Firelight : MonoBehaviour {
        private const int Limit=8;
        private static readonly System.Guid Moon=CottageKit.Key(Item.NightLight);
        private static readonly System.Guid Tall=CottageKit.Key(Item.Lamp);
        private static readonly System.Guid ClassicTall=CottageKit.Key(Item.ClassicLamp), Bottle=CottageKit.Key(Item.BottleLamp);
        private static readonly System.Guid Lantern=CottageKit.Key(Item.Lantern);
        private static readonly System.Guid Hearth=CottageKit.Key(Item.Hearth);
        private readonly Light[] bulbs=new Light[Limit];
        private readonly List<PropertyObject> emitters=new List<PropertyObject>();
        private readonly Transform[] sparks=new Transform[25];
        private float refresh;
        private Vector3 center;
        private float clock;
        public int ActiveLights { get; private set; }

        void Start() {
            for(int i=0;i<Limit;i++) {
                var point=new GameObject("Local glow").AddComponent<Light>();
                point.transform.SetParent(transform,false);
                point.type=LightType.Point;
                point.shadows=LightShadows.None;
                point.renderMode=LightRenderMode.ForcePixel;
                point.cullingMask=~LayerMask.GetMask("Preview","UI");
                point.enabled=false;
                bulbs[i]=point;
            }
            for(int i=0;i<sparks.Length;i++) {
                var mote=Part(transform,"Meadow firefly",Vector3.zero,b=>
                    b.Oval(0x1fff799,Vector3.zero,V(.025f,.025f,.025f),sides:8));
                var renderer=mote.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                mote.gameObject.SetActive(false);
                sparks[i]=mote;
            }
        }

        void LateUpdate() {
            var cycle=DayCycleController.Instance;
            if(!cycle) return;
            clock+=Time.deltaTime;
            var lot=PropertyController.Property;
            var focus=CameraController.Instance.holder.position;
            if(Time.unscaledTime>=refresh || (focus-center).sqrMagnitude>4f) {
                center=focus;
                refresh=Time.unscaledTime+.32f;
                emitters.Clear();
                foreach(var obj in lot.propertyObjects.Values) {
                    if(!obj || !obj.preset.BuiltIn) continue;
                    var id=obj.preset.guid;
                    if(id==Tall || id==ClassicTall || id==Bottle || id==Moon || id==Lantern || id==Hearth) emitters.Add(obj);
                }
                emitters.Sort((a,b)=>(a.transform.position-center).sqrMagnitude.CompareTo(
                    (b.transform.position-center).sqrMagnitude));
            }
            float dark=1-cycle.Daylight;
            ActiveLights=0;
            for(int i=0;i<bulbs.Length;i++) {
                var light=bulbs[i];
                var prop=i<emitters.Count ? emitters[i] : null;
                if(!prop || !prop.Model.gameObject.activeInHierarchy) { light.enabled=false; continue; }
                bool fire=prop.preset.guid==Hearth;
                bool tall=prop.preset.guid==Tall || prop.preset.guid==ClassicTall;
                var origin=prop.Model.TransformPoint(fire ? V(0,.61f,.54f) : V(0,prop.preset.guid==ClassicTall?1.85f:prop.preset.guid==Bottle?.51f:tall?1.43f:.97f,0));
                float intensity=fire ? .82f+dark*.78f+.08f*Mathf.Sin(10.3f*clock)+.09f*Mathf.Sin(17*clock) :
                    Mathf.SmoothStep(0,1.47f,dark*1.5f);
                light.enabled=intensity>.025f;
                if(!light.enabled) continue;
                ActiveLights++;
                light.transform.position=origin;
                light.range=fire?5.4f:tall?7.3f:4.9f;
                light.color=fire?new Color(1,.37f,.105f):new Color(1,.69f,.32f);
                light.intensity=intensity;
            }
            for(int i=0;i<sparks.Length;i++) {
                var mote=sparks[i];
                float phase=2.39996f*i;
                float r=4.8f+i%8*.56f;
                float x=center.x+Mathf.Cos(phase)*r+Mathf.Sin(clock*.65f+i)*.76f;
                float z=center.z+Mathf.Sin(phase)*r+Mathf.Cos(clock*.51f+i)*.67f;
                float pulse=Mathf.Max(0,Mathf.Sin(phase+clock*(.65f+i%3*.17f)));
                bool show=dark>.36f && pulse>.04f && (x<0 || z<0 || x>=lot.TerrainWidth || z>=lot.TerrainHeight ||
                    !lot.GetFloorTile((int)x,(int)z));
                if(mote.gameObject.activeSelf!=show) mote.gameObject.SetActive(show);
                if(!show) continue;
                mote.localPosition=V(x,.62f+.37f*Mathf.Sin(phase+clock*1.03f),z);
                mote.localScale=Vector3.one*(dark*pulse);
            }
        }
    }
}
