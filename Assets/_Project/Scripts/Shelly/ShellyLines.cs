using System;
using System.Collections.Generic;
using BeachPleaseGo.Core;
using UnityEngine;

namespace BeachPleaseGo.Gameplay
{
    [Serializable] public class DialogueFile { public DialogueLine[] lines; public Mission[] missions; }
    [Serializable] public class DialogueLine { public string id, trigger, mood; public string[] variants; }
    [Serializable] public class Mission { public string id, title, description, goal, startLine; public int target, rewardXp, rewardCoins; }

    /// <summary>
    /// Turns a line id from Resources/dialogues.json into text and passes it to Vlad's Core.Shelly:
    ///     ShellyLines.Say("catch_success");  →  Shelly.Say("L-ai prins! Uite cine era!", ShellyMood.Happy)
    /// It picks a random variant, so the lines don't repeat. Unknown ids are sent through as they are.
    /// </summary>
    public static class ShellyLines
    {
        static Dictionary<string, DialogueLine> lines;

        public static void Say(string lineId)
        {
            if (string.IsNullOrEmpty(lineId)) return;
            if (lines == null) Load();

            if (lines.TryGetValue(lineId, out var line) && line.variants != null && line.variants.Length > 0)
            {
                string text = line.variants[UnityEngine.Random.Range(0, line.variants.Length)];
                Shelly.Say(text, ParseMood(line.mood));
            }
            else
            {
                Shelly.Say(lineId);
            }
        }

        /// <summary>Text (a random variant) + mood for a line id, without saying it.</summary>
        public static bool TryGetText(string lineId, out string text, out ShellyMood mood)
        {
            text = null;
            mood = ShellyMood.Normal;
            if (string.IsNullOrEmpty(lineId)) return false;
            if (lines == null) Load();
            if (!lines.TryGetValue(lineId, out var line) || line.variants == null || line.variants.Length == 0) return false;
            text = line.variants[UnityEngine.Random.Range(0, line.variants.Length)];
            mood = ParseMood(line.mood);
            return true;
        }

        static void Load()
        {
            lines = new Dictionary<string, DialogueLine>();
            var asset = Resources.Load<TextAsset>("dialogues");
            if (asset == null)
            {
                Debug.LogWarning("[ShellyLines] Resources/dialogues.json not found.");
                return;
            }

            try
            {
                var file = JsonUtility.FromJson<DialogueFile>(asset.text);
                if (file?.lines == null) return;
                foreach (var l in file.lines)
                {
                    if (l != null && !string.IsNullOrEmpty(l.id)) lines[l.id] = l;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShellyLines] dialogues.json is invalid: {e.Message}");
            }
        }

        static ShellyMood ParseMood(string mood)
        {
            return Enum.TryParse(mood, true, out ShellyMood parsed) ? parsed : ShellyMood.Normal;
        }
    }
}
