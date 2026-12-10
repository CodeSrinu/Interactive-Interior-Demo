using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Walks a character back and forth between two points and sets the Animator float Speed to match. Pauses at each end
    /// and plays the optional trigger (a role clip such as Talk or Sweep). With a hold trigger it stays where it is and plays that
    /// loop clip (Sit, Sleep) for good. Put it on a character prefab instance; it needs no other setup.</summary>
    [DisallowMultipleComponent]
    public class CICharacterDemo : MonoBehaviour
    {
        /// <summary>The two ends of the walk, in world space.</summary>
        public Vector3 pointA, pointB;
        [Tooltip("Ground speed in m/s that matches the Walk clip of this character (characters.json ground_speed).")]
        /// <summary>Walking speed in metres per second, also written to the Animator Speed float.</summary>
        public float walkSpeed = 1.4f;
        /// <summary>Seconds to stand still at each end.</summary>
        public float pause = 1.5f;
        [Tooltip("Animator trigger fired at each stop, empty for none.")]
        /// <summary>Name of the Animator trigger fired at each stop.</summary>
        public string stopTrigger = "";
        [Tooltip("Animator trigger fired once at the start. The character then stays in place instead of walking, for Sit and Sleep.")]
        /// <summary>Name of the Animator trigger fired once at the start; a non empty value keeps the character in place.</summary>
        public string holdTrigger = "";

        Animator anim;
        bool toB = true;
        float wait;

        void Awake() { anim = GetComponent<Animator>(); }

        void Start()
        {
            if (anim != null && !string.IsNullOrEmpty(holdTrigger)) anim.SetTrigger(holdTrigger);
        }

        void Update()
        {
            if (anim == null || !string.IsNullOrEmpty(holdTrigger)) return;
            if (wait > 0f)
            {
                wait -= Time.deltaTime;
                anim.SetFloat("Speed", 0f);
                return;
            }
            var target = toB ? pointB : pointA;
            var to = target - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.05f)
            {
                toB = !toB;
                wait = pause;
                if (!string.IsNullOrEmpty(stopTrigger)) anim.SetTrigger(stopTrigger);
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360f * Time.deltaTime);
            transform.position += to.normalized * Mathf.Min(walkSpeed * Time.deltaTime, to.magnitude);
            anim.SetFloat("Speed", walkSpeed);
        }
    }
}
