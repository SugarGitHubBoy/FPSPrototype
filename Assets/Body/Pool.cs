using UnityEngine;
using Prototype.FPS;

namespace Body {
    public enum Pigment { Ink, Blue, Tile, Stripe, Rose, Gold, Window, Beam, Ash, White,
        Skin, Shadow, Flesh, Horn, Charcoal, Coat, Honey, Iris, Blood, Fire, Nail, Eye, Leather, Black, Thread }
    public sealed partial class Pool: MonoBehaviour {
        public PlayerMotor motor;
        public Camera lens;
        public GameObject kit;
        public Transform door,gate;
        public Transform[] places;
        public Material[] inks;
        public Cue[] cues;
        public Material Ink(Pigment p)=>inks[(int)p];
    }
}
