using UnityEngine;

using static Kingdom.Hero;

namespace Kingdom
{
    // Only the host ticks this simulation. Clients send intent, never hits or positions.
    internal sealed class Defense
    {
        public static readonly Vector3 Start = new(33, 0, -9);
        static readonly Vector3[] Gates = { new(34, 0, 9), new(34, 0, 37), new(34, 0, 68), new(34, 0, 100), new(28, 0, 132), new(40, 0, 166), new(34, 0, 201) };
        public static readonly string[] Names = { "Orchard Lane", "Lantern Market", "Lotus Bridge", "Blossom Square", "Jade Gardens", "Sunset Pass", "Crown Citadel" };
        public static Vector3 Shrine => Gates[King.Sector.Value];
        static readonly int[] Counts = { 6, 8, 8, 7, 9, 10, 6 };
        static readonly Vector3[] Formation = { new(-2, 0, 2), new(-3, 0, -2), new(2, 0, 2), new(3, 0, -2), new(2, 0, 3), new(4, 0, -3), new(-3, 0, 3), new(-4, 0, -3) };
        public const int Patrol = 8;
        float elapsed;
        // Fallen fighters retain stable network indices but leave the simulation.
        static int First => Starts[King.Sector.Value];
        static readonly int[] Starts = BuildStarts();
        static int[] BuildStarts()
        {
            var offsets = new int[Counts.Length];
            offsets[0] = Patrol;
            for (int i = 1; i < offsets.Length; i++) offsets[i] = offsets[i - 1] + Counts[i - 1];
            return offsets;
        }
        bool resumed, reinforcements;
        static readonly int[] Health = { 1200, 900, 1000, 800, 15, 100, 500 };
        static readonly float[] Reach = { 2, 10, 2, 10, 2, 8, 4.5f };
        static readonly int[] Power = { 10, 15, 15, 6, 15, 15, 30 };
        public static int MaxHP(int type)
        {
            int hp = Health[type];
            if (type<4) return Mathf.Max(1,hp/8);
            int basis=type==4 ? hp*3 : type==6 ? hp*2 : hp;
            return basis + basis*King.Tier.Value/4;
        }
        // The route stays open down the centre. Taper to the rails before the river.
        public static Vector3 Ground(Vector3 p)
        {
            float z = Mathf.Clamp(p.z, -15, 214);
            float width = 6.3f + Mathf.Clamp((Mathf.Abs(z - 64) - 10) * .55f, 0, 2.5f);
            width += Mathf.Clamp((z - 83) * .35f, 0, 3);
            return new Vector3(Mathf.Clamp(p.x, 34 - width, 34 + width), 0, z);
        }
        public static Vector3 Toward(Vector3 p, Vector3 goal) => (Ground(goal) - Ground(p)).normalized;
        static Vector3 Walk(Vector3 p, Vector3 step) => Ground(p + step);
        void Spawn(int type, Vector3 p)
        {
            King.Units.Add(new Fighter { Point = Ground(p), Type = type, HP = MaxHP(type), Next = elapsed + .75f });
        }
        void Enter(int sector)
        {
            King.Sector.Value = sector;
            King.Phase.Value = 1;
            King.Progress.Value = 0;
            foreach (var h in new[] { King, Swan }) h.Health.Value = Mathf.Min(100, h.Health.Value + 25);
            for (int i = 0; i < Counts[sector]; i++)
            {
                float a = i * 2.4f;
                Spawn(sector == Gates.Length - 1 && i == 0 ? 6 : i % 3 == 2 ? 5 : 4, Shrine + new Vector3(Mathf.Cos(a) * 4, 0, Mathf.Sin(a) * 4));
            }
            Debug.Log("KINGDOM enter " + Names[sector]);
        }

        public static Vector3 Flat(Vector3 p) => new(p.x, 0, p.z);
        public static float Range(Vector3 a, Vector3 b) => Flat(a - b).magnitude;

