using System.Linq;
using Assets.Scripts.Controllers;
using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Briar {
    public sealed class CottageGuide : MonoBehaviour {
        private Text tips;
        private float refreshAt;
        private int lastSpeed=1;
        private Pony lastPony;
        private void Awake() {
            tips=GetComponent<Text>();
            tips.supportRichText=false;
            tips.resizeTextForBestFit=true;
            tips.resizeTextMinSize=12;
            tips.resizeTextMaxSize=21;
        }

        public void TogglePause() {
            var clock=TimeController.Instance;
            int current=clock.GetCurrentSpeed().GetIndex();
            if(current!=0) lastSpeed=current;
            clock.SetSpeed(current==0 ? lastSpeed : 0);
            refreshAt=0;
        }

        public void NextPony() {
            var family=HouseholdController.Instance;
            var members=family.Household?.ponies.Values.ToList();
            if(members==null || members.Count<2) return;
            family.SetSelectedPony(members[(members.IndexOf(family.selectedPony)+1)%members.Count]);
        }

        public void CenterView() {
            var pony=HouseholdController.Instance.selectedPony;
            if(!pony) return;
            var holder=CameraController.Instance.holder;
            var at=pony.transform.position;
            holder.position=new Vector3(at.x,holder.position.y,at.z);
        }

        void LateUpdate() {
            if(ModeController.Instance.CurrentMode!=HudPanel.Live) return;
            var focus=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if(Application.isFocused && !(focus && focus.GetComponent<InputField>())) {
                if(Input.GetKeyDown(KeyCode.P)) TogglePause();
                if(Input.GetKeyDown(KeyCode.Tab)) NextPony();
                if(Input.GetKeyDown(KeyCode.Home)) CenterView();
            }
            var pony=HouseholdController.Instance.selectedPony;
            if(!pony || (lastPony==pony && Time.unscaledTime<refreshAt)) return;
            lastPony=pony;
            refreshAt=Time.unscaledTime+.28f;
            var activity=pony.IsWalking ? "Walking" : pony.currentAction?.name;
            if(string.IsNullOrEmpty(activity)) activity="Free time";
            string caption=TimeController.Instance.IsPaused() ? "Paused" : activity;
            tips.text=pony.ponyName+"   /   "+caption+"\n"+Advice(pony)+
                "\n\nTab   Switch pony      Home   Find pony      P   Pause";
        }

        private static string Advice(Pony pony) {
            if(TimeController.Instance.IsPaused()) return "Press P to resume at your previous speed.";
            if(pony.queuedActions.Count!=0) return "Click a queued action to cancel it.";
            var needs=pony.needs;
            if(needs==null) return "Click the ground to walk.";
            bool Has(string type) => PropertyController.Property.propertyObjects.Values.Any(item=>item.Type==type);
            if(needs.Bladder<.25f) return Has("toilet") ? "Time for a bathroom break." : "Choose a toilet under Buy > Plumbing.";
            if(needs.Hunger<.33f) return Has("fridge") && Has("stove") ?
                "Try making pancakes at the fridge." : "Get a fridge and a range under Buy > Kitchen.";
            if(needs.Energy<.3f) return Has("singleBed") ? "Click a bed for a rest." : "Find a bed under Buy > Seating.";
            if(needs.Hygiene<.3f) return Has("bathtub") ? "A warm bath will help." : "Find a bathtub under Buy > Plumbing.";
            if(needs.Fun<.33f && Has("stereo")) return "Turn on the radio for a dance.";
            if(needs.Comfort<.33f && Has("chair")) return "Try sitting in a chair for a while.";
            return "Click the ground to walk or an object to choose an action.";
        }
    }
}
