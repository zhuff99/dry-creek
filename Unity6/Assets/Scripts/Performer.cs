using System;
using UnityEngine;

namespace DryCreek
{
    // A person's body with the recorded motion that goes with it. Built by the People menu in the editor.
    public sealed class Performer : MonoBehaviour
    {
        // Speed is in metres a second and stride in metres for both steps, as measured on this body. Lead is where in the
        // recording the right foot is furthest ahead, so that every gait can be played in step with the others.
        [Serializable] public sealed class Gait { public string name; public AnimationClip clip; public float speed,stride,lead; }
        public Animator animator;
        public AnimationClip idle;
        public Gait[] gaits;
        public SkinnedMeshRenderer body,belt,boots,scarf;
        public Mesh plain,tucked;            // The body with its trousers over its boots, and inside them.
        public Transform holster,crown;      // Where the revolver and the hat go.
        public Vector3 skull=new(.174f,-.107f,.108f); // The head where a hat sits: how wide, and how far to the front and back of the peg.
        // Other things people do, and how high the hips are while they do them.
        [Serializable] public sealed class Act { public string name; public AnimationClip clip; public float hips; }
        public Act[] acts;
    }
}
