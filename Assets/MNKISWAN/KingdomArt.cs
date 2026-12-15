using UnityEngine;

namespace Kingdom
{
    public sealed class KingdomArt : ScriptableObject
    {
        public Font display, body;
        public Material paint;
        public AudioClip battle, win, strike, heal, dash;
        static KingdomArt instance;
        public static KingdomArt Art => instance ? instance : instance = Resources.Load<KingdomArt>("KingdomArt");
    }
}
