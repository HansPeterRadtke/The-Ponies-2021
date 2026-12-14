using System.Linq;
using Controllers.Playmode;
using UnityEngine;
using UnityEngine.UI;
using static Briar.SkillsDesk;

namespace Briar {
    public sealed partial class HearthHud {
        private RectTransform routine;
        private Button planNight,bedChoice,careForFish,feed,teeth;
        private Text sleepAt,wakeAt;
        private static string Hour(int h) => h.ToString("00")+":00";
        internal void OpenWardrobe() { if(journal && !Photo) Show(1); }
        private void MakeRoutine() {
            routine=Box(journal,"Daily routine",0,190,572,475);
            T(routine,"Sleep schedule",22,0,254,45,24,Gold);
            planNight=B(routine,"Schedule sleep"," ",282,0,267,44,()=>Actor.life.Routine=!Actor.life.Routine);
            void Step(bool night,int delta) {
                var life=Actor.life;
                if(night) life.Bedtime=20+(life.Bedtime-20+delta+4)%4;
                else life.Wakeup=5+(life.Wakeup-5+delta+5)%5;
            }
            Text Clock(int x,bool night) {
                string key=night?"Bedtime":"Wake";
                B(routine,key+" back","<",x,55,47,45,()=>Step(night,-1));
                B(routine,key+" next",">",x+211,55,47,45,()=>Step(night,1));
                return T(routine,"",x+50,55,158,45,20,Cream,true,TextAnchor.MiddleCenter);
            }
            sleepAt=Clock(21,true);
            wakeAt=Clock(291,false);
            bedChoice=B(routine,"Cycle bed"," ",21,109,365,45,()=>AtHome.CycleBed(Actor));
            B(routine,"View bed","View bed",394,109,155,45,()=>{
                var bed=AtHome.Bed(Actor);
                if(!bed) bed=PropertyController.Property.propertyObjects.Values.FirstOrDefault(b=>b && b.Type=="singleBed");
                if(!bed) {Actor.friends.Say("Add a bed in Buy > Seating.");return;}
                Following=false;
                var holder=CameraController.Instance.holder;
                holder.position=new Vector3(bed.Model.position.x+1,holder.position.y,bed.Model.position.z);
                if(Camera.main) Camera.main.orthographicSize=4.75f;
                CloseBook();
            });
            B(routine,"Sleep now","Sleep now",21,163,258,45,()=>AtHome.Queue(Actor,"singleBedSleep"));
            B(routine,"Short nap","Nap   30 min",291,163,258,45,()=>AtHome.Queue(Actor,AtHome.Nap));
            T(routine,"With full free will, a pony follows these hours and brushes after waking. Urgent needs can wake a sleeper.",23,211,526,67,18,Dim,false);
            T(routine,"Around the house",22,279,503,34,22,Gold);
            teeth=B(routine,"Brush teeth"," ",21,321,258,45,()=>AtHome.Queue(Actor,AtHome.Brush));
            B(routine,"Quick wash","Wash up",291,321,258,45,()=>AtHome.Queue(Actor,AtHome.Wash));
            feed=B(routine,"Feed aquarium"," ",21,376,258,45,()=>AtHome.Queue(Actor,AtHome.Feed));
            careForFish=B(routine,"Auto feed"," ",291,376,258,45,()=>Actor.life.FeedFish=!Actor.life.FeedFish);
            T(routine,"T   Routine       J   Wishes       Ctrl+S   Save",22,433,520,30,17,Mint);
        }
        private void RefreshRoutine() {
            var life=Actor.life;
            Set(planNight,life.Routine?"Schedule on":"Schedule off",life.Routine?Gold:Tile,life.Routine?Deep:Cream);
            sleepAt.text="Sleep   "+Hour(life.Bedtime);
            wakeAt.text="Wake   "+Hour(life.Wakeup);
            var bed=AtHome.Bed(Actor);
            Set(bedChoice,bed?"Prefer "+bed.preset.name+"   /   #"+bed.id+"   >":"Any free bed   >",Tile,Cream);
            Set(teeth,life.Brushed==AtHome.Day?"Brushed today":"Brush teeth",Tile,Cream,life.Brushed!=AtHome.Day);
            Set(careForFish,life.FeedFish?"Auto feed on":"Auto feed off",life.FeedFish?Mint:Tile,life.FeedFish?Deep:Cream);
            bool fed=false,hungry=false;
            foreach(var o in PropertyController.Property.propertyObjects.Values) if(o && o.Type=="briarFish") {
                if(o.data.GetInt("fedDay",0)==AtHome.Day) fed=true;
                else hungry=true;
            }
            Set(feed,hungry?"Feed fish":fed?"Fed today":"Buy an aquarium",Tile,Cream,hungry);
        }
    }
}
