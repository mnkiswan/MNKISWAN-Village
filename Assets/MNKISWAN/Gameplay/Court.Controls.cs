using UnityEngine;
using static Kingdom.Ink;
using static Kingdom.Hero;

namespace Kingdom
{
    // Small monochrome glyphs drawn at the HUD scale. No font-dependent symbols.
    internal static class Sigil
    {
        static readonly Vector2[][] Paths = {
            new Vector2[]{new(-7,7),new(5,-6),new(9,-8),new(7,-3),new(-4,6),new(-7,7),new(-4,4),new(-8,0),new(0,8)},
            new Vector2[]{new(-9,-6),new(-2,0),new(-9,6),new(-5,6),new(2,0),new(-5,-6),new(-9,-6)},
            new Vector2[]{new(0,-9),new(8,-6),new(7,2),new(0,9),new(-7,2),new(-8,-6),new(0,-9),new(0,4)},
            new Vector2[]{new(-9,6),new(0,-5),new(9,6),new(0,1),new(-9,6)},
            new Vector2[]{new(0,8),new(0,-8),new(9,-4),new(0,0)},
            new Vector2[]{new(-8,1),new(-4,-7),new(0,1),new(4,-7),new(8,1),new(0,8),new(-8,1)},
            new Vector2[]{new(0,8),new(-9,2),new(-10,-5),new(-3,-1),new(0,8),new(3,-1),new(10,-5),new(9,2),new(0,8),new(-3,-1),new(0,-9),new(3,-1),new(0,8)},
            new Vector2[]{new(-9,0),new(0,-7),new(9,0),new(0,7),new(-9,0),new(0,0),new(0,-3),new(3,0),new(0,3),new(-3,0)},
            new Vector2[]{new(-3,-8),new(3,-8),new(3,-3),new(8,-3),new(8,3),new(3,3),new(3,8),new(-3,8),new(-3,3),new(-8,3),new(-8,-3),new(-3,-3),new(-3,-8)},
            new Vector2[]{new(-8,-5),new(0,5),new(8,-5),new(0,0),new(-8,-5)}
        };
        public static void Draw(int id, float x, float y, float size, int tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            var saved = GUI.matrix;
            var points = Paths[id];
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i-1];
                var d = points[i] - a;
                GUI.matrix = saved * Matrix4x4.TRS(new Vector3(x+a.x*size/20, y+a.y*size/20, 0),
                    Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
                Box(-1,-1.45f,d.magnitude*size/20+2,2.9f,tint,1);
            }
            GUI.matrix = saved;
        }
    }

    public sealed partial class Court
    {
        static readonly string[] GroundSkills = {"Attack","Dodge","Parry","Leap","Escort","Heavy","Summon"};
        static readonly string[] AirSkills = {"Mark","Heal","Shield","Burst","Escort","Rise","Bond","Lower"};
        static readonly string[] GroundKeys = {"F","Q","R","Space","E","G","C"};
        static readonly string[] AirKeys = {"F","Q","R","E","G","Space","C","Ctrl"};
        static readonly int[] Actions = {1,2,16,8,4,32,64,0};
        static readonly int[] GroundIcons = {0,1,2,3,4,0,6};
        static readonly int[] AirIcons = {7,8,2,5,4,3,6,9};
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
                stick = Vector2.zero;
                stickId = lookId = -1;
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
            if (!touch)
            {
                int count = air ? 8 : 7;
                return new Rect(Width/2 - count*54 + i*108 + 3, 611, 102, 94);
            }
            // Three staggered rows leave the middle of the screen clear.
            int row = i / 3, col = i % 3;
            return new Rect(Width-128-col*112-row*14, 600-row*106, 104, 96);
        }
        void TouchInput(ref Vector3 move, bool air)
        {
            float lift = 0;
            if (Input.touchCount == 0) { stickId = lookId = -1; stick = Vector2.zero; return; }
            for (int i=0; i<Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                var id = touch.fingerId;
                var p = new Vector2(touch.position.x, Screen.height-touch.position.y)/Scale;
                p.y -= (Screen.height/Scale-720)/2;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (id==stickId) { stickId=-1; stick=Vector2.zero; }
                    if (id==lookId) lookId=-1;
                    continue;
                }
                bool down = touch.phase == TouchPhase.Began;
                if (down && (p-StickCenter).magnitude < 145) stickId=id;
                if (id == stickId) { stick=Vector2.ClampMagnitude((p-StickCenter)/82,1); continue; }
                if (id == lookId)
                {
                    if (touch.phase == TouchPhase.Moved && (air || !HasLock))
                    {
                        yaw += Mathf.Clamp(touch.deltaPosition.x/Scale,-70,70)*.22f;
                        if (!air) pitch = Mathf.Clamp(pitch-touch.deltaPosition.y/Scale*.13f,-10,12);
                    }
                    continue;
                }
                bool hit = false;
                for (int k=0; k<(air?8:7); k++)
                {
                    if (!SkillRect(k,air,true).Contains(p)) continue;
                    hit = true;
                    if (air && (k==5 || k==7)) lift = k==5 ? 1 : -1;
                    else if (k==0 || down) queued |= Actions[k];
                    break;
                }
                if (!hit && down && p.y>150 && p.x>295 && p.x<Width-370 && lookId<0) lookId=id;
            }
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
            Box(20,114,226,54);
            Text(34,114,202,$"Mana  {(int)King.Mana.Value}   /   {alive} allies",18,0x9bdcff);
            Box(35,147,194,8,0x3f4868); Box(35,147,King.Mana.Value*1.94f,8,0x62caff);
            Box(Width-246,107,226,61);
            Text(Width-235,109,204,state,17,Mint,false,true);
            Text(Width-235,134,204,call,17,Gold,false,true);
            if (chapter != King.Sector.Value || reply != (phase==2))
            {
                chapter=King.Sector.Value; reply=phase==2; lineAt=now;
            }
            if (now-lineAt < 4.6f)
            {
                float w=Mathf.Min(650,Width-40);
                Box(mid-w/2,174,w,42,Teal,.91f);
                Text(mid-w/2,180,w,reply?Replies[chapter]:Words[chapter],19,Ivory,false,true);
            }
            else if (Swan.Health.Value < 32 || King.Health.Value < 32)
            {
                Box(mid-285,174,570,42,Teal,.93f);
                Text(mid-285,180,570,Swan.Health.Value < 32 ?
                    "MNKI    Fly high, love. I will keep them busy." :
                    "SWAN    Stay close to me. Let me heal you.",19,Ivory,false,true);
            }
            if (touch)
            {
                Disc(StickCenter,205,Teal,.6f);
                Disc(StickCenter,169,0x424866,.76f);
                Disc(StickCenter+stick*75,80,Mint,.9f);
            }
            else
            {
                Box(mid-293,569,586,36);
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
                Box(x,y,w,rect.height,Teal,.97f);
                Box(x,y,w,3,tint);
                if (cd>0) Text(x,y+6,w,$"{cd:F1}s",21,tint,false,true);
                else Sigil.Draw((air?AirIcons:GroundIcons)[i],x+w/2,y+25,32,tint);
                Text(x,y+43,w,riposte?"Riposte":(air?AirSkills:GroundSkills)[i],touch?21:18,Ivory,false,true);
                string hint = touch ? (i==0 || air && (i==5 || i==7) ? "HOLD" : "TAP") : (air?AirKeys:GroundKeys)[i];
                Text(x,y+69,w,low && !riposte ? "Rest" : blocked ? (air?"Closer":next<0?"Full":"Mana") : hint,15,tint,true,true);
            }
        }
    }
}
