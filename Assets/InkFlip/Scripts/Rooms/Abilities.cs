using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkFlip
{
    // What the player is allowed to do. Each room (RoomZone) picks a set of these; the free-play room allows all.
    [Flags]
    public enum Ability
    {
        None = 0,
        InkBlaster = 1 << 0,
        PaintBrush = 1 << 1,
        Pencil = 1 << 2,
        Glove = 1 << 3,
        Sculpt = 1 << 4,
        Shape = 1 << 5,
        // the easel: the old draw board, for making flat drawings to stand in (or lie on) a planet's world
        Easel = 1 << 6,
        All = ~0,
    }

    // The current set of abilities, decided by whichever room the player is standing in.
    // Nested or overlapping zones work: the one entered most recently wins, and leaving it falls back
    // to the one before. Outside every zone the player can do everything.
    public static class Abilities
    {
        static readonly List<RoomZone> activeZones = new List<RoomZone>();

        // abilities handed to the player (by a character, say) that work in every room
        static Ability granted = Ability.None;

        // abilities that have to be earned: they don't work anywhere, whatever a room allows, until Grant gives them.
        // The glove is earned in the Glove Room (by decorating it and picking it up); the ink blaster in the Hand Mix Studio
        // (by mixing three colours).
        // Sculpt and the easel belong to the planet worlds: they unlock while the player is visiting one.
        const Ability StartLocked = Ability.Glove | Ability.InkBlaster | Ability.Sculpt | Ability.Easel;
        static Ability locked = StartLocked;

        // true while the player is in a planet's world, where everything is unlocked (earned or not)
        static bool everythingUnlocked;

        // fired whenever the allowed set may have changed
        public static event Action Changed;

        static Ability EffectiveLocked => everythingUnlocked ? Ability.None : locked;

        public static Ability Current => ((activeZones.Count > 0 ? activeZones[activeZones.Count - 1].abilities : Ability.All) & ~EffectiveLocked) | granted;

        // true while the player hasn't earned this ability yet
        public static bool IsLocked(Ability ability)
        {
            return (EffectiveLocked & ability) != 0;
        }

        // take an ability away until Grant gives it back (the paint brush waits for the secretary to open the doors)
        public static void Lock(Ability ability)
        {
            if (ability == Ability.None || (locked & ability) == ability) return;
            locked |= ability;
            granted &= ~ability;
            Changed?.Invoke();
        }

        // unlock every ability for a while (a planet's world), then put things back as they were
        public static void SetEverythingUnlocked(bool unlocked)
        {
            if (everythingUnlocked == unlocked) return;
            everythingUnlocked = unlocked;
            Changed?.Invoke();
        }
        public static RoomZone CurrentZone => activeZones.Count > 0 ? activeZones[activeZones.Count - 1] : null;

        // true if every ability in 'needed' is allowed (None is always allowed)
        public static bool Can(Ability needed)
        {
            return needed == Ability.None || (Current & needed) == needed;
        }

        // give the player an ability in every room from now on
        public static void Grant(Ability ability)
        {
            if (ability == Ability.None || (granted & ability) == ability) return;
            granted |= ability;
            locked &= ~ability;
            Changed?.Invoke();
        }

        public static void Enter(RoomZone zone)
        {
            if (zone == null || activeZones.Contains(zone)) return;
            activeZones.Add(zone);
            Changed?.Invoke();
        }

        public static void Exit(RoomZone zone)
        {
            if (zone == null || !activeZones.Remove(zone)) return;
            Changed?.Invoke();
        }

        // static state survives play sessions when domain reload is switched off, so start each one clean
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            activeZones.Clear();
            granted = Ability.None;
            locked = StartLocked;
            everythingUnlocked = false;
            Changed = null;
        }
    }
}
