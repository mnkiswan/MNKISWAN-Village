using UnityEngine;
using UnityEngine.Video;
using System.IO;

namespace Kingdom
{
    // Playback stays local. No player is readied by a movie ending or being skipped.
    public sealed class Cinema : MonoBehaviour
    {
        static readonly string[] Films = { "Duo", "Village", "Flight", "Clash", "Finale" };
        static readonly string[] Labels = { "Together", "Village approach", "SWAN in flight", "The clash", "Stage clear" };
        VideoPlayer player;
        AudioSource sound;
        int index;
        float deadline;
        bool active, started, captured;
        public bool Busy => active;
        public static string Label(int i) => Labels[i];
        public void Play(int i)
        {
            if (active) return;
            if (!player)
            {
                player = gameObject.AddComponent<VideoPlayer>();
                sound = gameObject.AddComponent<AudioSource>();
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.renderMode = VideoRenderMode.APIOnly;
                player.audioOutputMode = VideoAudioOutputMode.AudioSource;
                player.controlledAudioTrackCount = 1;
                player.SetTargetAudioSource(0, sound);
                player.errorReceived += (v, msg) => { Debug.LogWarning("Film skipped " + msg); Close(); };
                player.loopPointReached += v => Close();
            }
            index = i; captured = false; active = true; started = false;
            deadline = Time.unscaledTime + 9;
            player.url = Path.Combine(Application.streamingAssetsPath, "Kingdom", Films[i] + ".mp4").Replace('\\', '/');
            player.Prepare();
        }
        void Update()
        {
            if (!active) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Time.unscaledTime > deadline) { Close(); return; }
            if (started && !captured && player.frame >= 36 && Title.Flag("-kingCheck"))
            {
                captured = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", Films[index] + ".png"));
            }
            if (!started && player.isPrepared)
            {
                started = true; deadline = Time.unscaledTime + (float)player.length + 4;
                player.Play();
                Debug.Log("CINEMA playing " + Films[index] + " " + player.width + "x" + player.height);
            }
        }
        void Close()
        {
            if (!active) return;
            active = false;
            Debug.Log("CINEMA closed " + Films[index] + " frame=" + player.frame);
            player.Stop();
        }
        public void Draw()
        {
            if (!active) return;
            GUI.depth = -800;
            Ink.Box(0, 0, Ink.Width, 720, 0x060713, 1);
            if (player.texture) GUI.DrawTexture(new Rect(0, 0, Ink.Width, 720), player.texture, ScaleMode.ScaleToFit);
            else Ink.Text(0, 330, Ink.Width, Labels[index], 24, Ink.Gold, true, true);
            if (Ink.Button(Ink.Width - 184, 650, 158, "Skip   /   Space")) Close();
        }
    }
}
