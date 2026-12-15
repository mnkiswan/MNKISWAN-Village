using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.BossRoom.ConnectionManagement;
using static Kingdom.Hero;
using static Kingdom.Ink;

namespace Kingdom
{
    public sealed partial class Court : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MonkeyKingdom") return;
            var go = new GameObject("Court");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<Court>();
        }

        readonly Defense simulation = new();
        readonly List<ArmyView> units = new();
        Hero local;
        Figure mnki, swan;
        Camera eye;
        AudioSource music;
        AudioClip summonSound, bondSound;
        Transform circle, wardRing;
        float yaw, clock, send, paired, lastLog;
        int queued, phase = -1;
        bool menu, demo, logged; Cinema cinema;
        Vector3 aim;
        bool Both => King && Swan && King.Ready.Value && Swan.Ready.Value;
        void Start()
        {
            foreach (var c in FindObjectsByType<Camera>()) c.enabled = false;
            foreach (var a in FindObjectsByType<AudioListener>()) a.enabled = false;
            TouchMode = Title.Phone;
            cinema = gameObject.AddComponent<Cinema>();
            // Match the simulation cadence to the network tick.
            Time.fixedDeltaTime = 1f / 30f;
            eye = Grove.Build(true);
            BuildVillage();
            eye.transform.position = new Vector3(0, 5, -14);
            eye.transform.LookAt(Vector3.up);
            summonSound = Resources.Load<AudioClip>("Call");
            bondSound = Resources.Load<AudioClip>("Bond");
            music = gameObject.AddComponent<AudioSource>(); music.volume = .48f;
            mnki = new Figure("MNKI", Defense.Start, 0);
            swan = new Figure("SWAN", Defense.Start + new Vector3(2, 2.4f, 0), 1);
            partnerSkin = swan.Root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            wardRing = Grove.Node("King's ward", transform, Vector3.zero);
            Grove.Ring(wardRing, 1.45f, Mint, .12f);
            Grove.Ring(wardRing, 1.65f, Gold, .05f);
            wardRing.gameObject.SetActive(false);
            circle = Grove.Node("Ability", transform, Vector3.zero);
            Grove.Ring(circle, 1, Mint, .045f); circle.gameObject.SetActive(false);
            for (int i = 0; i < 5; i++)
            {
                var villager = new Figure("Villager", Defense.Start + new Vector3((i - 2) * 1.06f, 0, -4), 4);
                villager.Root.SetParent(village, true); villager.Root.Rotate(0, (2 - i) * 13, 0);
            }
            demo = Title.Flag("-kingDemo") || Title.Flag("-kingWatch"); if (Title.Flag("-kingDemo")) StartCoroutine(Record());
            Debug.Log("KINGDOM court rendered locally");
            if (demo && Title.Flag("-kingOnline") && Title.Flag("-kingHost"))
                InvokeRepeating(nameof(ShareTestCode), .5f, 1);
        }

        void ShareTestCode()
        {
            if (string.IsNullOrEmpty(Title.Invite)) return;
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "..", "Session.tmp"), Title.Invite.Split(' ')[^1]);
            CancelInvoke(nameof(ShareTestCode));
        }
        void Update()
        {
            SelectControls();
            clock += Time.deltaTime;
            if (cinema.Busy) return;
            if (Input.GetKeyDown(KeyCode.Escape)) menu = !menu;
            if (!local || !local.IsSpawned)
            {
                local = King && King.IsOwner ? King : Swan && Swan.IsOwner ? Swan : null;
                if (!local) return;
                aim = local.Position.Value;
            }
            if (!King) return;
            if (shownRound != King.Round.Value) ResetView();
            if (King && Swan) paired += Time.deltaTime; else paired = 0;
            if (!local.Ready.Value && (Input.GetKeyDown(KeyCode.Return) || demo && paired > 2.5f)) local.ReadyRpc();
            if (phase != King.Phase.Value)
            {
                phase = King.Phase.Value;
                Debug.Log($"KINGDOM phase={phase} role={local.name} objectives={King.Defeated.Value}");
                if (phase >= 3) { finale = Defense.Flat(King.Position.Value); circle.gameObject.SetActive(false); }
                if (phase == 3) ShowPetals();
                if (phase == 1 && !music.isPlaying || phase >= 3)
                {
                    music.Stop(); music.loop = phase == 1;
                    music.clip = phase == 1 ? KingdomArt.Art.battle : phase == 3 ? KingdomArt.Art.win : null;
                    if (music.clip) music.Play();
                }
            }
            if (!Both || phase < 1 || phase >= 3) return;
            if (!menu && !TouchMode && Input.GetMouseButton(1)) yaw += Input.GetAxisRaw("Mouse X") * 3;
            bool air = local.Flying;
            if (!menu && !air) GroundView();
            Vector3 move = new Vector3(Axis(KeyCode.D, KeyCode.A), air ? Axis(KeyCode.Space, KeyCode.LeftControl) : 0, Axis(KeyCode.W, KeyCode.S));
            move = Quaternion.Euler(0, yaw, 0) * move;
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.Q)) queued |= 2;
            if (Input.GetKeyDown(air ? KeyCode.E : KeyCode.Space)) queued |= 8; if (!air && Input.GetKeyDown(KeyCode.E)) queued |= 4;
            if (Input.GetKeyDown(KeyCode.R)) queued |= 16;
            if (Input.GetKeyDown(KeyCode.G)) queued |= air ? 4 : 32;
            if (air && Input.GetKeyDown(KeyCode.T)) queued |= 32;
            if (Input.GetKeyDown(KeyCode.V)) queued |= 128;
            if (Input.GetKeyDown(KeyCode.X)) queued |= 256;
            if (Input.GetKeyDown(KeyCode.C)) queued |= 64;
            if ((!TouchMode && Input.GetMouseButton(0)) || Input.GetKey(KeyCode.F)) queued |= 1;
            if (TouchMode && !menu) TouchInput(ref move, air);
            if (demo) DemoInput(ref move);
            if (Time.time >= send || (queued & 510) != 0)
            {
                if (!menu && (queued & 510) != 0) local.SkillRpc(queued);
                local.SteerRpc(menu ? Vector3.zero : move, menu ? 0 : queued);
                send = Time.time + .04f; queued = 0;
            }
            if (demo && clock > lastLog + 4)
            {
                lastLog = clock;
                Debug.Log($"KINGDOM {phase} t={King.TimeInBattle.Value:F1} ground={King.Position.Value} air={Swan.Position.Value} enemies down={King.Defeated.Value} sector={King.Sector.Value} hp={King.Health.Value}/{Swan.Health.Value} rally={King.Command.Value} actions={King.Action.Value}/{Swan.Action.Value}");
            }
        }
        static int Axis(KeyCode pos, KeyCode neg) => (Input.GetKey(pos) ? 1 : 0) - (Input.GetKey(neg) ? 1 : 0);

        void FixedUpdate()
        {
            if (King && King.IsServer) simulation.Tick(Time.fixedDeltaTime);
        }

        void Follow(Figure actor, Vector3 target, bool turn = true)
        {
            var t = actor.Root;
            var offset = target - t.position;
            t.position = Vector3.Lerp(t.position, target, 1 - Mathf.Exp(-18 * Time.deltaTime));
            if (turn && Defense.Flat(offset).sqrMagnitude > .003f)
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(Defense.Flat(offset)), Time.deltaTime * 12);
            actor.Pose(Mathf.Clamp01(offset.magnitude * 3), phase == 3);
        }

        void Present(Hero h, Figure f)
        {
            f.Root.gameObject.SetActive(h && h.IsSpawned);
            if (!h) return;
            if (phase >= 3)
            {
                f.Root.rotation = Quaternion.Euler(0, 180, 0);
                if (phase==3)
                {
                    f.Root.position=finale+Vector3.right*(h.Flying?1.02f:-1.02f);
                    f.Pose(0,true);
                }
                else Follow(f,finale+new Vector3(h.Flying?1.24f:-1.24f,h.Flying?.65f:0,0),false);
                return;
            }
            bool strafe = !h.Flying && local == King && HasLock;
            Follow(f, h.Position.Value, !strafe && (h.Flying || clock >= facingUntil));
            if (strafe)
            {
                var look = Defense.Flat(King.Units[locked].Point - h.Position.Value);
                if (look.sqrMagnitude > .04f)
                    f.Root.rotation = Quaternion.Slerp(f.Root.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-20 * Time.deltaTime));
            }
            if (h.Action.Value == f.action) return;
            f.action = h.Action.Value;
            int kind = f.action % 10;
            if (kind==9)
            {
                Spell.Cast(h.Position.Value,h.Focus.Value,h.Flying,true);
                if (!h.Flying)
                {
                    Spell.Cast(Swan.Position.Value,King.Position.Value,true,false);
                    ArmyView.Fx(4,h.Focus.Value+Vector3.up,.75f,3);
                    music.PlayOneShot(bondSound);
                }
            }
            if (kind == 1 || kind == 4 || kind == 5 || kind == 6)
            {
                if (!h.Flying) facingUntil = clock + .36f;
                var dir = Defense.Flat(h.Focus.Value - h.Position.Value);
                if (dir.sqrMagnitude > .01f) f.Root.rotation = Quaternion.LookRotation(dir);
                if (kind==6 && h.Flying) Spell.Gale(h.Position.Value);
                else if (kind != 6) Spell.Cast(h.Position.Value, h.Focus.Value, h.Flying, kind != 1);
            }
            ArmyView.Fx(h.Flying ? (kind == 1 ? 1 : 11) : kind == 1 ? 0 : 12, Defense.Flat(h.Position.Value) + Vector3.up * .25f, .86f, 1.3f);
            if (kind == 7)
            {
                music.PlayOneShot(h.Flying ? bondSound : summonSound);
                Spell.Cast(h.Position.Value, King.Position.Value, true, true);
            }
            else if (h.Flying && (kind==1 || kind==4 || kind==6))
                music.PlayOneShot(kind==1 ? KingdomArt.Art.strike : KingdomArt.Art.dash,kind==1?.34f:.72f);
            else music.PlayOneShot(h.Flying ? KingdomArt.Art.heal : kind == 1 ? KingdomArt.Art.strike : KingdomArt.Art.dash, .75f);
            if (h.Flying && kind == 2)
            {
                circle.gameObject.SetActive(true); circle.position = Defense.Flat(h.Position.Value) + Vector3.up * .1f;
                circle.localScale = Vector3.one * (h.Flying ? 8 : 3.3f);
                CancelInvoke(nameof(HideRing)); Invoke(nameof(HideRing), .35f);
            }
        }
        void ShowPetals()
        {
            if (!petals) petals = gameObject.AddComponent<ParticleSystem>();
            var burst = petals;
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = burst.main;
            main.startSize = .057f; main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI);
            main.startLifetime = 4;
            main.startSpeed = .7f;
            main.gravityModifier = .19f;
            main.startColor = new ParticleSystem.MinMaxGradient(Grove.Tint(Gold), Grove.Tint(0xff7147));
            var emission = burst.emission; emission.rateOverTime = 24;
            var shape = burst.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(11, 1, 6);
            shape.position = finale + new Vector3(0, 5, 0);
            var renderer = burst.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = KingdomArt.Art.paint; var tint = new MaterialPropertyBlock(); tint.SetColor("_BaseColor", Grove.Tint(Gold)); renderer.SetPropertyBlock(tint);
            burst.Play();
        }
        void HideRing() => circle.gameObject.SetActive(false);

        void LateUpdate()
        {
            if (!eye || !local || !King) return;
            if (shownRound != King.Round.Value) return;
            Present(King, mnki); Present(Swan, swan);
            wardRing.gameObject.SetActive(phase < 3 && King.WardUntil.Value > King.TimeInBattle.Value);
            wardRing.position = mnki.Root.position + Vector3.up * (.2f + .12f * Mathf.Sin(clock * 5));
            for (int i = 0; i < King.Units.Count; i++)
            {
                var u = King.Units[i];
                if (units.Count == i) units.Add(null);
                if (units[i] == null)
                {
                    if (u.HP <= 0) continue;
                    units[i] = new ArmyView(u, i >= 4 && i < Defense.Patrol);
                    if (i < Defense.Patrol) ArmyView.Fx(11, u.Point, .7f, 1.5f);
                }
                units[i].Render(u, King.TimeInBattle.Value, eye, music);
                if (u.HP <= 0) { units[i] = null; continue; }
                if (phase >= 3 && units[i].Root)
                {
                    if (i >= Defense.Patrol) units[i].Root.gameObject.SetActive(false);
                    else
                    {
                        units[i].Root.position = finale + new Vector3((i % 4 - 1.5f) * 2.4f, 0, 2.6f + (i / 4) * 2);
                        units[i].Root.rotation = Quaternion.Euler(0, 180, 0);
                    }
                }
            }
            Frame();
            if (!logged && Swan && paired > 1)
            {
                logged = true;
                Debug.Log($"KINGDOM owner={local.OwnerClientId} listeners={FindObjectsByType<AudioListener>().Length} camera={eye.transform.position} MNKI={eye.WorldToViewportPoint(mnki.Root.position + Vector3.up)} SWAN={eye.WorldToViewportPoint(swan.Root.position + Vector3.up)}");
            }
        }
        int shownRound;
        ParticleSystem petals;
        void ResetView()
        {
            shownRound = King.Round.Value;
            foreach (var u in units) u?.Release();
            units.Clear();
            phase = chapter = sector = -1;
            queued = 0;
            menu = false;
            ClearTouches(); locked = -1;
            stick = Vector2.zero;
            yaw = pitch = facingUntil = 0;
            aim = local.Position.Value;
            mnki.Root.position = King.Position.Value;
            if (Swan) swan.Root.position = Swan.Position.Value;
            mnki.Root.rotation = swan.Root.rotation = Quaternion.identity;
            mnki.action = swan.action = 0;
            if (petals) petals.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            CancelInvoke(nameof(HideRing));
            HideRing();
            music.Stop();
        }

        void ReplayButton(float x, float y, int choice, string label)
        {
            bool selected = local.ReplayVote.Value == choice;
            var other = local.Flying ? King : Swan;
            bool partner = other && other.ReplayVote.Value == choice;
            if (Button(x, y, 322, selected ? "Voted  /  Cancel" : partner ? "Accept " + label : label, partner || selected || choice==3, TouchMode ? 76 : 48))
                local.ReplayRpc(selected ? 0 : choice, King.Round.Value);
        }

        void Leave() => FindAnyObjectByType<ConnectionManager>().RequestShutdown();

        void OnGUI()
        {
            if (Event.current.type == EventType.Layout) return;
            Begin(); if (cinema && cinema.Busy) { cinema.Draw(); return; }
            float mid = Width / 2;
            if (menu || !local || !King)
            {
                Panel(mid - 187, TouchMode ? 208 : 258, 374, TouchMode ? 368 : 278);
                Text(mid - 160, TouchMode ? 226 : 280, 320, menu ? "Party menu" : "Connecting...", 24, Gold, true, true);
                if (menu && Button(mid - 155, TouchMode ? 287 : 338, 310, "Resume", true, TouchMode ? 76 : 48)) menu = false;
                if (Both && phase > 0) ReplayButton(mid - 161, TouchMode ? 377 : 397, 2, "Restart game");
                if (Button(mid - 155, TouchMode ? 467 : 456, 310, "Return to menu", false, TouchMode ? 76 : 48)) Leave();
                return;
            }
            if (phase >= 3)
            {
                Panel(mid - 332, 25, 664, 112);
                Icon(phase==3?15:13,mid-272,79,66);
                Icon(phase==3?15:13,mid+272,79,66);
                Text(mid - 320, 38, 640, phase == 3 ? "Village reclaimed" : "Party defeated", 34, Gold, true, true);
                Text(mid - 320, 95, 640, phase == 3 ? "SWAN    “We can go home.”      MNKI    “I was home with you.”" : "Regroup and try again together.", 18, Ivory, false, true);
                Panel(mid - 350, TouchMode ? 476 : 527, 700, TouchMode ? 225 : 170);
                Text(mid-340,TouchMode ? 482 : 534,680, Both ? "Choose together to keep your party" : "Waiting for your partner", 19, Ivory, false, true);
                if (Both)
                {
                    if (phase == 4) ReplayButton(mid - 331, TouchMode ? 521 : 573, 1, "Retry area");
                    else ReplayButton(mid - 331, TouchMode ? 521 : 573, 3,
                        "Challenge " + Mathf.Min(10,King.Tier.Value+1));
                    ReplayButton(mid + 9, TouchMode ? 521 : 573, 2, "Restart game");
                }
                if (Button(mid - 161, TouchMode ? 611 : 633, 322, "Return to menu", false, TouchMode ? 76 : 48)) Leave();
                return;
            }
            bool air = local.Flying;
            if (TouchMode && Button(Width-150, 208, 130, "Menu", false, 80))
            {
                menu=true;
                ClearTouches();
            }
            if (!Both || phase == 0)
            {
                Panel(mid - 330, 22, 660, 86);
                Text(mid - 320, 28, 640, "MNKISWAN   /   " + (Swan ? "Party assembled" : "Waiting for SWAN"), 23, Gold, true, true);
                Text(mid - 320, 69, 640, string.IsNullOrEmpty(Title.Invite) ? "Preparing your session" : Title.Invite + (TouchMode ? "" : "      •      ESC   Leave"), 16, Ivory, false, true);
                Panel(mid - 411, 520, 822, 192);
                Portrait(false,mid-377,543,60);
                Portrait(true,mid+16,543,60);
                Text(mid - 302, 540, 295, "MNKI    /    " + (King.Ready.Value ? "READY" : "GROUND"), 20, Gold, true);
                Text(mid + 91, 540, 295, "SWAN    /    " + (Swan && Swan.Ready.Value ? "READY" : "AIR"), 20, Mint, true);
                Text(mid - 302, 578, 295, "Summon allies. Strike marked foes.", 17);
                Text(mid + 91, 578, 295, "Attack to mark. Gale pushes back.", 17);
                if (!local.Ready.Value)
                {
                    if (Button(mid - 172, 625, 344, air ? "Ready as SWAN" : "Ready as MNKI", true, TouchMode ? 76 : 48)) local.ReadyRpc();
                }
                else Text(mid - 300, 628, 600, "Ready  /  Waiting for your partner", 19, Mint, false, true);
                return;
            }
            if (Event.current.type != EventType.Repaint && King.ReplayVote.Value!=2 && Swan.ReplayVote.Value!=2) return;
            Hero partner=air?King:Swan;
            Panel(8,10,282,164);
            Panel(Width-290,10,282,164);
            Portrait(air,34,28,62);
            Portrait(!air,Width-96,28,62);
            Text(109,23,156,(air?"SWAN":"MNKI")+"   "+local.Health.Value,21,Gold,true,true);
            Text(Width-265,23,156,(air?"MNKI":"SWAN")+"   "+partner.Health.Value,21,Ivory,true,true);
            Gauge(110,61,154,17,local.Health.Value,0xf33e51);
            Gauge(Width-264,61,154,17,partner.Health.Value,0xf33e51);
            Text(34,92,135,$"Stamina  {(int)King.Stamina.Value}",TouchMode?18:16,Mint);
            Gauge(162,101,102,12,King.Stamina.Value,0x20cc97);
            Text(Width-264,78,154,$"{Defense.Range(partner.Position.Value,local.Position.Value):F0} m",18,Ivory,false,true);
            float objectiveWidth=Mathf.Min(468,Width-586);
            Panel(mid-objectiveWidth/2,10,objectiveWidth,99);
            var position = local.Position.Value;
            int nearest = Defense.Nearest(position, 300);
            if (!air && HasLock) nearest = locked;
            var waypoint = nearest < 0 ? Defense.Shrine : King.Units[nearest].Point;
            var bearing = Defense.Toward(position, waypoint);
            float angle = Mathf.DeltaAngle(yaw, Mathf.Atan2(bearing.x, bearing.z) * Mathf.Rad2Deg);
            string turn = Mathf.Abs(angle) < 35 ? "Ahead" : Mathf.Abs(angle) > 140 ? "Behind" : angle > 0 ? "Right" : "Left";
            Text(mid - 205, 28, 410, $"{King.Sector.Value + 1}  /  {Defense.Names.Length}    {Defense.Names[King.Sector.Value]}", 22, Gold, true, true);
            string status = phase == 2 ? $"Hold together   {King.Progress.Value:P0}" : $"{King.Units.Count - Defense.Patrol - King.Defeated.Value} remaining";
            if (King.Tier.Value>0) status="Tier "+King.Tier.Value+"   "+(phase==2 ? $"{King.Progress.Value:P0}" : $"{King.Units.Count-Defense.Patrol-King.Defeated.Value} left");
            Text(mid - 205, 66, 410, $"{status}     /     {turn}  {Defense.Range(position, waypoint):F0} m", TouchMode ? 20 : 17, Ivory, false, true);
            for (int i = 0; i < Mathf.Min(units.Count, King.Units.Count); i++)
            {
                var u = King.Units[i];
                if (u.HP <= 0 || units[i] == null || !units[i].Root) continue;
                float health = (float)u.HP / Defense.MaxHP(u.Type);
                if (u.Type == 6)
                {
                    Panel(mid - 175, 110, 350, 27); Gauge(mid-170,133,340,11,100*health,0xff623e);
                    Text(mid - 170, 109, 340, u.Impact > 0 ? "DODGE THE SLAM" : $"CROWN GUARD    {u.HP}", 15, Gold, true, true);
                }
                var p = eye.WorldToViewportPoint(units[i].Root.position + Vector3.up * units[i].Height);
                if (p.z <= 0 || p.z > 30) continue;
                float x = p.x * Width - 25, y = (1 - p.y) * 720;
                if (!air && i == locked && p.x > 0 && p.x < 1)
                    Icon(7, x+25, Mathf.Clamp(y-15,TouchMode && Width<1250 && (King.TimeInBattle.Value-lineAt<4.6f || King.Health.Value<32 || Swan.Health.Value<32) ? 235 : 150,530), 36);
                if (y < 145 || y > 565 || (!TouchMode || Width<1250) && King.TimeInBattle.Value-lineAt<4.6f && y<219) continue;
                Box(x, y, 50, 6); Box(x, y, 50 * health, 6, i < Defense.Patrol ? Mint : u.Mark > 0 ? Gold : 0xe45343);
            }
            Deck(air, mid);
            if (phase==1 && (King.DuetUntil.Value>King.TimeInBattle.Value || Swan.DuetUntil.Value>King.TimeInBattle.Value))
            {
                Panel(mid-174,145,348,48);
                Text(mid-159,152,318,Defense.Range(King.Position.Value,Swan.Position.Value)>12 ? "Duet   /   Move closer" :
                     Defense.Nearest(King.Position.Value,14)<0 ? "Duet   /   Approach enemies" :
                     local.DuetUntil.Value>King.TimeInBattle.Value ? "Duet   /   Waiting for partner" : "Join Duet now!",19,Gold,false,true);
            }
            if (King.ReplayVote.Value == 2 || Swan.ReplayVote.Value == 2)
                ReplayButton(mid-161, 222, 2, "Restart game");
        }
    }
}
