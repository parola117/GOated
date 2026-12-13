using System;

namespace BeachPleaseGo.Gameplay
{
// The C# classes for lyrics.json (the capture questions).

[Serializable] public class LyricsFile
{
    public ArtistLyrics[] artists;
}

[Serializable] public class ArtistLyrics
{
    public string artistId;
    public LyricQuestion[] questions;
}

[Serializable] public class LyricQuestion
{
    public string type;      // "lyric" or "trivia"
    public string song;
    public string question;
    public string before;
    public string answer;
    public string after;
    public string[] options;

    public bool IsLyric => string.Equals(type, "lyric", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A question can be used if it has an answer, isn't a TODO
    /// and the correct answer appears among the options.
    /// </summary>
    public bool IsUsable
    {
        get
        {
            if (string.IsNullOrWhiteSpace(answer) || options == null || options.Length < 2) return false;
            if (answer.Contains("TODO") || (question != null && question.Contains("TODO"))) return false;
            return Array.IndexOf(options, answer) >= 0;
        }
    }

    /// <summary>The text shown on screen (TextMeshPro rich text).</summary>
    public string DisplayText
    {
        get
        {
            string title = string.IsNullOrWhiteSpace(question) ? "" : question;
            if (!IsLyric) return title;
            string line = $"{before} <color=#BAF13C>_____</color> {after}".Trim();
            return string.IsNullOrEmpty(title) ? $"<b>{line}</b>" : $"{title}\n\n<b>{line}</b>";
        }
    }
}
}
