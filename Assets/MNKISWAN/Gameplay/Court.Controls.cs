using UnityEngine;
using static Kingdom.Ink;
using static Kingdom.Hero;

namespace Kingdom
{
    public sealed partial class Court
    {
        static readonly string[] GroundSkills = {"Attack","Dodge","Parry","Leap","Escort","Heavy","Summon"};
        static readonly string[] AirSkills = {"Attack","Heal","Shield","Burst","Escort","Rise","Bond","Lower"};
        static readonly string[] GroundKeys = {"F","Q","R","Space","E","G","C"};
        static readonly string[] AirKeys = {"F","Q","R","E","G","Space","C","Ctrl"};
        static readonly int[] Actions = {1,2,16,8,4,32,64,0};
        static readonly int[] GroundIcons = {0,1,2,3,4,5,6};
        static readonly int[] AirIcons = {8,9,10,11,4,12,13,14};
        static readonly string[] Pairs = {"Tanks","Archers","Rogues","Wizards"};
        static readonly string[] Words = {
            "SWAN    I can still smell the apples. Even through the smoke.",
            "MNKI    Remember our first dance under these lanterns?",
            "SWAN    Slow down, love. We cross this bridge together.",
            "MNKI    That pink tree grew from a seed you planted.",
            "SWAN    We can start again. That is what gardens teach us.",
            "MNKI    I am scared too. Let me hold your hand.",
            "SWAN    I love you. Come back with me."
        };
        static readonly string[] Replies = {
            "MNKI    Tomorrow we bake a pie. You get the first slice.",
            "SWAN    You stepped on both my feet. I fell for you anyway.",
            "MNKI    I will wait here. As long as you need.",
            "SWAN    You watered it every day I was away.",
            "MNKI    Then let us plant enough for every family.",
            "SWAN    Always. Being brave is easier with you.",
            "MNKI    I love you too. Let us light every window."
        };
        bool TouchMode { get; set; }
        void SelectControls()
        {
            // WebGL can report touch support on a mouse-only desktop.
            if (Input.touchCount > 0) TouchMode = true;
            else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.F) ||
                     Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(1))
            {
                TouchMode = false;
                ClearTouches();
            }
        }
        int stickId = -1, lookId = -1;
        Vector2 stick;
        float lineAt;
        int chapter = -1;
        bool reply;
        static Vector2 StickCenter => new(150,545);
        static Rect SkillRect(int i, bool air, bool touch)
        {
            if (i==10)
                return touch ? new Rect(Width-382,254,114,102) :
                    new Rect(Width-118,Width<1100?396:502,102,94);
            if (i>=8)
            {
                if (touch) return new Rect(Width-(i==8?382:260),i==8?370:254,114,102);
                float side = i==8?1:-1;
                return new Rect(Width/2+side*Mathf.Min(490,Width/2-60)-51,Width<1100?502:611,102,94);
            }
            if (!touch)
            {
                int count = air ? 8 : 7;
                return new Rect(Width/2 - count*54 + i*108 + 3, 611, 102, 94);
            }
            return new Rect(Width-138-i%3*122, 590-i/3*110, 114, 102);
        }

        // A gesture belongs to the control where it began, even if a thumb drifts.
        readonly System.Collections.Generic.Dictionary<int,int> fingers = new(5);
        int pressed;
        Vector2 cameraDrag;
        void ClearTouches()
        {
            fingers.Clear();
            stickId = lookId = -1;
            stick = cameraDrag = Vector2.zero;
            pressed = 0;
        }
        void OnApplicationFocus(bool focused)
        {
            if (!focused) { ClearTouches(); queued = 0; }
        }
        void TouchInput(ref Vector3 move, bool air)
        {
            float lift = 0;
            pressed = 0;
            if (Input.touchCount == 0) { ClearTouches(); return; }
            for (int i=0; i<Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                int id = touch.fingerId;
                var p = new Vector2(touch.position.x, Screen.height-touch.position.y)/Scale;
                p.y -= (Screen.height/Scale-720)/2;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    fingers.Remove(id);
                    if (id==stickId) { stickId=-1; stick=Vector2.zero; }
                    if (id==lookId) lookId=-1;
                    continue;
                }
                bool down = touch.phase == TouchPhase.Began;
                if (down)
                {
                    if (stickId < 0 && (p-StickCenter).sqrMagnitude < 155*155) stickId=id;
                    else
                    {
                        int key = -1;
                        for (int k=0; k<(air?11:10); k++)
                            if (SkillRect(k,air,true).Contains(p)) { key=k; break; }
                        if (key==7 && !air)
                        {
                            if (phase==1) ToggleLock();
                            continue;
                        }
                        if (key>=8) { queued|=key==10?32:key==8?128:256; continue; }
                        if (key>=0) fingers[id]=key;
                        else if (lookId<0 && p.y>155 && p.x>270 && p.x<Width-160 &&
                            !(King.ReplayVote.Value==2 || Swan.ReplayVote.Value==2)) lookId=id;
                    }
                }
                if (id == stickId)
                {
                    Vector2 delta = p-StickCenter;
                    stick=delta.normalized*Mathf.InverseLerp(10,87,delta.magnitude);
                    continue;
                }
                bool skill = fingers.TryGetValue(id,out int slot);
                if (skill)
                {
                    pressed |= 1<<slot;
                    if (air && (slot==5 || slot==7)) lift = slot==5 ? 1 : -1;
                    else if (slot==0 || down) queued |= Actions[slot];
                    if (down) send=0;
                }
                // Slide the attack thumb to aim without interrupting a combo.
                if ((id==lookId || skill && slot==0 && lookId<0) &&
                    touch.phase==TouchPhase.Moved && (air || !HasLock))
                    cameraDrag += Vector2.ClampMagnitude(touch.deltaPosition/Scale,120);
            }
            var step=cameraDrag*(1-Mathf.Exp(-32*Time.unscaledDeltaTime));
            cameraDrag-=step;
            yaw += step.x*.21f;
            if (!air) pitch=Mathf.Clamp(pitch-step.y*.085f,-10,12);
            move += Quaternion.Euler(0,yaw,0)*new Vector3(stick.x,lift,-stick.y);
        }
        static void Disc(Vector2 center, float size, int color, float opacity)
        {
            Color c = Grove.Tint(color); c.a = opacity;
            GUI.DrawTexture(new Rect(center.x-size/2,center.y-size/2,size,size),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,c,0,size/2);
        }
        void Deck(bool air, float mid)
        {
            bool touch = TouchMode;
            float now=King.TimeInBattle.Value;
            int next=-1, alive=0;
            for (int i=0;i<Defense.Patrol && i<King.Units.Count;i++)
            {
                if (King.Units[i].HP>0) alive++;
                else if (next<0 || i%4<next) next=i%4;
            }
            float distance = Defense.Range(King.Position.Value,Swan.Position.Value);
            float shield = King.WardUntil.Value-now;
            float bond = King.BondUntil.Value-now;
            string leader = King.Command.Value==0 ? "MNKI" : "SWAN";
            string call = next<0 ? "Full squad" : air ? (distance>12 ? "Bond within 12 m" : "Bond +30") : Pairs[next]+"   25";
            string state = shield>0 ? $"Shield   {shield:F1}s" : bond>0 ? $"Bond   {bond:F1}s" : "Escort   "+leader;
            Text(34,117,234,$"Mana  {(int)King.Mana.Value}    /    {alive} allies",touch?20:18,0x9bdcff);
            Gauge(34,148,230,12,King.Mana.Value,0x268dff);
            Text(Width-264,103,230,state,touch?19:17,Mint,false,true);
            Text(Width-264,130,230,call,touch?19:17,Gold,false,true);
            if (chapter != King.Sector.Value || reply != (phase==2))
            {
                chapter=King.Sector.Value; reply=phase==2; lineAt=now;
            }
            bool bottom = touch && Width>=1250;
            float dialogueX = bottom && Width<1440 ? mid-60 : mid;
            float lineY = bottom ? 636 : 166;
            if (now-lineAt < 4.6f)
            {
                float w=Mathf.Min(650,Width-(bottom ? 664 : 40));
                Panel(dialogueX-w/2,lineY,w,48);
                Text(dialogueX-w/2,lineY+7,w,reply?Replies[chapter]:Words[chapter],touch?20:19,Ivory,false,true);
            }
            else if (Swan.Health.Value < 32 || King.Health.Value < 32)
            {
                Panel(dialogueX-285,lineY,570,46);
                Text(dialogueX-285,lineY+6,570,Swan.Health.Value < 32 ?
                    "MNKI    Fly high, love. I will keep them busy." :
                    "SWAN    Stay close to me. Let me heal you.",19,Ivory,false,true);
            }
            for (int k=8;k<=(air?10:9);k++)
            {
                var tile=SkillRect(k,air,touch);
                bool pair=k==8;
                float wait=(k==10?Swan.GaleReady.Value:pair?King.DuetReady.Value:local.MobilityReady.Value)-now;
                bool offered=pair && (King.DuetUntil.Value>now || Swan.DuetUntil.Value>now);
                Panel(tile.x,tile.y,tile.width,tile.height,offered?2:pair?1:3);
                float cx=tile.center.x;
                if (wait>0) Text(tile.x,tile.y+12,tile.width,$"{wait:F1}s",20,Ivory,false,true);
                else Icon(k==10?14:pair?13:air?1:12,cx,tile.y+29,44);
                Text(tile.x,tile.y+45,tile.width,k==10?"Gale":pair?"Duet":air?"Dodge":"Jump",20,Ivory,false,true);
                Text(tile.x,tile.y+67,tile.width,touch?(pair?"BOTH":"TAP"):(k==10?"T":pair?"V":"X"),14,Gold,true,true);
            }
            if (touch)
            {
                if (!air && phase==1)
                {
                    var r=SkillRect(7,false,true);
                    Panel(r.x,r.y,r.width,r.height,HasLock?2:3);
                    Icon(7,r.center.x,r.y+33,48);
                    Text(r.x,r.y+52,r.width,HasLock?"Unlock":"Lock",23,Gold,false,true);
                }
                Disc(StickCenter,209,Gold,.77f);
                Disc(StickCenter,202,Teal,.82f);
                Disc(StickCenter,169,0x424866,.76f);
                Disc(StickCenter+stick*75,86,Gold,.96f);
                Disc(StickCenter+stick*75,78,0x16374d,.95f);
                Icon(15,StickCenter.x+stick.x*75,StickCenter.y+stick.y*75,68);
            }
            else
            {
                Panel(mid-316,567,632,40);
                Text(mid-293,573,586,air ? "WASD   Move     /     Right drag   Orbit     /     Esc   Menu" : "WASD   Move    /    Right drag   Orbit    /    Tab   Lock    /    Esc   Menu",17,Ivory,false,true);
            }
            for (int i=0;i<(air?8:7);i++)
            {
                var rect=SkillRect(i,air,touch);
                float cd = i==1 ? local.Cooldown.Value : i==2 ? (air ? Swan.WardReady.Value-now : King.ParryReady-now) :
                    i==3 ? local.SpecialReady.Value-now : i==6 ? local.CallReady.Value-now : 0;
                bool low = !air && King.Stamina.Value < (i==0?9:i==1?22:i==2?12:i==3?25:i==5?30:0);
                bool blocked = i==6 && (air ? distance>12 : next<0 || King.Mana.Value<25);
                bool riposte = !air && i==0 && King.RiposteUntil.Value>now;
                int tint = riposte ? Gold : low || blocked || cd>0 ? 0xb9bcd1 : i==0 || i==6 ? Gold : Mint;
                float x=rect.x,y=rect.y,w=rect.width;
                bool held=touch && (pressed & (1<<i))!=0;
                Panel(x,y,w,rect.height,held || riposte ? 2 : i==0 ? 1 : 3);
                if (cd>0) Text(x,y+11,w,$"{cd:F1}s",21,tint,false,true);
                else Icon((air?AirIcons:GroundIcons)[i],x+w/2,y+(touch?31:28),touch?49:42,low || blocked);
                string name=riposte?"Riposte":(air?AirSkills:GroundSkills)[i];
                Text(x,y+(touch?48:42),w,name,touch?20:17,Ivory,false,true);
                string hint=touch ? (i==0 || air && (i==5 || i==7) ? "HOLD" : "TAP") : (air?AirKeys:GroundKeys)[i];
                Text(x,y+(touch?70:63),w,low && !riposte ? "Rest" : blocked ? (air?"Closer":next<0?"Full":"Mana") : hint,15,tint,true,true);
            }
        }
    }
}