        public static int Nearest(Vector3 p, float radius, bool preferUnmarked = false, bool preferMarked = false)
        {
            int result = -1;
            float best = float.PositiveInfinity;
            for (int i = First; i < King.Units.Count; i++)
            {
                var u = King.Units[i];
                float d = Range(u.Point, p);
                if (u.HP <= 0 || d > radius) continue;
                if ((preferUnmarked && u.Mark > 0) || (preferMarked && u.Mark <= 0)) d += 50;
                if (d < best) { result = i; best = d; }
            }
            return result;
        }

        // Retain the two spawned players, their ownership and the Relay connection.
        // A checkpoint retry keeps earlier victories and respawns the current wave.
        void Replay(int sector)
        {
            elapsed = 0;
            reinforcements = false;
            resumed = true;
            King.Command.Value = 0;
            King.TimeInBattle.Value = 0;
            King.Defeated.Value = Starts[sector] - Patrol;
            while (King.Units.Count > Starts[sector]) King.Units.RemoveAt(King.Units.Count - 1);
            var origin = sector == 0 ? Start : Gates[sector - 1];
            for (int i=0; i<Patrol; i++)
                King.Units[i] = new Fighter { Point = origin, Type = i % 4 };
            foreach (var h in new[] {King, Swan})
            {
                h.Position.Value = origin + (h.Flying ? new Vector3(2,2.4f,0) : Vector3.zero);
                h.Health.Value = 100;
                h.Stamina.Value = 100;
                h.Mana.Value = 75;
                h.ReplayVote.Value = h.Action.Value = 0;
                h.Focus.Value = h.Move = h.Dash = Vector3.zero;
                h.SpecialReady.Value = h.GuardUntil.Value = h.WardUntil.Value = h.WardReady.Value = 0;
                h.RiposteUntil.Value = h.CallReady.Value = h.BondUntil.Value = h.Cooldown.Value = 0;
                h.RecoverAt = h.HeavyAt = h.ParryReady = h.LeapUntil = h.AttackAt = h.DodgeUntil = h.SkillAt = 0;
                h.GaleReady.Value = h.DuetUntil.Value = h.DuetReady.Value = h.MobilityReady.Value = h.JumpUntil = 0;
                h.Combo = h.Buttons = h.Pending = 0;
                h.LockedEnemy = -1;
            }
            Enter(sector);
            King.Round.Value++;
            Debug.Log($"KINGDOM replay round={King.Round.Value} sector={sector}");
        }

        public void Tick(float dt)
        {
            if (!King || !King.IsServer || !King.IsSpawned) return;
            if (!Swan || !Swan.IsSpawned || !Swan.Ready.Value || !King.Ready.Value)
            {
                resumed = false;
                return;
            }
            int vote = King.ReplayVote.Value;
            if (vote != 0 && Swan.ReplayVote.Value == vote)
            {
                if (vote==3 && King.Phase.Value==3) King.Tier.Value=Mathf.Min(10,King.Tier.Value+1);
                else if (vote==2) King.Tier.Value=0;
                Replay(vote == 1 ? King.Sector.Value : 0);
                return;
            }
            if (King.Phase.Value >= 3) return;
            if (!resumed)
            {
                resumed = true;
                Debug.Log("KINGDOM both roles ready, host simulation active");
                if (King.Phase.Value == 0)
                {
                    for (int i = 0; i < Patrol; i++)
                        King.Units.Add(new Fighter { Point = Start, Type = i % 4 });
                    Enter(0);
                }
            }
            elapsed += dt;
            King.TimeInBattle.Value = elapsed;
            Together();
            StepHero(King, dt);
            StepHero(Swan, dt);
            for (int i = 0; i < Patrol; i++) StepUnit(i, dt);
            for (int i = First; i < King.Units.Count; i++) StepUnit(i, dt);
            if (King.Health.Value <= 0 || Swan.Health.Value <= 0)
            {
                King.Phase.Value = 4;
                return;
            }
            if (King.Defeated.Value == King.Units.Count - Patrol)
            {
                King.Phase.Value = 2;
                bool together = Range(King.Position.Value, Shrine) < 3.5f && Range(Swan.Position.Value, Shrine) < 3.5f;
                King.Progress.Value = Mathf.Clamp01(King.Progress.Value + (together ? dt / 2.5f : -dt / 4));
                if (King.Progress.Value >= 1)
                {
                    if (King.Sector.Value == Gates.Length - 1) King.Phase.Value = 3;
                    else Enter(King.Sector.Value + 1);
                }
            }
        }

