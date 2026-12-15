using UnityEngine;
using UnityEngine.UI;
using Unity.BossRoom.ConnectionManagement;
using Unity.BossRoom.Gameplay.UI;
using static Kingdom.Ink;

namespace Kingdom
{
    internal static class Ink
    {
        public const int Ivory = 0xfff6df, Teal = 0x103435, Gold = 0xffcf53, Mint = 0x77ead1;
        public static float Width => Screen.width / Scale;
        static float Scale => Mathf.Min(Screen.height / 720f, Screen.width / 960f);
        public static void Begin()
        {
            GUI.depth = -500;
            GUI.matrix = Matrix4x4.TRS(new Vector3(0, (Screen.height - 720f * Scale) / 2, 0), Quaternion.identity, Vector3.one * Scale);
        }
        public static void Box(float x, float y, float w, float h, int c = Teal, float alpha = .94f)
        {
            Color tint = Grove.Tint(c); tint.a = alpha; GUI.color = tint;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        static readonly System.Collections.Generic.Dictionary<(int, int, bool, bool), GUIStyle> styles = new();
        public static GUIStyle Style(int size, int c, bool display = false, bool center = false)
        {
            var key = (size, c, display, center);
            if (styles.TryGetValue(key, out var cached) && cached.font) return cached;
            var s = new GUIStyle(GUI.skin.label)
            {
                font = display ? KingdomArt.Art.display : KingdomArt.Art.body,
                fontSize = size,
                alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                padding = new RectOffset()
            };
            s.normal.textColor = Grove.Tint(c); return styles[key] = s;
        }
        public static void Text(float x, float y, float w, string text, int size = 18, int c = Ivory, bool display = false, bool center = false)
            => GUI.Label(new Rect(x, y, w, size * 1.6f), text, Style(size, c, display, center));
        public static bool Button(float x, float y, float w, string label, bool main = false)
        {
            var rect = new Rect(x, y, w, 48);
            var hover = rect.Contains(Event.current.mousePosition);
            Box(x, y, w, 48, hover ? Mint : main ? Gold : 0x255453, 1);
            Text(x, y + 8, w, label, 19, hover || main ? Teal : Ivory, true, true);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }

    public sealed class Title : MonoBehaviour
    {
        SessionUIMediator sessions;
        Button online;
        Camera view; Cinema cinema; static bool introSeen;
        Figure king, swan;
        string address = "127.0.0.1", code = "";
        int page;
        float start, busy;
        bool auto, searching;
        static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        void OpenParty(bool host)
        {
            if (!online.interactable) { notice = "Waiting for sign-in. Check your connection."; return; }
            sessions.ConnectionFailed = false;
            searching = !host;
            Invite = notice = "";
            busy = Time.time + 45;
            if (host) sessions.CreateSessionRequest("MNKISWAN-Village-7", false);
            else sessions.QuickJoinRequest();
        }
        static bool launched;
        string notice = "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { launched = false; Invite = ""; }
        public static string Invite;
        public static bool Flag(string key) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), key) >= 0;
        public void Bind(SessionUIMediator mediator, Button access) { sessions = mediator; online = access; }
        void Start()
        {
            Application.targetFrameRate = 60;
            AudioListener.volume = PlayerPrefs.GetFloat("KingdomVolume", .55f);
            foreach (var c in FindObjectsByType<Canvas>()) if (c.gameObject.scene == gameObject.scene) c.enabled = false;
            foreach (var c in FindObjectsByType<Camera>()) c.enabled = false;
            foreach (var a in FindObjectsByType<AudioListener>()) a.enabled = false;
            // Retain the service mediators but retire the sample backdrop and its torch lights.
            foreach (var renderer in FindObjectsByType<Renderer>())
                if (renderer.gameObject.scene == gameObject.scene) renderer.enabled = false;
            foreach (var light in FindObjectsByType<Light>())
                if (light.gameObject.scene == gameObject.scene) light.enabled = false;
            view = Grove.Build();
            king = new Figure("MNKI", new Vector3(2.87f, 0, 0), 0);
            swan = new Figure("SWAN", new Vector3(.52f, .62f, .6f), 1);
            king.Holster(); king.Root.rotation = Quaternion.Euler(0, 202, 0);
            swan.Root.rotation = Quaternion.Euler(0, 180, 0);
            start = Time.time;
            auto = !launched && (Flag("-kingHost") || Flag("-kingJoin"));
            cinema = gameObject.AddComponent<Cinema>();
            if (Flag("-kingReel")) StartCoroutine(Reel());
            else if (!Web && !auto && !introSeen) { introSeen = true; cinema.Play(0); }
            if (Flag("-kingDemo") && !launched) Invoke(nameof(CaptureMenu), 1);
        }
        System.Collections.IEnumerator Reel()
        {
            for (int i = 0; i < 5; i++)
            {
                cinema.Play(i);
                while (cinema.Busy) yield return null;
            }
            Debug.Log("CINEMA reel finished");
        }
        void CaptureMenu() => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", Flag("-kingHost") ? "Title.png" : "ClientTitle.png"));
        void Update()
        {
            view.transform.position = new Vector3(-1.1f + Mathf.Sin(Time.time * .24f) * .2f, 2.05f, -5.2f);
            view.transform.LookAt(new Vector3(-.04f, 1.7f, 0));
            king.Pose(0); swan.Pose(0);
            if (auto && Time.time - start > (Flag("-kingDemo") ? 3 : 1))
            {
                if (Flag("-kingOnline") && !online.interactable) return;
                auto = false;
                launched = true;
                if (Flag("-kingOnline"))
                {
                    busy = Time.time + 60;
                    if (Flag("-kingHost")) sessions.CreateSessionRequest("MNKISWAN", true);
                    else
                    {
                        string[] args = System.Environment.GetCommandLineArgs();
                        int i = System.Array.IndexOf(args, "-kingCode");
                        if (i >= 0 && i + 1 < args.Length) sessions.JoinSessionWithCodeRequest(args[i + 1]);
                    }
                }
                else Direct(Flag("-kingHost"));
            }
        }
        void Direct(bool host)
        {
            var net = FindAnyObjectByType<ConnectionManager>();
            busy = Time.time + 12;
            Invite = "LAN   /   7777";
            if (host) net.StartHostIp("MNKI", "0.0.0.0", 7777);
            else net.StartClientIp("SWAN", address.Trim(), 7777);
        }
        void OnGUI()
        {
            if (!view) return;
            if (busy > 0 && (busy <= Time.time || sessions.ConnectionFailed))
            {
                busy = 0;
                notice = searching ? "No open party found. Ask MNKI to host first." : "Connection failed. Please try again.";
                searching = false;
                sessions.ConnectionFailed = false;
            }
            Begin(); if (cinema && cinema.Busy) { cinema.Draw(); return; }
            float x = Width * .055f;
            Box(x - 24, 75, 409, 595, 0x092a30, .94f);
            Box(x, 110, 52, 4, Gold);
            Text(x, 128, 360, "THE   MONKEY   KINGDOM", 18, Mint);
            Text(x - 2, 151, 380, "MNKISWAN", 55, Gold, true);
            Text(x, 236, 370, "For the Kingdom We Lost.", 22);
            Text(x, 264, 370, "For the People We Love.", 22);
            if (busy > Time.time)
            {
                Text(x, 362, 350, "Connecting your party...", 22, Gold);
                if (Button(x, 466, 352, "Cancel")) { FindAnyObjectByType<ConnectionManager>().RequestShutdown(); busy = 0; }
            }
            else if (page == 0)
            {
                if (Button(x, 342, 352, online.interactable ? "Host as MNKI" : "Signing in...", true)) OpenParty(true);
                if (Button(x, 401, 352, "Join as SWAN")) OpenParty(false);
                Text(x, 450, 365, notice == "" ? "Open parties   /   First available partner" : notice, 15, Mint);
                if (Button(x, 488, 352, "Private party" + (Web ? "" : "  /  LAN"))) page = Web ? 4 : 1;
                if (Button(x, 547, 352, "Settings")) page = 2;
                if (!Web && Button(x, 603, 168, "Exit")) Application.Quit();
                if (!Web && Button(x + 175, 603, 177, "Cinematics")) page = 5;
            }
            else if (page == 5)
            {
                for (int i = 0; i < 5; i++) if (Button(x, 305 + i * 53, 352, Cinema.Label(i))) cinema.Play(i);
                if (Button(x, 570, 352, "Back")) page = 0;
            }
            else if (page == 2)
            {
                Text(x, 332, 350, "Master volume");
                AudioListener.volume = GUI.HorizontalSlider(new Rect(x, 375, 350, 30), AudioListener.volume, 0, 1);
                if (Button(x, 410, 350, Screen.fullScreen ? "Windowed mode" : "Fullscreen")) Screen.fullScreen = !Screen.fullScreen;
                if (Button(x, 532, 350, "Back")) { PlayerPrefs.SetFloat("KingdomVolume", AudioListener.volume); page = 0; }
            }
            else
            {
                Text(x, 311, 355, page == 1 ? "HOST AS MNKI    /    JOIN AS SWAN" : page == 3 ? "DIRECT IP    /    PORT 7777" : "PRIVATE SESSION    /    RELAY", 16, Mint);
                if (page == 1)
                {
                    if (Button(x, 361, 352, online.interactable ? "Online session" : "Signing in...", true) && online.interactable) page = 4;
                    if (Button(x, 426, 352, "Direct IP")) page = 3;
                }
                else
                {
                    if (Button(x, 350, 352, "Host Game", true))
                    {
                        if (page == 3) Direct(true);
                        else if (!online.interactable) notice = "Waiting for sign-in.";
                        else { Invite = ""; busy = Time.time + 60; sessions.CreateSessionRequest("MNKISWAN", true); }
                    }
                    Text(x, 408, 350, page == 3 ? "Host IPv4 address" : "Session code");
                    var rect = new Rect(x, 441, 352, 39);
                    var style = new GUIStyle(GUI.skin.textField) { fontSize = 21, alignment = TextAnchor.MiddleLeft };
                    if (page == 3) address = GUI.TextField(rect, address, 15, style); else code = GUI.TextField(rect, code, 12, style);
                    if (Button(x, 490, 352, "Join Game"))
                    {
                        if (page == 3) { if (System.Net.IPAddress.TryParse(address.Trim(), out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) Direct(false); else notice = "Enter the host IPv4 address."; }
                        else if (code.Trim().Length > 0) { Invite = ""; busy = Time.time + 60; sessions.JoinSessionWithCodeRequest(code.Trim().ToUpperInvariant()); }
                    }
                }
                Text(x, 535, 364, notice, 14, Gold);
                if (Button(x, 560, 352, "Back")) { page = Web || page == 1 ? 0 : 1; notice = ""; }
            }
        }
    }
}
