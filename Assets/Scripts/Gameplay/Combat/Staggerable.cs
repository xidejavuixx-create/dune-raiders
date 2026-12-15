using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Enemies with this component pause their attacks while staggered.</summary>
    public class Staggerable : MonoBehaviour
    {
        public float Remaining { get; private set; }
        public bool IsStaggered => Remaining > 0f;
        public void Stagger(float seconds) => Remaining = Mathf.Max(Remaining, seconds);
        void Update() { if (Remaining > 0f) Remaining -= Time.deltaTime; }
    }
}
