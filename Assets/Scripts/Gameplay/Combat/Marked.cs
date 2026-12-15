using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>"Marked" status: target takes bonus damage. Applied by Fal...con's Dive and Spotter's Eye.</summary>
    public class Marked : MonoBehaviour
    {
        public float Remaining { get; private set; }
        public float DamageTakenBonus { get; private set; }
        public bool IsMarked => Remaining > 0f;

        public void Apply(float seconds, float bonus)
        {
            Remaining = Mathf.Max(Remaining, seconds);
            DamageTakenBonus = Mathf.Max(DamageTakenBonus, bonus);
        }

        void Update()
        {
            if (Remaining <= 0f) return;
            Remaining -= Time.deltaTime;
            if (Remaining <= 0f) DamageTakenBonus = 0f;
        }

        public static bool Query(Component target, out float bonus)
        {
            bonus = 0f;
            if (target != null && target.TryGetComponent(out Marked m) && m.IsMarked) { bonus = m.DamageTakenBonus; return true; }
            return false;
        }
    }
}