        bool Spend(Hero h, int cost)
        {
            if (h.Stamina.Value < cost) return false;
            h.Stamina.Value -= cost;
            h.RecoverAt = elapsed + .65f;
            return true;
        }

        // Each pair shares a class. The second row holds their partners.
        // Recasting after casualties restores only the missing defenders.
        void Call(Hero h, Vector3 p)
        {
            if (elapsed < h.CallReady.Value) return;
            if (h.Flying)
            {
                if (Range(King.Position.Value, p) > 12) return;
                King.Mana.Value = Mathf.Min(100, King.Mana.Value + 30);
                King.BondUntil.Value = elapsed + 6;
                h.CallReady.Value = elapsed + 14;
                h.Animate(7);
                return;
            }
            for (int type = 0; type < 4; type++)
            {
                if (King.Units[type].HP > 0 && King.Units[type + 4].HP > 0) continue;
                if (h.Mana.Value < 25) return;
                h.Mana.Value -= 25;
                h.CallReady.Value = elapsed + 1.2f;
                for (int slot = type; slot < Patrol; slot += 4)
                    if (King.Units[slot].HP == 0)
                        King.Units[slot] = new Fighter { Type = type, HP = MaxHP(type),
                            Point = Ground(p + Formation[slot]), Next = elapsed + .4f };
                h.Animate(7);
                return;
            }
        }

        static int SwordTarget(Vector3 p, float reach)
        {
            int i = King.LockedEnemy;
            if (i >= First && i < King.Units.Count && King.Units[i].HP > 0 &&
                Range(p, King.Units[i].Point) <= reach) return i;
            return Nearest(p, reach);
        }

        // A second player confirms the cast within five seconds. The host
        // resolves both gestures on one tick, including the shared cooldown.
        void Together()
        {
            if (King.Phase.Value!=1 || elapsed<King.DuetReady.Value) return;
            if ((King.Pending&128)!=0) King.DuetUntil.Value=elapsed+5;
            if ((Swan.Pending&128)!=0) Swan.DuetUntil.Value=elapsed+5;
            if (King.DuetUntil.Value<=elapsed || Swan.DuetUntil.Value<=elapsed ||
                Range(King.Position.Value,Swan.Position.Value)>12 || King.LeapUntil>0 || King.HeavyAt>0) return;
            int target=Nearest(King.Position.Value,14);
            if (target<0) return;
            var center=King.Units[target].Point;
            foreach (var hero in new[]{King,Swan})
            {
                hero.DuetUntil.Value=0;
                hero.DuetReady.Value=elapsed+26;
                hero.Health.Value=Mathf.Min(100,hero.Health.Value+20);
                hero.Focus.Value=center;
                hero.Pending=0;
                hero.AttackAt=elapsed+.85f;
                hero.Animate(9);
            }
            King.WardUntil.Value=Mathf.Max(King.WardUntil.Value,elapsed+1.3f);
            for (int i=First;i<King.Units.Count;i++)
            {
                var u=King.Units[i];
                if (u.HP<=0 || Range(center,u.Point)>7) continue;
                u.Mark=8;
                King.Units[i]=u;
                Hit(i,90);
            }
            Debug.Log("KINGDOM duet");
        }

