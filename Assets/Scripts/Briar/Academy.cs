using System;
using System.Linq;
using Controllers.Singletons;
using Model.Ponies;
using UnityEngine;

namespace Briar {
    // Stable save indices, in the order used by PoneCrafter's furniture stats.
    public enum Skill { Cooking, Mechanical, Charisma, Body, Logic, Creativity }

    [Serializable]
    public sealed class Course {
        public int xp, lessons, practice, attempts, mark, orders, rank;

        public int Level {
            get {
                int level=0;
                while(level<10 && xp>=Threshold(level+1)) level++;
                return level;
            }
        }
        public static int Threshold(int level) => level*(32+8*level);
        public int Earned => xp-Threshold(Level);
        public int Required => Level==10 ? 0 : Threshold(Level+1)-Threshold(Level);
        public float Progress => Level==10 ? 1f : (float)Earned/Required;
        public bool Passed => mark>0;
        public bool Ready => !Passed && lessons>0 && practice>0 && Level>=2;
        public string Grade => mark==3 ? "A" : mark==2 ? "B" : mark==1 ? "C" : "Open";
        public string Next {
            get {
                if(Passed) return "Passed with "+Grade+"   /   Paid work unlocked";
                if(lessons==0) return "Study at a bookcase or a table";
                if(practice==0) return "Complete a practice session";
                if(Level<2) return "Reach level 2 to take the test";
                return "Take the test in School";
            }
        }
        internal Course Copy() => new Course {
            xp=Mathf.Clamp(xp,0,Threshold(10)), lessons=Mathf.Max(0,lessons), practice=Mathf.Max(0,practice),
            attempts=Mathf.Max(0,attempts), mark=Mathf.Clamp(mark,0,3), orders=Mathf.Max(0,orders),
            rank=Mathf.Clamp(rank,0,2)
        };
    }

    [Serializable]
    public sealed class Transcript {
        public Course[] courses;
        public int focus, workDay, autoDay, autoCount, earnings;
        public bool autoStudy;
    }

    public sealed class Academy {
        public const int Count=6;
        public static readonly string[] Titles = { "Cooking","Mechanical","Charisma","Body","Logic","Creativity" };
        public static readonly string[] Activities = {
            "Study Cooking","Study Mechanical","Practice Speech","Work Out","Play Chess","Paint"
        };
        public static readonly string[] Equipment = {
            "a bookcase","a bookcase","a mirror","an exercise machine","a chess table and chair","an easel or piano"
        };
        public static readonly string[] Stations = {
            "Baker's cart","Clock bench","Rehearsal mirror","Balance barre","Chess table","Painter's easel"
        };
        public static readonly string[] Jobs = {
            "Cater a picnic","Restore a clock","Host a reading","Lead a workout","Plan a delivery","Paint a portrait"
        };
        public static readonly string[] Notes = {
            "Scale the whole recipe. Twice the pies need twice the fruit.",
            "A turning gear drives its neighbour in the opposite direction.",
            "Ask an open question, then give your friend time to answer.",
            "Count the steps in one set, then multiply by the sets.",
            "Look for a repeating rule. Each term might double.",
            "Mix yellow with blue for green. White lightens a colour."
        };
        public static readonly string[] Benefits = {
            "Study a cookbook to improve Cooking.",
            "Study a mechanical book to improve Mechanical.",
            "Practise speeches in front of a mirror.",
            "Work out on an exercise machine.",
            "Play chess to improve Logic.",
            "Paint or play the piano to improve Creativity."
        };
        private Transcript record;
        private readonly Pony owner;
        internal long nextTry;
        public string Notice { get; private set; }
        public float NoticeUntil { get; private set; }
        public Skill Focus { get => (Skill)record.focus; set => record.focus=Mathf.Clamp((int)value,0,Count-1); }
        public bool AutoStudy { get => record.autoStudy; set => record.autoStudy=value; }
        public int Earnings => record.earnings;
        public Course this[Skill subject] => record.courses[(int)subject];
        public int Level(Skill subject) => this[subject].Level;
        public int Credits => record.courses.Count(c=>c.Passed);
        public bool Graduated => Credits==Count;
        public int Total => record.courses.Sum(c=>c.Level);
        private static int Day => 1+(int)(PropertyController.Property.GameTime/1440);
        public bool Worked => record.workDay==Day;
        public int Today => record.autoDay==Day ? record.autoCount : 0;
        public bool SchoolHours {
            get {
                long t=PropertyController.Property.GameTime;
                return (t/1440)%7<5 && t%1440>=480 && t%1440<900;
            }
        }
        public Academy(Pony pony) { owner=pony; Load(null); }

        private static Transcript Copy(Transcript original) {
            var data=original??new Transcript();
            var copy=new Transcript {
                courses=new Course[Count], focus=Mathf.Clamp(data.focus,0,Count-1),
                autoStudy=data.autoStudy, workDay=data.workDay, autoDay=data.autoDay,
                autoCount=Mathf.Clamp(data.autoCount,0,2), earnings=Mathf.Max(0,data.earnings)
            };
            for(int i=0;i<Count;i++) copy.courses[i]=data.courses!=null && i<data.courses.Length ?
                data.courses[i]?.Copy()??new Course() : new Course();
            return copy;
        }
        public Transcript Save() => Copy(record);
        public void Load(Transcript data) { record=Copy(data); }

        internal void Report(string text,float seconds=5) {
            Notice=text;
            NoticeUntil=Time.unscaledTime+seconds;
            if(owner) owner.friends.Say(text);
        }
        public void Learn(Skill skill,int amount) {
            var entry=this[skill];
            if(amount<=0 || entry.Level==10) return;
            int previous=entry.Level;
            entry.xp+=Math.Min(amount,Course.Threshold(10)-entry.xp);
            if(entry.Level==previous) return;
            Report(Titles[(int)skill]+"   /   Level "+entry.Level+(entry.Level==10?"   Mastered":""));
            if(owner && owner.IsSelected) SoundController.Instance.PlaySound(SoundType.Buy);
        }

