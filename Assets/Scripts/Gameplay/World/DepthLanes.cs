using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>
    /// Scene-level definition of the 2.5D depth lanes. Each lane is a Z depth with its own ground layer,
    /// so a hero on the background rooftops does not collide with foreground street props.
    /// Lane 0 is nearest the camera.
    /// </summary>
    public class DepthLanes : MonoBehaviour
    {
        [System.Serializable]
        public class Lane
        {
            public string name = "Street";
            public float z = 0f;
            [Tooltip("Ground layer for this lane (one bit)")] public LayerMask ground;
            [Tooltip("Layer the hero's collider uses while in this lane")] public int heroLayer;
            [Tooltip("Sprite sorting order offset so nearer lanes draw on top")] public int sortingOffset;
            [Tooltip("Scale applied to characters in this lane (subtle depth cue)")] public float characterScale = 1f;
        }

        public Lane[] lanes = { new Lane { name = "Street", z = 0f, characterScale = 1f, sortingOffset = 100 }, new Lane { name = "Rooftops", z = 4f, characterScale = 0.92f, sortingOffset = 0 } };
        public int startLane = 0;

        public static DepthLanes Instance { get; private set; }
        void Awake() => Instance = this;

        public int Count => lanes.Length;
        public Lane Get(int i) => lanes[Mathf.Clamp(i, 0, lanes.Length - 1)];

        /// <summary>A lane is open if there is ground under the given x position in that lane.</summary>
        public bool HasGroundAt(int lane, Vector2 position, float probeDepth = 3f)
            => Physics2D.Raycast(position + Vector2.up * 0.5f, Vector2.down, probeDepth, Get(lane).ground);
    }
}