        void StepHero(Hero h, float dt)
        {
            if (Time.time - h.LastInput > .35f) { h.Move = Vector3.zero; h.Buttons = h.Pending = 0; }
            var p = h.Position.Value;
            bool air = h.Flying;
            if ((h.Pending&256)!=0 && elapsed>=h.MobilityReady.Value && h.HeavyAt<=0 &&
                h.LeapUntil<=0 && elapsed>=h.DodgeUntil && (air || Spend(h,12)))
            {
                h.Pending=0;
                h.MobilityReady.Value=elapsed+(air?2.2f:1.05f);
                h.AttackAt=elapsed+(air?.32f:.48f);
                if (air)
                {
                    h.DodgeUntil=elapsed+.29f;
                    h.Dash=Flat(h.Move).sqrMagnitude>.01f?Flat(h.Move).normalized:Vector3.back;
                }
                else h.JumpUntil=elapsed+.54f;
                h.Animate(8);
            }
            if (!air) h.Mana.Value = Mathf.Min(100, h.Mana.Value + dt * 1.25f);
            if ((h.Pending & 64) != 0 && h.LeapUntil <= 0 && h.HeavyAt <= 0)
            {
                Call(h, p);
                h.Pending &= ~64;
            }
            if (!air)
            {
                if (elapsed >= h.RecoverAt) h.Stamina.Value = Mathf.Min(100, h.Stamina.Value + 27 * dt);
                if (h.HeavyAt > 0 && elapsed >= h.HeavyAt)
                {
                    h.HeavyAt = 0;
                    Sweep(p, 5, 62);
                    h.Animate(4);
                }
                if (h.HeavyAt > 0 || elapsed < h.JumpUntil || elapsed < h.DodgeUntil || elapsed < h.GuardUntil.Value) h.Pending &= 4;
                else if (elapsed < h.AttackAt) h.Pending &= 22;
                if ((h.Pending & 16) != 0 && elapsed >= h.ParryReady && Spend(h, 12))
                {
                    h.GuardUntil.Value = elapsed + .32f;
                    h.AttackAt = elapsed + .32f;
                    h.ParryReady = elapsed + .85f;
                    h.Animate(3);
                    h.Pending = 0;
                }
                else if ((h.Pending & 32) != 0 && SwordTarget(p, 6) >= 0 && Spend(h, 30))
                {
                    h.Focus.Value = King.Units[SwordTarget(p, 6)].Point;
                    h.HeavyAt = elapsed + .46f;
                    h.AttackAt = elapsed + .96f;
                    h.Animate(6);
                    h.Pending = 0;
                }
            }
            else if ((h.Pending & 16) != 0 && elapsed >= h.WardReady.Value)
            {
                King.WardUntil.Value = elapsed + 4;
                h.WardReady.Value = elapsed + 13;
                h.Animate(2);
            }
            if ((h.Pending & 2) != 0 && elapsed >= h.SkillAt && (air || Spend(h, 22)))
            {
                h.SkillAt = elapsed + (air ? 6 : .72f);
                if (air)
                {
                    foreach (var friend in new[] { King, Swan })
                        if (Range(friend.Position.Value, p) < 8) friend.Health.Value = Mathf.Min(100, friend.Health.Value + 30);
                    for (int j = 0; j < King.Units.Count; j++)
                    {
                        var u = King.Units[j];
                        if (Range(p, u.Point) > 8) continue;
                        if (u.HP <= 0) continue; if (j < Patrol) u.HP = Mathf.Min(MaxHP(u.Type), u.HP + 40);
                        else u.Mark = 5;
                        King.Units[j] = u;
                    }
                }
                else
                {
                    h.Pending = 0;
                    h.DodgeUntil = elapsed + .29f;
                    h.Dash = h.Move.sqrMagnitude > .01f ? h.Move.normalized : Vector3.back;
                }
                h.Animate(2); h.AttackAt = Mathf.Max(h.AttackAt, elapsed + .34f);
            }
            h.Cooldown.Value = Mathf.Max(0, h.SkillAt - elapsed);
            if ((h.Pending & 4) != 0)
            {
                King.Command.Value = 1 - King.Command.Value;
                h.Animate(3);
            }
            // SWAN uses the heavy-attack input for a close-range wing blast.
            if (air && (h.Pending&32)!=0 && elapsed>=h.GaleReady.Value &&
                elapsed>=h.DodgeUntil && King.Phase.Value==1 && Nearest(p,8)>=0)
            {
                for (int i=First;i<King.Units.Count;i++)
                {
                    var foe=King.Units[i];
                    if (foe.HP<=0 || Range(p,foe.Point)>8) continue;
                    foe.Mark=6;
                    if (foe.Type!=6)
                    {
                        foe.Impact=0;
                        foe.Next=Mathf.Max(foe.Next,elapsed+1.2f);
                        foe.Point=Ground(foe.Point+Toward(p,foe.Point)*2);
                    }
                    King.Units[i]=foe;
                    Hit(i,32);
                }
                h.GaleReady.Value=elapsed+5;
                h.AttackAt=elapsed+.54f;
                h.Focus.Value=Flat(p);
                h.Animate(6);
                h.Pending=0;
            }
            if ((h.Pending & 8) != 0 && elapsed >= h.SpecialReady.Value && King.Phase.Value == 1)
            {
                int enemy = air ? Nearest(p, 18) : SwordTarget(p, 10);
                if (enemy >= 0 && (air || Spend(h, 25)))
                {
                    h.Focus.Value = King.Units[enemy].Point;
                    h.SpecialReady.Value = elapsed + (air ? 7 : 4);
                    if (air)
                    {
                        for (int j = First; j < King.Units.Count; j++)
                        {
                            var u = King.Units[j];
                            if (u.HP <= 0 || Range(h.Focus.Value, u.Point) > 6) continue;
                            u.Mark = 6;
                            if (u.Type != 6) u.Next = Mathf.Max(u.Next, elapsed + 1.5f);
                            King.Units[j] = u;
                            Hit(j, 28);
                        }
                        h.Animate(5);
                    }
                    else
                    {
                        h.LeapUntil = elapsed + .42f;
                        h.DodgeUntil = h.LeapUntil;
                        h.Dash = Vector3.zero;
                        h.Animate(6);
                    }
                    h.AttackAt = elapsed + .56f;
                    Debug.Log("KINGDOM special " + (air ? "sunburst" : "leap"));
                }
            }
            h.Pending = 0;
            if (!air && h.LeapUntil > 0)
            {
                float remaining = Mathf.Max(0, h.LeapUntil - elapsed);
                float distance = Range(p, h.Focus.Value);
                if (distance > 2.3f) p = Walk(p, Toward(p, h.Focus.Value) * Mathf.Min(distance - 2.3f, dt * 19));
                h.Position.Value = Flat(p) + Vector3.up * (1.55f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(remaining / .42f)));
                if (remaining <= 0)
                {
                    h.LeapUntil = 0;
                    Sweep(p, 5.6f, 42);
                    h.Animate(4);
                }
                return;
            }
            var step = dt * (elapsed < h.DodgeUntil ? h.Dash * 16 : h.Move * (air ? 7 : h.HeavyAt > 0 ? 1.6f : 5.8f));
            p = Walk(p, Flat(step)) + Vector3.up * (air ? Mathf.Clamp(p.y + step.y, 1.8f, 6) : 0);
            if (!air && elapsed<h.JumpUntil)
                p+=Vector3.up*(1.65f*Mathf.Sin(Mathf.PI*(h.JumpUntil-elapsed)/.54f));
            h.Position.Value = p;
            if (h.Buttons == 0 || elapsed < h.AttackAt) return; if (elapsed - h.AttackAt > 1) h.Combo = 0;
            int target = air ? Nearest(p, 16, true) : SwordTarget(p, 4.2f);
            if (target < 0) return;
            if (!air && h.RiposteUntil.Value > elapsed)
            {
                h.RiposteUntil.Value = 0;
                h.Focus.Value = King.Units[target].Point;
                Hit(target, 105);
                h.Animate(4);
                h.AttackAt = elapsed + .45f;
                return;
            }
            if (!air && !Spend(h, 9)) return;
            h.Focus.Value = King.Units[target].Point; h.AttackAt = elapsed + (air ? .44f : .48f);
            if (air)
            {
                var unit = King.Units[target];
                bool exposed = unit.Mark > 0;
                unit.Mark = 6;
                King.Units[target] = unit;
                Hit(target,exposed ? 17 : 13);
                if (++h.Combo%3==0)
                {
                    for (int j=First;j<King.Units.Count;j++)
                    {
                        var other=King.Units[j];
                        if (other.HP<=0 || Range(other.Point,unit.Point)>4) continue;
                        other.Mark=6; King.Units[j]=other;
                        Hit(j,16);
                    }
                    h.Animate(4);
                    return;
                }
            }
            else
            {
                if (++h.Combo % 3 == 0) { Sweep(p, 5, 36); h.Animate(4); return; }
                var forward = Toward(p, h.Focus.Value);
                for (int i = First; i < King.Units.Count; i++)
                {
                    var delta = Flat(King.Units[i].Point - p);
                    if (i == target) Hit(i, 30);
                    else if (delta.sqrMagnitude < 18 && Vector3.Dot(delta.normalized, forward) > .15f) Hit(i, 16);
                }
            }
            h.Animate(1);
        }