        public int Rate(bool study,bool specialist) {
            int speed=(study?3:4)+(specialist?1:0);
            if(study && owner.life.UsesLegacyTemperament && owner.life.Nature==Temperament.Scholar) speed++;
            float mood=owner.needs.GetMood();
            if(mood>=.68f) speed++;
            if(mood<.3f) speed--;
            return speed+Level(Skill.Logic)/3;
        }
        internal void Finish(Skill skill,bool study,bool automatic) {
            var entry=this[skill];
            if(study) entry.lessons++; else entry.practice++;
            owner.life.Finish(HomeLife.Learn);
            if(automatic) {
                record.autoCount=Today+1;
                record.autoDay=Day;
            }
            Report(Titles[(int)skill]+"   /   Level "+entry.Level+"   /   "+entry.Next);
        }

        public bool Answer(Skill subject,int answer) {
            var entry=this[subject];
            if(!entry.Ready || answer<0 || answer>2) return false;
            var question=Exam.For(subject,entry.attempts);
            int attempts=entry.attempts++;
            if(answer!=question.correct) {
                Report(question.hint+" Try again.",8);
                return false;
            }
            entry.mark=attempts==0?3:attempts==1?2:1;
            Learn(subject,20);
            bool complete=Graduated;
            if(complete) MoneyController.Instance.ChangeFunds(300);
            Report(complete?"Graduated   /   All six credits   /   $300 award":
                subject+" passed   /   Grade "+entry.Grade+"   /   Work unlocked",8);
            SoundController.Instance.PlaySound(SoundType.Sell);
            return true;
        }

        public int BestFriend {
            get {
                int best=0;
                foreach(var other in PropertyController.Property.ponies.Values)
                    if(other && other!=owner) best=Math.Max(best,Math.Min(owner.friends.Score(other),other.friends.Score(owner)));
                return best;
            }
        }
        public int Pay(Skill subject) {
            var entry=this[subject];
            return (owner.age==PonyAge.Foal?22:55)+entry.rank*48+6*entry.Level+3*Level(Skill.Creativity);
        }
        public string Title(Skill subject) {
            var rank=this[subject].rank;
            return rank==2?"Master":rank==1?"Specialist":owner.age==PonyAge.Foal?"School club":"Apprentice";
        }
        public string Promotion(Skill skill) {
            var entry=this[skill];
            if(entry.rank==2) return "Highest rank reached";
            if(entry.rank==0) return "Specialist requires 2 jobs, level 4 and friendship 20.";
            return "Master requires 5 jobs, level 7, friendship 55 and graduation.";
        }
        internal bool PayOnce(Skill skill,int quote) {
            var entry=this[skill];
            if(!entry.Passed || Worked) return false;
            int pay=Mathf.Clamp(quote,0,Pay(skill));
            record.workDay=Day;
            record.earnings+=pay;
            entry.orders++;
            MoneyController.Instance.ChangeFunds(pay);
            int before=entry.rank;
            if(entry.orders>=2 && entry.Level>=4 && BestFriend>=20) entry.rank=Math.Max(1,entry.rank);
            if(entry.orders>=5 && entry.Level>=7 && BestFriend>=55 && Graduated) entry.rank=2;
            Report("Earned $"+pay+"   /   "+(entry.rank>before?"Promoted to "+Title(skill):Jobs[(int)skill]),7);
            SoundController.Instance.PlaySound(SoundType.Sell);
            return true;
        }
    }

    public sealed class Exam {
        public readonly string question,hint;
        public readonly string[] answers;
        public readonly int correct;
        private Exam(string text,string a,string b,string c,int key,string clue) {
            question=text; answers=new[]{a,b,c}; correct=key; hint=clue;
        }
        private static readonly Exam[] Questions = {
            new Exam("Two apples fill one pie. How many fill four pies?","Six","Eight","Ten",1,"Multiply the recipe by the number of pies."),
            new Exam("Divide twelve pancakes evenly between three plates.","Four each","Three each","Six each",0,"Give every plate an equal share."),
            new Exam("Two gears mesh. The first turns left. The other turns ...","Left","Neither","Right",2,"Meshed gears turn in opposite directions."),
            new Exam("A wheel turns twice a minute. How many turns in five?","Seven","Ten","Twelve",1,"Multiply the rate by the time."),
            new Exam("A friend seems upset. Which opening invites a reply?","What happened?","Cheer up.","I am busy.",0,"Try an open question."),
            new Exam("You interrupted a friend. How do you return the floor?","Keep talking","Change topics","Please go on",2,"Invite your friend to finish."),
            new Exam("Four sets of six steps make how many steps?","Ten","Eighteen","Twenty-four",2,"Count all the sets."),
            new Exam("A routine repeats every eight beats. Three repeats last ...","Sixteen","Twenty-four","Thirty-two",1,"Count eight beats per repeat."),
            new Exam("Find the next number.  2, 4, 8, 16, ...","24","32","18",1,"Double the previous number."),
            new Exam("Complete the pattern.  AB, BC, CD, ...","DE","DA","EF",0,"Move both letters forward by one."),
            new Exam("Which pair of paints makes green on the palette?","Red and blue","Red and yellow","Blue and yellow",2,"Think of sunlight and the sky."),
            new Exam("How do you make a lighter tint of your blue paint?","Add white","Add black","Add red",0,"A tint moves toward white.")
        };
        public static Exam For(Skill subject,int attempts) => Questions[(int)subject*2+((attempts/2)&1)];
    }
}
