using Assets.Scripts.Controllers;
using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Briar {
    public sealed class SkillsDesk : MonoBehaviour {
        private static readonly Color32 Ink=new Color32(19,53,60,255), Deep=new Color32(11,39,47,255),
            Panel=new Color32(33,74,78,255), Light=new Color32(255,244,218,255), Dim=new Color32(189,220,210,255),
            Accent=new Color32(255,201,105,255), Jade=new Color32(116,224,184,255), Active=new Color32(49,101,102,255);
        private const int Width=562, Height=696;
        private Font face;
        private Button open,primary,secondary,schedule;
        private RectTransform root;
        private Text title,summary,detail,note,hint,status;
        private RawImage portrait;
        private RectTransform meter;
        private Image badge,fill;
        private Text readout;
        private Lessons.Lesson measured;
        private int lastMinute=-1;
        private readonly Button[] tabs=new Button[3],rows=new Button[Academy.Count],answers=new Button[3];
        private readonly Image[] bars=new Image[Academy.Count];
        private readonly Text[] levels=new Text[Academy.Count],score=new Text[Academy.Count];
        private int page;
        private float refresh;
        private Pony shown;
        private Pony Actor => HouseholdController.Instance.selectedPony;
        public bool IsOpen => root && root.gameObject.activeSelf;

        internal static RectTransform Box(Transform parent,string name,float x,float y,float w,float h) {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y);
            r.sizeDelta=new Vector2(w,h);
            return r;
        }

        internal static Image Paper(Transform parent,string name,float x,float y,float w,float h,Color color) {
            var img=Box(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            img.color=color;
            img.raycastTarget=false;
            OrchardUI.Round(img);
            return img;
        }

        internal Text Label(Transform parent,string caption,float x,float y,float w,float h,int size,Color color,
            bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft) {
            var text=Box(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            text.font=face;
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.supportRichText=false;
            text.raycastTarget=false;
            text.alignment=anchor;
            text.color=color;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=12;
            text.resizeTextMaxSize=text.fontSize=size;
            text.text=caption;
            return text;
        }

        internal Button Action(Transform parent,string name,string caption,float x,float y,float w,float h,
            UnityEngine.Events.UnityAction click) {
            var surface=Paper(parent,name,x,y,w,h,Color.white);
            var b=surface.gameObject.AddComponent<Button>();
            surface.raycastTarget=true;
            b.targetGraphic=surface;
            b.navigation=new Navigation {mode=Navigation.Mode.None};
            b.onClick.AddListener(click);
            if(caption!=null) Label(b.transform,caption,4,0,w-8,h,20,Light,true,TextAnchor.MiddleCenter);
            Tint(b,Panel);
            return b;
        }

        internal static void Tint(Button button,Color color) {
            var colors=button.colors;
            colors.normalColor=colors.selectedColor=color;
            colors.highlightedColor=Color.Lerp(color,Color.white,.14f);
            colors.pressedColor=Color.Lerp(color,Deep,.2f);
            colors.disabledColor=Panel;
            colors.fadeDuration=.07f;
            button.colors=colors;
        }

        internal static void Set(Button b,string caption,Color background,Color foreground,bool enabled=true) {
            var label=b.GetComponentInChildren<Text>(true);
            label.text=caption;
            label.color=enabled?foreground:Dim;
            Tint(b,background);
            b.interactable=enabled;
        }

        internal void Initialize(Button launcher) {
            open=launcher;
            face=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            meter=Paper(open.transform.parent,"Lesson meter",0,0,208,48,Deep).rectTransform;
            meter.pivot=new Vector2(.5f,0);
            badge=Paper(meter,"Subject",7,6,36,36,Color.white);
            badge.type=Image.Type.Simple;
            readout=Label(meter,"",49,3,150,26,17,Light,true);
            Paper(meter,"Track",49,32,146,7,Panel);
            fill=Paper(meter,"XP",49,32,0,7,Jade);
            meter.gameObject.SetActive(false);
            var border=Paper(open.transform.parent,"Skills journal",0,0,Width,Height,new Color32(230,189,111,255));
            border.raycastTarget=true;
            root=border.rectTransform;
            root.anchorMin=root.anchorMax=root.pivot=Vector2.one;
            root.anchoredPosition=new Vector2(-14,-72);
            Paper(root,"Ink",2,2,Width-4,Height-4,Ink);
            Paper(root,"Portrait frame",19,15,62,62,Active);
            portrait=Box(root,"Student",21,16,58,58).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget=false;
            title=Label(root,"",94,12,395,35,28,Light,true);
            summary=Label(root,"",95,47,413,26,18,Dim);
            Action(root,"Close journal","X",500,20,42,42,Close);
            string[] headings={"Skills","School","Work"};
            for(int i=0;i<tabs.Length;i++) {
                int k=i;
                tabs[i]=Action(root,"Tab "+headings[i],headings[i],18+178*i,90,170,42,()=>{ page=k; Refresh(); });
            }
            for(int i=0;i<Academy.Count;i++) {
                int k=i;
                var row=Action(root,"Course "+Academy.Titles[i],null,18,144+i*51,526,46,()=>{
                    Actor.skills.Focus=(Skill)k;
                    Refresh();
                });
                rows[i]=row;
                var symbol=Paper(row.transform,"Badge",7,4,38,38,Color.white);
                symbol.sprite=CourseArt.Icon(i);
                symbol.type=Image.Type.Simple;
                Label(row.transform,Academy.Titles[i],55,0,138,46,20,Light,true);
                levels[i]=Label(row.transform,"",194,0,64,46,18,CourseArt.Tints[i],true);
                Paper(row.transform,"Track",263,17,137,12,Deep);
                bars[i]=Paper(row.transform,"Progress",263,17,0,12,CourseArt.Tints[i]);
                score[i]=Label(row.transform,"",409,0,105,46,17,Light,true,TextAnchor.MiddleRight);
            }
            Paper(root,"Lesson card",18,458,526,159,Deep);
            detail=Label(root,"",32,467,496,30,22,Accent,true);
            note=Label(root,"",32,499,496,28,18,Light);
            hint=Label(root,"",32,527,496,28,17,Dim);
            primary=Action(root,"Study","Study",30,562,244,43,()=>Run(false));
            secondary=Action(root,"Practice","Practice",286,562,245,43,()=>Run(true));
            for(int i=0;i<3;i++) {
                int k=i;
                answers[i]=Action(root,"Answer "+i,"Answer",30+i*169,562,163,43,()=>{
                    var book=Actor.skills;
                    book.Answer(book.Focus,k);
                    Refresh();
                });
            }
            status=Label(root,"",22,624,350,58,18,Dim);
            schedule=Action(root,"Auto study","Auto study",381,632,163,42,()=>{
                var book=Actor.skills;
                book.AutoStudy=!book.AutoStudy;
                book.Report(book.AutoStudy?"Weekdays 8 am to 3 pm. Needs free will.":"Auto study off. Existing credits kept.");
                Refresh();
            });
            root.gameObject.SetActive(false);
        }

        private void Run(bool right) {
            var book=Actor.skills;
            if(page==1 && book[book.Focus].Passed) { page=right?2:0; Refresh(); return; }
            if(page==2 && !right) { page=1; Refresh(); return; }
            Lessons.Queue(Actor,book.Focus,page==2?Session.Job:right?Session.Practice:Session.Study);
            Refresh();
        }

        private void Refresh() {
            if(!Actor) { Close(); return; }
            var actor=Actor;
            var book=actor.skills;
            if(shown!=actor) {
                shown=actor;
                if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null &&
                    actor.TryGetComponent<MeadowPony>(out var rig)) portrait.texture=rig.Portrait();
            }
            var subject=book.Focus;
            var course=book[subject];
            var contract=actor.queuedActions.Find(a=>a is Lessons.Lesson job && job.Mode==Session.Job && !job.canceled) as Lessons.Lesson;
            int id=(int)subject;
            title.text=actor.ponyName+"    /    "+(book.Graduated?"Graduate":actor.age==PonyAge.Foal?"School club":"Briar Academy");
            summary.text=book.Credits+" of 6 credits     •     "+book.Total+" skill levels     •     $"+book.Earnings+" earned";
            for(int i=0;i<3;i++) Set(tabs[i],new[]{"Skills","School","Work"}[i],page==i?Accent:Panel,page==i?Deep:Light);
            for(int i=0;i<Academy.Count;i++) {
                var row=book[(Skill)i];
                Tint(rows[i],i==id?Active:Panel);
                levels[i].text="Lv "+row.Level;
                float width=137*row.Progress;
                bars[i].enabled=width>.1f;
                bars[i].rectTransform.sizeDelta=new Vector2(width,12);
                score[i].color=row.Passed && page!=0?Jade:Light;
                score[i].text=page==0?(row.Level==10?"Mastered":row.Earned+" / "+row.Required+" XP"):
                    page==1?(row.Passed?"Grade "+row.Grade:row.Ready?"Take test":
                        row.lessons<=0?"Study":row.practice<=0?"Practice":"Level 2"):
                    (row.Passed?"$"+(contract?.Subject==(Skill)i?contract.Quote:book.Pay((Skill)i)):"Locked");
            }
            bool quiz=page==1 && course.Ready;
            primary.gameObject.SetActive(!quiz);
            secondary.gameObject.SetActive(!quiz);
            for(int i=0;i<3;i++) answers[i].gameObject.SetActive(quiz);
            if(page==0) {
                detail.text=Academy.Activities[id]+"   /   "+course.xp+" total XP";
                note.text=Academy.Benefits[id];
                hint.text="Practise with "+Academy.Equipment[id]+" or buy "+Academy.Stations[id]+" in Misc.";
            } else if(page==1) {
                detail.text=subject+"   /   "+(course.Passed?"Grade "+course.Grade:quiz?"Course test":"Coursework");
                if(quiz) {
                    var q=Exam.For(subject,course.attempts);
                    note.text=q.question;
                    hint.text=course.attempts==0?"Choose one answer. A first try pass earns an A.":(course.attempts%2==1?q.hint:"New question. Choose an answer for credit.");
                    for(int i=0;i<3;i++) Set(answers[i],q.answers[i],Jade,Deep);
                } else {
                    note.text="Lessons "+course.lessons+"    •    Practice "+course.practice+"    •    Level "+course.Level+(course.Passed?"":"   (target 2)");
                    hint.text=course.Next;
                }
            } else {
                detail.text=Academy.Jobs[id]+"   /   "+(course.Passed?book.Title(subject):"Locked");
                note.text=course.Passed?"Jobs "+course.orders+"    •    Best mutual friendship "+book.BestFriend+
                    (book.Worked?"    •    Paid today":"    •    30 min"):course.Next;
                hint.text=course.Passed?book.Promotion(subject):"Pass this course for one paid project per day.";
            }
            if(!quiz) {
                if(page==2) {
                    Set(primary,"View school",Panel,Light);
                    string job=book.Worked?"Back tomorrow":contract!=null?"Booked   $"+contract.Quote:
                        course.Passed?"Work   $"+book.Pay(subject):"Pass test first";
                    Set(secondary,job,Accent,Deep,course.Passed && !book.Worked && contract==null);
                } else if(page==1 && course.Passed) {
                    Set(primary,"Keep training",Panel,Light);
                    Set(secondary,"View work",Jade,Deep);
                } else {
                    Set(primary,"Study   14 min",Active,Light);
                    Set(secondary,"Practice   16 min",Jade,Deep);
                }
            }
            var task=actor.currentAction as Lessons.Lesson;
            string feedback=Time.unscaledTime<book.NoticeUntil?book.Notice:null;
            if(feedback==null && task!=null) feedback=task.name+"   /   "+(task.Started?task.Minutes+" of "+task.Duration+" min":"On the way");
            if(page==0 && task!=null && task.Subject==subject && task.Mode==Session.Study && task.Started) {
                note.text=Academy.Notes[id];
                hint.text="Studying   /   "+task.Minutes+" of "+task.Duration+" min    •    +"+task.Gained+" XP";
            }
            status.color=feedback!=null?Jade:Dim;
            status.text=feedback??(book.AutoStudy?"Weekdays 8 am to 3 pm   /   "+book.Today+" of 2 done":
                page==0?"Pick a subject. Study and practise, then take the test in School.":
                page==1?"Earn six credits to graduate and receive $300.":"One project per pony each day. Pay rises with skill and rank.");
            Set(schedule,book.AutoStudy?"Auto study on":"Auto study off",book.AutoStudy?Jade:Panel,book.AutoStudy?Deep:Light);
            refresh=Time.unscaledTime+.21f;
        }

        public void Toggle() {
            if(!root || !Actor || ModeController.Instance.CurrentMode!=HudPanel.Live) return;
            if(IsOpen) Close();
            else { GetComponent<HearthHud>()?.CloseBook(); GetComponent<HearthHud>()?.CloseMarket(true); page=0; root.gameObject.SetActive(true); Refresh(); Fit(); }
        }
        public void Close() { if(root) root.gameObject.SetActive(false); }

        private void Fit() {
            var canvas=(RectTransform)root.parent;
            float scale=Mathf.Clamp(Mathf.Min((canvas.rect.height-302)/Height,(canvas.rect.width-28)/Width),.53f,1);
            root.localScale=Vector3.one*scale;
        }

        // Keep the selected student's progress visible when the journal is closed.
        void LateUpdate() {
            if(!meter) return;
            var actor=Actor;
            var lesson=actor ? actor.currentAction as Lessons.Lesson : null;
            bool show=lesson!=null && lesson.Started && ModeController.Instance.CurrentMode==HudPanel.Live;
            if(show) {
                var lens=Camera.main;
                var screen=lens.WorldToScreenPoint(actor.model.position+Vector3.up*2.52f);
                var canvas=(RectTransform)meter.parent;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,screen,null,out var point);
                show=screen.z>0 && point.x>canvas.rect.xMin+101 && point.x<canvas.rect.xMax-101 &&
                    point.y<canvas.rect.yMax-115 && point.y>canvas.rect.yMin+204;
                if(show) {
                    meter.localPosition=point;
                    if(measured!=lesson || lastMinute!=lesson.Minutes) {
                        measured=lesson;
                        lastMinute=lesson.Minutes;
                        int index=(int)lesson.Subject;
                        var progress=actor.skills[lesson.Subject];
                        badge.sprite=CourseArt.Icon(index);
                        readout.text=lesson.Subject+"   Lv "+progress.Level+"   +"+lesson.Gained+" XP";
                        fill.color=CourseArt.Tints[index];
                        fill.rectTransform.sizeDelta=new Vector2(146*progress.Progress,7);
                        fill.enabled=progress.Progress>.001f;
                    }
                }
            }
            if(meter.gameObject.activeSelf!=show) meter.gameObject.SetActive(show);
        }

        void Update() {
            bool live=ModeController.Instance.CurrentMode==HudPanel.Live && Actor;
            if(open.gameObject.activeSelf!=live) open.gameObject.SetActive(live);
            if(!live) { Close(); return; }
            var focus=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if(Application.isFocused && !(focus && focus.GetComponent<InputField>())) {
                if(Input.GetKeyDown(KeyCode.K) && GetComponent<HearthHud>()?.Photo!=true) Toggle();
                if(Input.GetKeyDown(KeyCode.Escape)) Close();
            }
            if(!IsOpen) return;
            Fit();
            if(Actor!=shown || Time.unscaledTime>=refresh) Refresh();
        }
    }
}
