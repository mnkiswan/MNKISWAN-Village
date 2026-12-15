using UnityEngine;

namespace Kingdom
{
    public sealed class HeroClips : MonoBehaviour
    {
        public AnimationClip[] clips;
        public AnimationClip GetClip(string key)
        {
            foreach (var clip in clips)
                if (clip && (clip.name == key || clip.name.EndsWith("_" + key, System.StringComparison.Ordinal))) return clip;
            throw new System.InvalidOperationException("Missing movement " + key);
        }
    }
}
