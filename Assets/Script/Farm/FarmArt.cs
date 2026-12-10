using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Every sprite, animation, sound and the font the Farm levels use, looked up by id.
/// Filled in automatically by the editor menu "Rice Field Guardian / Build Farm Levels".
/// </summary>
[CreateAssetMenu(menuName = "Rice Field Guardian/Farm Art")]
public class FarmArt : ScriptableObject
{
    [Serializable]
    public class Anim
    {
        public string id;
        public Sprite[] frames;
    }

    public TMP_FontAsset font;
    public List<Anim> anims = new List<Anim>();
    public List<AudioClip> sounds = new List<AudioClip>();

    private Dictionary<string, Anim> animLookup;
    private Dictionary<string, AudioClip> soundLookup;

    private void Index()
    {
        if (animLookup != null) return;
        animLookup = new Dictionary<string, Anim>();
        foreach (var a in anims)
            if (a != null && !string.IsNullOrEmpty(a.id)) animLookup[a.id] = a;
        soundLookup = new Dictionary<string, AudioClip>();
        foreach (var s in sounds)
            if (s != null) soundLookup[s.name] = s;
    }

    public Sprite[] Frames(string id)
    {
        Index();
        return animLookup.TryGetValue(id, out var a) && a.frames != null && a.frames.Length > 0 ? a.frames : null;
    }

    public Sprite S(string id)
    {
        var f = Frames(id);
        if (f == null) Debug.LogWarning("[FarmArt] missing sprite: " + id);
        return f != null ? f[0] : null;
    }

    public AudioClip Sound(string id)
    {
        Index();
        return soundLookup.TryGetValue(id, out var c) ? c : null;
    }

    private void OnEnable() { animLookup = null; soundLookup = null; }
}
