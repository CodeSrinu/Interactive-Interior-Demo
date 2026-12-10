using UnityEngine;

namespace InteriorDemo
{
    /// <summary>Forwards an interaction to an action hosted somewhere else (walls, floor, light switch).</summary>
    public class ActionProxy : MonoBehaviour
    {
        public DemoAction action;

        [Tooltip("Large room surfaces get the faint highlight; small mounted parts such as a switch plate get the strong one.")]
        public bool subtle = true;
    }
}
