using System.Collections;
using System.IO;
using UnityEngine;
using static Kingdom.Hero;

namespace Kingdom
{
    public sealed partial class Court
    {
        // Automated players use the same owner RPCs as a keyboard. No state overrides.
        float dodgeAt = 5;
        void DemoInput(ref Vector3 move)
        {
            float t = King.TimeInBattle.Value;
            var p = local.Position.Value;
            int enemy = Defense.Nearest(p, 300);
            Vector3 goal = enemy < 0 ? Defense.Shrine : King.Units[enemy].Point;
            if (local.Flying && enemy >= 0) goal = King.Position.Value + (new Vector3(3.6f, 0, -.6f));
            float stop = enemy < 0 ? 1.3f : local.Flying ? 1 : King.Units[enemy].Type == 6 ? 3.55f : 2.25f;
            move = Defense.Range(p, goal) > stop ? Defense.Toward(p, goal) : Vector3.zero;
            if (local.Flying) move.y = Mathf.Clamp(3.1f + Mathf.Sin(t) - p.y, -1, 1);
            queued |= 1;
            if (t >= local.CallReady.Value && (local.Flying ? t > 4 : local.Mana.Value >= 25)) queued |= 64;
            if (enemy >= 0 && Defense.Range(p, King.Units[enemy].Point) < (local.Flying ? 12 : 7) && t >= local.SpecialReady.Value) queued |= 8;
            if (!local.Flying && t > dodgeAt && Defense.Range(p, goal) > 7) { queued |= 2; dodgeAt = t + 6; }
            if (local.Flying && t > 3 && local.Cooldown.Value <= 0) queued |= 2;
            if (Title.Flag("-kingIdle")) { queued = 0; move = Vector3.zero; }
        }

        IEnumerator Record()
        {
            string dir = Path.Combine(Application.dataPath, "..", Title.Flag("-kingHost") ? "Ground" : "Air");
            Directory.CreateDirectory(dir);
            int n = 0;
            float end = 0;
            bool filming = Title.Flag("-kingFilm");
            if (filming) Application.targetFrameRate = 30;
            while (n < 3400)
            {
                yield return new WaitForEndOfFrame();
                if (paired > 1 || phase >= 3)
                {
                    if (n % 5 == 0 || Title.Flag("-kingFilm")) ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{n:D4}.png"));
                    n++;
                }
                if (phase >= 3 && (end += filming ? Time.unscaledDeltaTime : .15f) > 6) yield break;
                if (!filming || paired < 1) yield return new WaitForSecondsRealtime(.15f);
            }
        }
    }
}
