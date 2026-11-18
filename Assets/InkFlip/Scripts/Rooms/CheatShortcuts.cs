using UnityEngine;

namespace InkFlip
{
    // The switch for the keyboard cheats. Put this on one object in the scene (the builder adds a "CheatShortcuts" object).
    // While Cheats Enabled is off, every cheat key does nothing - for now that means the K "finish this room" test key
    // in each room. Tick it in the inspector (also while playing) to turn them on. With no CheatShortcuts object in the
    // scene, cheats are off.
    public class CheatShortcuts : MonoBehaviour
    {
        [Tooltip("Turns on the keyboard cheats, e.g. K inside a room finishes it.")]
        public bool cheatsEnabled = false;

        // read by anything that has a cheat key
        public static bool Enabled { get; private set; }

        void Awake()
        {
            Enabled = cheatsEnabled;
        }

        void Update()
        {
            Enabled = cheatsEnabled; // follows the tick box while playing
        }

        void OnDisable()
        {
            Enabled = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Enabled = false;
        }
    }
}