        void Sweep(Vector3 point, float radius, int damage)
        {
            for (int j = First; j < King.Units.Count; j++)
                if (Range(point, King.Units[j].Point) <= radius) Hit(j, damage);
        }
        void Hit(int i, int damage)
        {
            var u = King.Units[i];
            if (u.HP <= 0) return;
            // A shield can be weakened alone, but only SWAN's mark lets allies break it.
            u.HP = Mathf.Max(u.Mark > 0 ? 0 : 1, u.HP - (u.Mark > 0 ? damage : damage / 3));
            if (u.HP == 0)
            {
                King.Defeated.Value++;
                King.Mana.Value = Mathf.Min(100, King.Mana.Value + 3);
            }
            King.Units[i] = u;
        }

        void Damage(int victim, int amount)
        {
            if (victim < Patrol)
            {
                var ally = King.Units[victim];
                ally.HP = Mathf.Max(0, ally.HP - amount);
                King.Units[victim] = ally;
                return;
            }
            var h = victim == Patrol ? King : Swan;
            if (elapsed < h.DodgeUntil || (!h.Flying && elapsed<h.JumpUntil && h.Position.Value.y>1)) return;
            if (h == King)
            {
                if (elapsed < h.GuardUntil.Value)
                {
                    h.RiposteUntil.Value = elapsed + 1.6f;
                    h.Stamina.Value = Mathf.Min(100, h.Stamina.Value + 25);
                    h.AttackAt = elapsed;
                    h.Animate(2);
                    return;
                }
                if (elapsed < h.WardUntil.Value) return;
            }
            h.Health.Value = Mathf.Max(0, h.Health.Value - amount);
        }

