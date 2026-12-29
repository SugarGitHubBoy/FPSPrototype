using UnityEngine;
namespace Body
{
    [System.Serializable]
    public class Entry
    {
        public string id, title, trigger, action, status, route, input, cueOrigin;
        public bool firstPass, canRecover, exitTurn, requiresOpen;
        public int firstContactMs, breakMs, releaseMs;
    }
    [System.Serializable] public class Catalog { public Entry[] entries; }
    public sealed class Cue : ScriptableObject
    {
        public Entry source;
        public string production = "design";
        public AnimationClip clip;
        public AudioClip sound;
        public bool overrideTiming;
        public Vector3Int milliseconds;
        public bool Playable => DefaultTiming(source.id).z>0;
        // First pass values are also available without scene assets in the pure
        // contact tests. New choreography leaves the source catalogue untouched.
        public static Vector3Int DefaultTiming(string id) => id switch {
            "H01"=>new(90,160,310), "H02"=>new(52,176,495),
            "H03"=>new(55,164,397), "H04"=>new(100,600,820),
            "H07"=>new(66,312,535), "L01"=>new(53,231,490),
            "L03"=>new(74,288,479), "L06"=>new(65,180,360),
            "R01"=>new(65,230,440), "R03"=>new(66,426,650),
            "R05"=>new(60,200,420), "R06"=>new(64,246,510),
            "D01"=>new(0,400,670), "T01"=>new(45,180,390),
            "T04"=>new(45,155,350), "T06"=>new(52,245,446),
            _=>default
        };
        public Vector3Int Timing => overrideTiming ? milliseconds :
            source.releaseMs<=0 ? DefaultTiming(source.id) :
            new Vector3Int(source.firstContactMs,source.breakMs,source.releaseMs);
    }
}
