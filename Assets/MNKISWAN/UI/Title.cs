using UnityEngine;
using UnityEngine.UI;
using Unity.BossRoom.ConnectionManagement;
using Unity.BossRoom.Gameplay.UI;
using static Kingdom.Ink;

namespace Kingdom
{
    internal static class Ink
    {
        public const int Ivory = 0xfff6df, Teal = 0x07091c, Gold = 0xffd18a, Mint = 0x7ff2de;
        public static float Width => Screen.width / Scale;
        public static float Scale => Mathf.Min(Screen.height / 720f, Screen.width / 960f);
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
        public static bool Button(float x, float y, float w, string label, bool main = false, float height = 48)
        {
            var rect = new Rect(x, y, w, height);
            var hover = rect.Contains(Event.current.mousePosition);
            Box(x-1, y-1, w+2, height+2, main ? Gold : 0x666585);
            Box(x, y, w, height, hover ? Mint : main ? Gold : 0x171a39, 1);
            Text(x, y + height/2 - (height>55?18:16), w, label, height>55?22:19, hover || main ? Teal : Ivory, true, true);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }

    public sealed class Title : MonoBehaviour
    {
        SessionUIMediator sessions;
        Button online;
        Camera view; Cinema cinema; static bool introSeen;
        Texture2D mural, shade;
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
            if (host) sessions.CreateSessionRequest("MNKISWAN-Homecoming-2", false);
            else sessions.QuickJoinRequest();
        }
        static bool launched;
        string notice = "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { launched = false; Invite = ""; }
        public static string Invite;
        static bool? phoneDevice;
        public static bool Phone => phoneDevice ??= Application.isMobilePlatform || Flag("-phone");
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
            mural = Resources.Load<Texture2D>("Homecoming");
            shade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++)
                shade.SetPixel(i, 0, new Color(.015f, .02f, .07f, .78f * (1 - Mathf.Pow(i/127f, 3))));
            shade.Apply(false, true);
            view = gameObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Grove.Tint(Teal);
            view.cullingMask = 0;
            gameObject.AddComponent<AudioListener>();
            var theme = gameObject.AddComponent<AudioSource>();
            theme.clip = Resources.Load<AudioClip>("Lanterns");
            theme.loop = true; theme.volume = .46f; theme.Play();
            start = Time.time;
            auto = !launched && (Flag("-kingHost") || Flag("-kingJoin"));
            cinema = gameObject.AddComponent<Cinema>();
            if (Flag("-kingReel")) StartCoroutine(Reel());
            else if (Flag("-kingIntro") && !Web && !auto && !introSeen) { introSeen = true; cinema.Play(0); }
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
        void OnDestroy() { if (shade) Destroy(shade); }
        void CaptureMenu() => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", Flag("-kingHost") ? "Title.png" : "ClientTitle.png"));
        void Update()
        {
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
            GUI.DrawTexture(new Rect(0, 0, Width, 720), mural, ScaleMode.ScaleAndCrop);
            float x = Mathf.Max(32, Width * .065f);
            GUI.DrawTexture(new Rect(0, 0, x + 485, 720), shade);
            for (int i = 0; i < 25; i++)
            {
                float t = Time.time * (5 + i % 6);
                Box((i * 217 + Mathf.Sin(i + t * .07f) * 18 + Width) % Width, 720 - (i * 73 + t) % 720,
                    3, 3, Gold, .52f + .36f * Mathf.Sin(t * .16f));
            }
            if (page != 0) Box(x-18, 294, 388, Phone ? 406 : 355, Teal, .9f);
            Box(x, 80, 102, 2, Gold); Box(x+250, 80, 102, 2, Gold);
            Sigil.Draw(6, x+176, 79, 62, Gold);
            Text(x-10, 108, 372, "MNKISWAN", 51, Ivory, true, true);
            Text(x-8, 184, 368, "H O M E C O M I N G", 21, Gold, true, true);
            Text(x-16, 235, 384, "They took our village while we slept.", 20, Ivory, false, true);
            Text(x-16, 265, 384, "Tonight, we take it back together.", 20, Ivory, false, true);
            if (busy > Time.time)
            {
                Text(x, 362, 350, "Connecting your party...", 22, Gold);
                if (Button(x, 466, 352, "Cancel", false, Phone ? 76 : 48)) { FindAnyObjectByType<ConnectionManager>().RequestShutdown(); busy = 0; }
            }
            else if (page == 0)
            {
                bool phone = Phone;
                float h = phone ? 80 : 48;
                if (Button(x, phone?312:342, 352, online.interactable ? "Host as MNKI" : "Signing in...", true, h)) OpenParty(true);
                if (Button(x, 401, 352, "Join as SWAN",false,h)) OpenParty(false);
                Text(x, phone?483:451, 365, notice == "" ? "Open parties   /   First available partner" : notice, 17, Mint);
                if (Button(x, phone?520:488, 352, "Private party" + (Web ? "" : "  /  LAN"),false,h)) page = Web ? 4 : 1;
                if (Button(x, phone?610:547, 170, "Settings",false,h)) page = 2;
                if (Button(x + 182, phone?610:547, 170, "How to play",false,h)) page = 6;
                if (!Web && Button(x, 603, 168, "Exit")) Application.Quit();
                if (!Web && Button(x + 175, 603, 177, "Cinematics")) page = 5;
            }
            else if (page == 6)
            {
                string[] lines = {
                    "Stay together. Reclaim all seven districts.",
                    "MNKI  /  Spend 25 mana to call two allies.",
                    "Parry a red strike, then counter with Attack.",
                    "SWAN  /  Mark foes so they can fall.",
                    "Use Bond within 12 m to restore 30 mana",
                    "and boost your squad for six seconds.",
                    "Clear each area. Stand in the rings together.",
                    Phone ? "Hold Attack and drag to aim. Tap Lock to track." : "Move with WASD or the stick. Drag to orbit."
                };
                for (int i = 0; i < lines.Length; i++) Text(x, 306 + i*31, 358, lines[i], 17, i == 1 || i == 3 ? Gold : Ivory);
                if (Button(x, 573, 352, "Back", false, Phone ? 72 : 48)) page = 0;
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
                if (Button(x, 410, 350, Screen.fullScreen ? "Windowed mode" : "Fullscreen", false, Phone ? 76 : 48)) Screen.fullScreen = !Screen.fullScreen;
                if (Button(x, 532, 350, "Back", false, Phone ? 76 : 48)) { PlayerPrefs.SetFloat("KingdomVolume", AudioListener.volume); page = 0; }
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
                    if (Button(x, 350, 352, "Host Game", true, Phone ? 68 : 48))
                    {
                        if (page == 3) Direct(true);
                        else if (!online.interactable) notice = "Waiting for sign-in.";
                        else { Invite = ""; busy = Time.time + 60; sessions.CreateSessionRequest("MNKISWAN", true); }
                    }
                    Text(x, Phone ? 421 : 408, 350, page == 3 ? "Host IPv4 address" : "Session code");
                    var rect = new Rect(x, Phone ? 456 : 441, 352, Phone ? 53 : 39);
                    var style = new GUIStyle(GUI.skin.textField) { fontSize = 21, alignment = TextAnchor.MiddleLeft };
                    if (page == 3) address = GUI.TextField(rect, address, 15, style); else code = GUI.TextField(rect, code, 12, style);
                    if (Button(x, Phone ? 519 : 490, 352, "Join Game", false, Phone ? 68 : 48))
                    {
                        if (page == 3) { if (System.Net.IPAddress.TryParse(address.Trim(), out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) Direct(false); else notice = "Enter the host IPv4 address."; }
                        else if (code.Trim().Length > 0) { Invite = ""; busy = Time.time + 60; sessions.JoinSessionWithCodeRequest(code.Trim().ToUpperInvariant()); }
                    }
                }
                Text(x, Phone ? 589 : 535, 364, notice, Phone ? 17 : 14, Gold);
                if (Button(x, Phone ? 618 : 560, 352, "Back", false, Phone ? 68 : 48)) { page = Web || page == 1 ? 0 : 1; notice = ""; }
            }
        }
    }
}
