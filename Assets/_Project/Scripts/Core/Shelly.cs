using System;
using UnityEngine;

namespace BeachPleaseGo.Core
{
    public enum ShellyMood
    {
        Normal = 0,
        Happy = 1,
        Sad = 2,
        Surprised = 3,
        Pointing = 4,
    }

    /// <summary>
    /// Anyone can make Shelly (the mascot) talk through this class.
    /// The colleague's Shelly UI subscribes to the events and shows the bubble.
    /// Until then, lines go to the Console and to <see cref="LastLine"/> (Hunt shows it in its status bar).
    /// </summary>
    public static class Shelly
    {
        /// <summary>Line id from dialogues.json (e.g. "hint_artist_near").</summary>
        public static event Action<string> LineRequested;

        /// <summary>Free text with a mood.</summary>
        public static event Action<string, ShellyMood> TextRequested;

        public static string LastLine { get; private set; }

        public static void Say(string lineId)
        {
            LastLine = lineId;
            Debug.Log($"[Shelly] line: {lineId}");
            LineRequested?.Invoke(lineId);
        }

        public static void Say(string text, ShellyMood mood)
        {
            LastLine = text;
            Debug.Log($"[Shelly] ({mood}) {text}");
            TextRequested?.Invoke(text, mood);
        }
    }
}
