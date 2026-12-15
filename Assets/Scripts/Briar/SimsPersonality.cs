using System;

namespace Briar {
    // The original five independent Sims personality scales and twenty-five-point allocation.
    // Behavioral directions follow the 2000 manual and Prima guide pp.9-13/40.
    // Multipliers below are explicit project tuning; they are not extracted retail constants.
    [Serializable]
    public sealed class SimsPersonality {
        public const int Budget=25, Maximum=10;
        public static readonly string[] Names={"Neat","Outgoing","Active","Playful","Nice"};
        // Profile schema version; LifeRecord separately records nullable presence.
        public int Version=1;
        public int Neat=5,Outgoing=5,Active=5,Playful=5,Nice=5;
        public int Points=>Neat+Outgoing+Active+Playful+Nice;
        public int Remaining=>Budget-Points;
        public bool IsValid=>Version==1 && Neat>=0 && Neat<=Maximum && Outgoing>=0 && Outgoing<=Maximum &&
            Active>=0 && Active<=Maximum && Playful>=0 && Playful<=Maximum && Nice>=0 && Nice<=Maximum && Points<=Budget;
        public int this[int index] {
            get {
                switch(index){case 0:return Neat;case 1:return Outgoing;case 2:return Active;case 3:return Playful;case 4:return Nice;default:throw new ArgumentOutOfRangeException(nameof(index));}
            }
        }
        public SimsPersonality Copy()=>new SimsPersonality{Version=Version,Neat=Neat,Outgoing=Outgoing,Active=Active,Playful=Playful,Nice=Nice};
        public bool TrySet(int index,int value) {
            if(!IsValid || index<0 || index>=Names.Length || value<0 || value>Maximum || Points-this[index]+value>Budget)return false;
            Set(index,value);return true;
        }
        private void Set(int index,int value) {
            switch(index){case 0:Neat=value;break;case 1:Outgoing=value;break;case 2:Active=value;break;case 3:Playful=value;break;case 4:Nice=value;break;}
        }
        // Repair malformed imported values deterministically without making a null legacy record opt in.
        internal SimsPersonality Sanitized() {
            var result=Copy();
            for(int i=0;i<Names.Length;i++)result.Set(i,Math.Max(0,Math.Min(Maximum,result[i])));
            while(result.Points>Budget) {
                int largest=0;for(int i=1;i<Names.Length;i++)if(result[i]>result[largest])largest=i;
                result.Set(largest,result[largest]-1);
            }
            return result;
        }
        public float SocialDecay=>.5f+.1f*Outgoing;
        public float FunDecay=>.5f+.1f*Playful;
        public float ComfortDecay=>1.5f-.1f*Active;
        public float SocialThreshold=>.23f+.03f*Outgoing;
        public int FriendlyResponse=>(Nice-5)/2;
        public float SkillMultiplier(Skill skill) {
            switch(skill){case Skill.Body:return .5f+.1f*Active;case Skill.Charisma:return .5f+.1f*Outgoing;case Skill.Creativity:return .5f+.1f*Playful;default:return 1;}
        }
        public int AutonomyModifier(string action) {
            if(string.IsNullOrEmpty(action))return 0;
            if(action.EndsWith("CleanUp",StringComparison.Ordinal) || action=="mop" || action=="shower" || action=="bathUse" ||
                action=="classic.sink.wash" || action=="briar.home.wash" || action=="briar.home.brush")return (Neat-5)*2;
            switch(action) {
                case "seatSit":return (5-Active)*2;
                case "stereoDance":case "classic.basketball.play":return (Active-5)*2;
                case "classic.computer.play":case "classic.pinball.play":return (Playful-5)*2;
                case "briar.read":case "pony.object.read":return (5-Playful)*2;
                case "briar.chat":return Outgoing-5;
                case "briar.joke":return Playful-5;
                case "briar.praise":case "briar.amends":return Nice-5;
                case "briar.argue":return 5-Nice;
                default:return 0;
            }
        }
    }
}