        Vector3 At(int j) => j < Patrol ? King.Units[j].Point : j == Patrol ? King.Position.Value : Swan.Position.Value;
        void StepUnit(int i, float dt)
        {
            var u = King.Units[i];
            if (u.HP <= 0) return;
            int type = u.Type;
            bool ally = i < Patrol, boss = type == 6;
            float reach = Reach[type];
            int damage = Power[type];
            if (ally && King.BondUntil.Value > elapsed) damage += 5;
            float speed = ally ? 6.25f : (boss ? 4.1f : 3.4f)*(1+.035f*King.Tier.Value);
            int victim = -1;
            Vector3 goal;
            if (ally)
            {
                var leader = At(Patrol + King.Command.Value);
                goal = Ground(Flat(leader) + Formation[i]);
                victim = Nearest(leader, 10, preferMarked: true);
                if (victim >= 0) { goal = King.Units[victim].Point; if (King.Units[victim].Type == 6) reach = Mathf.Max(reach, 3.7f); }
                if (type == 3 && elapsed >= u.Next && Range(u.Point, leader) < 10 && (King.Health.Value < 76 || Swan.Health.Value < 76))
                {
                    var h = King.Health.Value < Swan.Health.Value ? King : Swan;
                    h.Health.Value = Mathf.Min(100, h.Health.Value + 12);
                    u.Aim = h.Position.Value; u.Sequence++; u.Next = elapsed + 3;
                    King.Units[i] = u; return;
                }
            }
            else
            {
                if (King.Sector.Value > 0 && u.Sequence == 0 && u.Mark <= 0 &&
                    Range(u.Point, King.Position.Value) > 14 && Range(u.Point, Swan.Position.Value) > 14) return;
                if (boss && !reinforcements && u.HP <= MaxHP(type) / 2)
                {
                    reinforcements = true;
                    for (int k = 0; k < 4; k++) Spawn(k % 2 + 4, u.Point + Formation[k] * 2);
                }
                u.Mark = Mathf.Max(0, u.Mark - dt);
                if (u.Mark > 0) speed *= .73f;
                if (u.Impact > 0)
                {
                    if (elapsed >= u.Impact)
                    {
                        for (int j = 0; j < Patrol + 2; j++) if ((j >= Patrol || King.Units[j].HP > 0) && Range(At(j), u.Aim) < (boss ? 5 : 2.4f) && (boss || At(j).y < 4.5f))
                            Damage(j, (boss ? 18 : type == 4 ? 7 : 10)+King.Tier.Value*2);
                        u.Impact = 0;
                        if (boss)
                        {
                            var axis = Flat(u.Point - u.Aim);
                            if (axis.sqrMagnitude < .01f) axis = Vector3.right;
                            u.Point = Ground(u.Aim + axis.normalized * 3.2f);
                        }
                    }
                    King.Units[i] = u; return;
                }
                float best = float.MaxValue;
                goal = King.Position.Value;
                for (int j = 0; j < Patrol + 2; j++)
                {
                    if (j < Patrol && King.Units[j].HP <= 0) continue;
                    var p = At(j);
                    float d = Range(p, u.Point);
                    if (j < Patrol && King.Units[j].Type == 0) d *= .65f;
                    if (d >= best || !boss && p.y > 4.5f) continue;
                    best = d; victim = j; goal = Flat(p);
                }
                if (boss) { reach = 9; goal = King.Position.Value; victim = Patrol; }
            }
            float dist = Range(goal, u.Point);
            if (dist > (victim < 0 ? .45f : reach))
            {
                Vector3 dir = Toward(u.Point, goal);
                for (int j = ally ? 0 : First; j < (ally ? Patrol : King.Units.Count); j++)
                {
                    var other = King.Units[j];
                    if (j == i || other.HP <= 0) continue;
                    var offset = u.Point - other.Point;
                    if (offset.sqrMagnitude < 1.6f) dir += offset.normalized * .7f;
                }
                u.Point = Walk(u.Point, dir.normalized * dt * speed);
            }
            else if (victim >= 0 && elapsed >= u.Next)
            {
                u.Aim = goal; u.Sequence++;
                u.Next = elapsed + (boss ? (reinforcements ? 2.35f : 3.2f) : type == 5 ? 2.5f : type == 2 ? .8f : type == 4 ? 1.4f : 1);
                if (ally) Hit(victim, damage);
                else u.Impact = elapsed + (boss ? 1.35f : type == 4 ? .52f : .88f);
            }
            if (!u.Equals(King.Units[i])) King.Units[i] = u;
        }

    }
}
