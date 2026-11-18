using UnityEngine;

namespace InkFlip
{
    // Which planet's world the player is visiting right now (if any). Held in memory only.
    public static class PlanetWorldSession
    {
        public static int PlanetIndex { get; private set; } = -1;
        public static Paintable Planet { get; private set; }
        public static Color AverageColor { get; private set; } = Color.white;

        public static bool InWorld => PlanetIndex >= 0;

        public static void Begin(int index, Paintable planet, Color average)
        {
            PlanetIndex = index;
            Planet = planet;
            AverageColor = average;
        }

        public static void End()
        {
            PlanetIndex = -1;
            Planet = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            PlanetIndex = -1;
            Planet = null;
            AverageColor = Color.white;
        }
    }
}
