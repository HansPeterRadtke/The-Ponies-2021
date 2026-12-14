using Controllers.Playmode;
using UnityEngine;
using System.Linq;
using Model.Actions;
using UnityEngine.UI;
using static Briar.SkillsDesk;

namespace Briar {
    public sealed partial class HearthHud {
        private RectTransform fair,orders,kitchen;
        private Text marketTitle,stock,bio,career,requirement,noticeLine,receipt,menu;
        private RawImage merchant;
        private readonly Button[] stalls=new Button[3];
        private readonly Button[] trade=new Button[5];
        private Button automatic,pick,cook,serve,share,destination,returnHome;
        private MarketStreet street;
        private int shopIndex;
        private RectTransform speech;
        private Text speechText;
        private int speaker;
        private float until;
        private bool storedView;
        private Quaternion viewRotation;
        private Vector3 viewPosition;
        private float viewSize;
        public bool AtMarket => fair && fair.gameObject.activeSelf;
        private bool Cooking => AtMarket && kitchen.gameObject.activeSelf;
        private void MakeMarket() {
            street=GetComponent<MarketStreet>();
            if(!street) return;
            var caption=Paper(canvas,"Merchant reply",0,0,382,78,Deep);
            speech=caption.rectTransform;
            Anchored(speech,new Vector2(.5f,.5f));
            speechText=T(speech,"",12,5,358,68,19,Cream,false,TextAnchor.MiddleCenter);
            speech.gameObject.SetActive(false);
            var frame=Paper(canvas,"Lantern Market",0,0,554,675,Gold);
            frame.raycastTarget=true;
            fair=frame.rectTransform;
            Anchored(fair,Vector2.one);
            fair.anchoredPosition=new Vector2(-14,-78);
            Paper(fair,"Kiosk",2,2,550,671,Deep);
            marketTitle=T(fair,"",19,12,463,41,28,Cream);
            B(fair,"Leave market","X",492,13,44,43,()=>CloseMarket(true));
            for(int i=0;i<3;i++) {
                int n=i;
                stalls[i]=B(fair,"Stall "+n," ",17+i*175,70,169,46,()=>Page(n,Cooking));
            }
            orders=Box(fair,"Market services",0,122,554,478);
            kitchen=Box(fair,"Recipe book",0,122,554,478);
            Paper(orders,"Merchant card",17,8,518,110,Ink);
            merchant=Picture(orders,22,10,106);
            bio=T(orders,"",140,14,386,41,24,Gold);
            receipt=T(orders,"",141,54,383,54,18,Dim,false);
            void Control(Errand kind,int x,int y,int width) {
                trade[(int)kind]=B(orders,"Market "+kind," ",x,y,width,46,()=>Market.Queue(Actor,shopIndex,kind));
            }
            Control(Errand.Chat,17,128,518);
            Control(Errand.Shop,17,181,256);
            Control(Errand.Learn,279,181,256);
            Control(Errand.Deliver,17,234,518);
            Paper(orders,"Work record",17,293,518,119,Ink);
            career=T(orders,"",29,298,497,34,22,Cream);
            requirement=T(orders,"",29,335,492,31,18,Dim,false);
            noticeLine=T(orders,"",29,366,492,37,18,Mint);
            Control(Errand.Shift,17,421,314);
            automatic=B(orders,"Schedule shift"," ",338,421,197,46,()=>{
                var file=Actor.life.Market;
                file.autoStall=file.autoStall==shopIndex+1?0:shopIndex+1;
                Actor.friends.Say(file.autoStall==0?"Shift schedule off":"Full free will   /   09:00 to 18:00 when needs allow");
            });
            Paper(kitchen,"Contents",17,8,518,150,Ink);
            stock=T(kitchen,"",30,14,494,55,26,Gold);
            menu=T(kitchen,"",30,68,493,80,20,Cream,false);
            pick=B(kitchen,"Pack from garden"," ",17,174,518,48,()=>Kitchen.Pack(Actor,shopIndex));
            cook=B(kitchen,"Cook batch"," ",17,230,518,48,()=>Kitchen.Prepare(Actor,shopIndex));
            serve=B(kitchen,"Eat serving"," ",17,286,252,48,()=>Kitchen.Serve(Actor,shopIndex));
            share=B(kitchen,"Share meal"," ",277,286,258,48,()=>Kitchen.Invite(Actor,shopIndex));
            T(kitchen,"Pick a ripe crop or buy ingredients at the market. Each batch makes two servings. Share them with a free housemate or take one to a shopkeeper for lunch.",21,347,514,110,19,Dim,false);
            destination=B(fair,"Switch destination"," ",17,603,328,52,()=>Page(shopIndex,!Cooking));
            returnHome=B(fair,"Home view","Home view",352,603,183,52,()=>{if(Cooking || Market.WalkHome(Actor)) CloseMarket(true);});
            fair.gameObject.SetActive(false);
        }
        public void VisitMarket() {
            if(AtMarket && !Cooking) CloseMarket(true);
            else Page(shopIndex,false);
        }
        public void OpenKitchen() {
            if(Cooking) CloseMarket(true);
            else Page(shopIndex,true);
        }
        private void Page(int n,bool food) {
            if(!fair || !Actor || Photo || ModeController.Instance.CurrentMode!=HudPanel.Live) return;
            Following=false;
            CloseBook();
            desk.Close();
            shopIndex=n;
            fair.gameObject.SetActive(true);
            fair.SetAsLastSibling();
            kitchen.gameObject.SetActive(food);
            orders.gameObject.SetActive(!food);
            if(food) RestoreView();
            else if(!storedView) FrameStreet();
            Refresh();
        }
        private void FrameStreet() {
            var cam=Camera.main;
            if(!cam) return;
            var holder=CameraController.Instance.holder;
            if(!storedView) {
                viewPosition=holder.position;
                viewRotation=holder.rotation;
                viewSize=cam.orthographicSize;
                storedView=true;
            }
            float yaw=Vector3.SignedAngle(Vector3.forward,Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up),Vector3.up);
            holder.Rotate(0,Mathf.DeltaAngle(yaw,166),0,Space.World);
            cam.orthographicSize=Mathf.Max(4.9f,9.24f/cam.aspect);
            holder.position=new Vector3(Market.Centre(0)+.5f,holder.position.y,0);
            var focus=new Vector3(Market.Centre(0)+.5f,1.17f,-.79f);
            var view=cam.WorldToViewportPoint(focus);
            var offset=cam.transform.right*((view.x-.34f)*cam.aspect*2*cam.orthographicSize);
            var forward=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            float depth=(view.y-.555f)*2*cam.orthographicSize/Vector3.Dot(forward,cam.transform.up);
            holder.position+=offset+forward*depth;
            WallVisibilityController.Instance.UpdateWallVisibility();
        }
        private void RestoreView() {
            if(!storedView) return;
            storedView=false;
            var holder=CameraController.Instance.holder;
            holder.position=viewPosition;
            holder.rotation=viewRotation;
            if(Camera.main) Camera.main.orthographicSize=viewSize;
            WallVisibilityController.Instance.UpdateWallVisibility();
        }
        internal void CloseMarket(bool restore) {
            if(fair) fair.gameObject.SetActive(false);
            if(restore) RestoreView();
        }
        private void MarketInput() {
            if(!fair) return;
            if(Input.GetKeyDown(KeyCode.N)) VisitMarket();
            if(Input.GetKeyDown(KeyCode.U)) OpenKitchen();
            if(Input.GetKeyDown(KeyCode.Escape)) CloseMarket(true);
        }
        // Project the head and the counter separately. No camera-facing restriction and
        // no CheckPointerOverGameObject here, since it includes the terrain raycaster.
        public int VendorAt(Ray ray,float obstruction) {
            if(!fair || Photo || !street) return -1;
            for(int pass=0;pass<2;pass++) {
                float best=obstruction;
                int index=-1;
                for(int n=0;n<3;n++) {
                    var keeper=street.Host(n);
                    if(!keeper) continue;
                    var centre=keeper.transform.position;
                    Bounds bounds=pass==0 ? new Bounds(centre+Vector3.up*.99f+keeper.transform.forward*.31f,
                        new Vector3(1.05f,1.71f,1.57f)) :
                        new Bounds(new Vector3(centre.x,1.25f,-1.34f),new Vector3(3.55f,2.52f,2.48f));
                    if(bounds.IntersectRay(ray,out float distance) && distance<best) {
                        best=distance;
                        index=n;
                    }
                }
                if(index>=0) return index;
            }
            return -1;
        }
        public bool OfferVendor(int n,Vector2 pixel) {
            if(!street || n<0 || n>=3 || !Actor || Photo || ModeController.Instance.CurrentMode!=HudPanel.Live)
                return false;
            var tile=PropertyController.Property.GetTerrainTile(Market.Centre(n),0);
            var choices=tile.GetActions(Actor,false).OfType<Market.Visit>().Cast<PonyAction>().ToArray();
            if(choices.Length==0) return false;
            // Direct interaction stays at the clicked position. Only N frames the street.
            Following=false;
            if(AtMarket && !Cooking) {shopIndex=n;Refresh();}
            HouseholdController.Instance.ShowChoices(choices,pixel);
            return true;
        }
        internal void Reply(int n,string words) {
            if(!speech || Photo) return;
            speaker=n;
            until=Time.unscaledTime+4.4f;
            speechText.text=Market.Hosts[n]+"     /     "+words;
            speech.gameObject.SetActive(true);
        }
        private void MarketLayout() {
            if(speech && speech.gameObject.activeSelf) {
                var point=Camera.main.WorldToViewportPoint(street.Host(speaker).transform.position+Vector3.up*2.08f);
                if(Photo || Time.unscaledTime>=until || point.z<0 || point.x<0 || point.x>1 || point.y<0 || point.y>1)
                    speech.gameObject.SetActive(false);
                else {
                    var area=canvas.rect.size;
                    float right=area.x-198-(AtMarket?554*journal.localScale.x+16:0);
                    var anchor=Vector2.Scale(area,new Vector2(point.x,point.y));
                    speech.anchoredPosition=new Vector2(Mathf.Clamp(anchor.x,198,right),
                        Mathf.Clamp(anchor.y+49,287,area.y-113))-area*.5f;
                }
            }
            if(!AtMarket) return;
            fair.localScale=journal.localScale;
        }
        private void RefreshMarket() {
            if(!AtMarket) return;
            var p=Actor;
            int n=shopIndex;
            var file=p.life.Market;
            var s=file[n];
            bool food=Cooking;
            marketTitle.text=(food?"Kitchen":"Lantern Market")+"   /   "+p.ponyName;
            for(int i=0;i<3;i++)
                Set(stalls[i],food?Kitchen.Foods[i]+"   "+file[i].ingredients:Market.Shops[i],i==n?Gold:Tile,i==n?Deep:Cream);
            Set(destination,food?"Visit "+Market.Shops[n]+"   /   N":"Open kitchen   /   U",Mint,Deep);
            Set(returnHome,food?"Close":"Walk home",Tile,Cream);
            if(food) {
                stock.text=Kitchen.Dishes[n]+"     /     "+s.portions+" servings";
                menu.text="1 x "+Kitchen.Foods[n]+"   /   "+(20-p.skills.Level(Skill.Cooking))+" minutes at a range\n"+
                    "Fills hunger and boosts "+(n==0?"fun":n==1?"comfort":"energy")+".";
                Set(pick,"Pack ripe "+Kitchen.Foods[n]+" from the garden",Tile,Cream,s.ingredients<12);
                Set(cook,s.ingredients==0?"You need "+Kitchen.Foods[n]:s.portions>22?"Basket full":"Cook "+Kitchen.Dishes[n]+"   /   2 servings",Gold,Deep,s.ingredients>0 && s.portions<=22);
                Set(serve,"Eat one",Select,Cream,s.portions>0);
                Set(share,"Share two",Select,Cream,s.portions>=2);
                return;
            }
            if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                merchant.texture=street.Host(n).Portrait();
            bio.text=Market.Hosts[n]+"     /     "+(s.affinity>=55?"Close friend":s.affinity>=25?"Friend":"Neighbour")+"   "+s.affinity;
            receipt.text=s.affinity>=55?"Friend prices and $20 extra for lunch.":s.affinity>=25?"Friend prices. Reach 55 for a lunch bonus.":"Reach 25 friendship for lower prices.";
            var subject=Market.Subjects[n];
            career.text=Market.Grades[s.rank]+" "+Market.Jobs[n]+"    /    "+subject+" "+p.skills.Level(subject);
            requirement.text=Market.Next(p,n);
            noticeLine.text="50 min    /    One shift a day    /    Earned $"+file.pay;
            void UpdateOffer(Errand kind,string label,bool gold=false) {
                string reason=Market.Block(p,n,kind);
                Set(trade[(int)kind],reason??label,gold?Gold:Tile,gold?Deep:Cream,reason==null);
            }
            UpdateOffer(Errand.Chat,"Chat with "+Market.Hosts[n]+"   /   "+Market.Talks[n]);
            UpdateOffer(Errand.Shop,"Buy "+Kitchen.Foods[n]+"   $"+Market.Cost(p,n));
            UpdateOffer(Errand.Learn,Market.Crafts[n]+"   20m");
            UpdateOffer(Errand.Deliver,"Deliver "+Kitchen.Dishes[n]+"   +$"+Market.Payout(p,n));
            UpdateOffer(Errand.Shift,"Work shift   +$"+Market.Wage(p,n),true);
            bool on=file.autoStall==n+1;
            Set(automatic,on?"Auto shift on":file.autoStall==0?"Auto shift off":"Switch auto job",on?Mint:Tile,on?Deep:Cream);
        }
    }
}
