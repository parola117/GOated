using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using BeachPleaseGo.Core;
using BeachPleaseGo.Progression;
using BeachPleaseGo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BeachPleaseGo.Gameplay
{
/// <summary>
/// The capture challenge (the real implementation behind Vlad's Core.CatchFlow):
/// silhouette → quiz round 1 → voice → quiz round 2 → name reveal.
/// It registers itself in CatchFlow.Handler, so Hunt's existing CatchFlow.Begin(...) call starts the quiz.
/// It's created automatically at startup (no scene changes needed) and survives scene loads.
/// The UI is a Canvas overlay on top of the AR camera (same scene, so the AR session isn't reset).
/// </summary>
public class CatchFlowQuiz : MonoBehaviour
{
    [Header("Data (optional): if empty, loaded from Resources/lyrics.json and Resources/balance.json")]
    [SerializeField] TextAsset lyricsJson;
    [SerializeField] TextAsset balanceJson;

    [Header("Sounds (optional)")]
    [SerializeField] AudioClip sfxCorrect;
    [SerializeField] AudioClip sfxWrong;
    [SerializeField] AudioClip sfxTick;
    [SerializeField] AudioClip sfxSuccess;
    [SerializeField] AudioClip sfxFail;
    [SerializeField, Range(0f, 1f)] float beatVolume = 0.35f;

    static CatchFlowQuiz instance;

    static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.14f, 0.94f);
    static readonly Color Accent = UIFactory.Hex("#FF8A00");
    static readonly Color OptionColor = UIFactory.Hex("#F4F1E8");
    static readonly Color OptionTextColor = UIFactory.Hex("#1B1B2F");
    static readonly Color CorrectColor = UIFactory.Hex("#3DDC84");
    static readonly Color WrongColor = UIFactory.Hex("#FF5A5F");
    static readonly Color TimerWarningColor = UIFactory.Hex("#FF5A5F");

    BalanceData balance;
    CatchFlowConfig config;
    LyricsFile lyrics;
    bool running;

    AudioSource sfxSource;
    AudioSource musicSource;

    // UI
    Canvas canvas;
    RectTransform content;
    TextMeshProUGUI stageText;
    Image artistImage;
    TextMeshProUGUI artistPlaceholder;
    TextMeshProUGUI nameText;
    RectTransform timerBar;
    RectTransform timerFill;
    Image timerFillImage;
    TextMeshProUGUI questionText;
    readonly List<Button> optionButtons = new List<Button>();
    readonly List<TextMeshProUGUI> optionLabels = new List<TextMeshProUGUI>();
    readonly List<Image> optionImages = new List<Image>();
    TextMeshProUGUI rewardText;
    Button continueButton;
    TextMeshProUGUI continueLabel;

    int chosenIndex = -1;
    bool acceptingAnswers;
    bool continuePressed;

    // ───────────────────────────── Public API ─────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindAnyObjectByType<CatchFlowQuiz>() != null) return;
        var go = new GameObject("CatchFlowQuiz");
        DontDestroyOnLoad(go);
        go.AddComponent<CatchFlowQuiz>();
    }

    void HandleCatch(ArtistData artist, Action<bool> onFinished)
    {
        if (artist == null || running)
        {
            onFinished?.Invoke(false);
            return;
        }
        UIFactory.EnsureEventSystem();
        StartCoroutine(Run(artist, onFinished));
    }

    // ───────────────────────────── Setup ─────────────────────────────

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        CatchFlow.Handler = HandleCatch;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;

        LoadData();
        BuildUI();
        canvas.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        if (CatchFlow.Handler == (Action<ArtistData, Action<bool>>)HandleCatch) CatchFlow.Handler = null;
    }

    void LoadData()
    {
        if (balanceJson == null) balanceJson = Resources.Load<TextAsset>("balance");
        if (lyricsJson == null) lyricsJson = Resources.Load<TextAsset>("lyrics");

        if (balanceJson != null)
        {
            try { balance = JsonUtility.FromJson<BalanceData>(balanceJson.text); }
            catch (Exception e) { Debug.LogError($"[CatchFlow] balance.json is invalid: {e.Message}"); }
        }
        else Debug.LogWarning("[CatchFlow] Resources/balance.json not found. Using the default values.");

        config = balance?.catchFlow;
        if (config == null || !config.IsValid) config = CatchFlowConfig.Default();

        if (lyricsJson != null)
        {
            try { lyrics = JsonUtility.FromJson<LyricsFile>(lyricsJson.text); }
            catch (Exception e) { Debug.LogError($"[CatchFlow] lyrics.json is invalid: {e.Message}"); }
        }
        else Debug.LogError("[CatchFlow] Resources/lyrics.json not found. The capture has no questions.");
    }

    // ───────────────────────────── The flow ─────────────────────────────

    IEnumerator Run(ArtistData artist, Action<bool> onFinished)
    {
        running = true;

        var questions = PickQuestions(artist, config.rounds * config.questionsPerRound);
        if (questions == null)
        {
            Debug.LogWarning("[CatchFlow] No questions: the artist is caught directly so the demo isn't blocked.");
            PlayerProgress.MarkCaught(artist.id);
            PlayerProgress.AddRewards(artist.xpReward, artist.coinReward);
            GameEvents.RaiseArtistCaught(artist);
            running = false;
            onFinished?.Invoke(true);
            yield break;
        }

        ShowIntro(artist);
        canvas.gameObject.SetActive(true);
        StartMusic(artist.beatClip);
        Cue("catch_start");
        yield return Wait(1.2f);

        int next = 0;
        for (int round = 0; round < config.rounds; round++)
        {
            stageText.text = StageLabel(round);
            int correct = 0;

            for (int i = 0; i < config.questionsPerRound; i++)
            {
                bool answeredRight = false;
                yield return AskQuestion(questions[next++], ok => answeredRight = ok);
                if (answeredRight) correct++;

                int remaining = config.questionsPerRound - i - 1;
                if (correct >= config.correctToWinRound) break;               // round already won
                if (correct + remaining < config.correctToWinRound) break;    // can't be won any more
            }

            if (correct < config.correctToWinRound)
            {
                GameEvents.RaiseCatchFailed(artist);
                yield return ShowFail();
                Finish(onFinished, false);
                yield break;
            }

            if (round < config.rounds - 1)
                yield return RevealVoice(artist);
        }

        yield return ShowSuccess(artist);
        Finish(onFinished, true);
    }

    void Finish(Action<bool> onFinished, bool success)
    {
        musicSource.Stop();
        canvas.gameObject.SetActive(false);
        running = false;
        onFinished?.Invoke(success);
    }

    List<LyricQuestion> PickQuestions(ArtistData artist, int count)
    {
        var all = lyrics?.artists?.FirstOrDefault(a => a.artistId == artist.id)?.questions;
        if (all == null || all.Length == 0)
        {
            Debug.LogError($"[CatchFlow] lyrics.json has no questions for artistId = \"{artist.id}\".");
            return null;
        }

        var usable = all.Where(q => q != null && q.IsUsable).ToList();
        int skipped = all.Length - usable.Count;
        if (skipped > 0)
            Debug.LogWarning($"[CatchFlow] {skipped} question(s) skipped (TODO, or the answer isn't among the options).");

        if (usable.Count == 0)
        {
            Debug.LogError($"[CatchFlow] {artist.id} has no complete questions in lyrics.json.");
            return null;
        }
        if (usable.Count < count)
            Debug.LogWarning($"[CatchFlow] Only {usable.Count} usable questions, {count} are needed. Some will repeat.");

        var result = new List<LyricQuestion>(count);
        while (result.Count < count)
        {
            var batch = new List<LyricQuestion>(usable);
            Shuffle(batch);
            foreach (var q in batch)
            {
                if (result.Count == count) break;
                result.Add(q);
            }
        }
        return result;
    }

    IEnumerator AskQuestion(LyricQuestion q, Action<bool> result)
    {
        questionText.text = q.DisplayText;

        var options = q.options.Take(optionButtons.Count).ToList();
        if (!options.Contains(q.answer)) options[options.Count - 1] = q.answer;   // safety net
        if (config.shuffleOptions) Shuffle(options);
        int correctIndex = options.IndexOf(q.answer);

        SetQuizVisible(true);
        for (int i = 0; i < optionButtons.Count; i++)
        {
            bool visible = i < options.Count;
            optionButtons[i].gameObject.SetActive(visible);
            if (!visible) continue;
            optionLabels[i].text = options[i];
            optionImages[i].color = OptionColor;
        }

        chosenIndex = -1;
        acceptingAnswers = true;

        float duration = config.secondsPerQuestion;
        float timeLeft = duration;
        int lastTick = -1;
        while (timeLeft > 0f && chosenIndex < 0)
        {
            timeLeft -= Time.unscaledDeltaTime;
            SetTimer(Mathf.Clamp01(timeLeft / duration), timeLeft <= 3f);

            int second = Mathf.CeilToInt(timeLeft);
            if (second <= 3 && second > 0 && second != lastTick)
            {
                lastTick = second;
                Play(sfxTick);
            }
            yield return null;
        }
        acceptingAnswers = false;

        bool ok = chosenIndex == correctIndex;
        if (correctIndex >= 0) optionImages[correctIndex].color = CorrectColor;

        if (ok)
        {
            Play(sfxCorrect);
            Cue("lyric_correct");
        }
        else
        {
            if (chosenIndex >= 0) optionImages[chosenIndex].color = WrongColor;
            Play(sfxWrong);
            Vibrate();
            bool timedOut = chosenIndex < 0;
            if (timedOut) questionText.text += "\n\n<color=#FF5A5F>Timpul a expirat!</color>";
            Cue(timedOut ? "lyric_timeout" : "lyric_wrong");
        }

        result(ok);
        yield return Wait(ok ? 0.8f : 1.5f);
    }

    IEnumerator RevealVoice(ArtistData artist)
    {
        SetQuizVisible(false);
        stageText.text = StageLabel(1);
        questionText.text = artist.voiceHint != null ? "Ascultă..." : "Rundă câștigată! Te apropii...";

        float wait = 1.5f;
        if (artist.voiceHint != null)
        {
            musicSource.volume = beatVolume * 0.3f;
            sfxSource.PlayOneShot(artist.voiceHint);
            wait = Mathf.Max(wait, artist.voiceHint.length + 0.3f);
        }

        // The silhouette lights up a little: a sign that we're getting closer.
        if (artistImage.sprite != null) artistImage.color = new Color(0.25f, 0.25f, 0.3f, 1f);

        yield return Wait(wait);
        musicSource.volume = beatVolume;
    }

    IEnumerator ShowSuccess(ArtistData artist)
    {
        musicSource.Stop();
        SetQuizVisible(false);
        stageText.text = StageLabel(2);
        Play(sfxSuccess);
        Vibrate();

        // Reveal: the portrait (or the silhouette) in full color and the name with a "pop" animation.
        if (artist.portrait != null) artistImage.sprite = artist.portrait;
        if (artistImage.sprite != null)
        {
            artistImage.color = Color.white;
            artistPlaceholder.gameObject.SetActive(false);
        }
        nameText.text = artist.displayName;
        StartCoroutine(Pop(nameText.rectTransform));
        StartCoroutine(Shake(content, 0.35f, 18f));

        int xp = artist.xpReward > 0 ? artist.xpReward : balance?.rewards?.catchXp ?? 100;
        int coins = artist.coinReward > 0 ? artist.coinReward : balance?.rewards?.catchCoins ?? 50;
        Vector2Int added = PlayerProgress.AddRewards(xp, coins);
        PlayerProgress.MarkCaught(artist.id);
        GameEvents.RaiseArtistCaught(artist);
        Cue("catch_success");

        float hype = Mathf.Clamp(PlayerProgress.Data.hype, PlayerProgress.MinHype, PlayerProgress.MaxHype);
        questionText.text = "L-ai prins!";
        rewardText.text = $"+{added.x} XP     +{added.y} Beach Coins" +
                          (hype > 1.01f ? $"\n<size=70%>Hype x{hype:0.0}</size>" : "");
        rewardText.gameObject.SetActive(true);

        yield return WaitForContinue("Continuă");
    }

    IEnumerator ShowFail()
    {
        musicSource.Stop();
        SetQuizVisible(false);
        Play(sfxFail);
        Vibrate();
        Cue("catch_fail");
        questionText.text = "A scăpat...\n<size=70%>Revine mai târziu. Mai încearcă!</size>";
        yield return WaitForContinue("Închide");
    }

    IEnumerator WaitForContinue(string label)
    {
        continueLabel.text = label;
        continueButton.gameObject.SetActive(true);
        continuePressed = false;
        while (!continuePressed) yield return null;
        continueButton.gameObject.SetActive(false);
        rewardText.gameObject.SetActive(false);
    }

    // ───────────────────────────── Visual state ─────────────────────────────

    void ShowIntro(ArtistData artist)
    {
        nameText.text = "???";
        nameText.rectTransform.localScale = Vector3.one;
        rewardText.gameObject.SetActive(false);
        continueButton.gameObject.SetActive(false);
        stageText.text = StageLabel(0);
        questionText.text = artist.isSecret ? "Un artist secret! Arată că ești fan adevărat." : "Arată că-i știi piesele!";

        // Silhouette: the silhouette sprite or, if it's missing, the portrait colored black.
        artistImage.sprite = artist.silhouette != null ? artist.silhouette : artist.portrait;
        bool hasSprite = artistImage.sprite != null;
        artistImage.color = hasSprite ? (artist.silhouette != null ? Color.white : Color.black) : Color.clear;
        artistPlaceholder.gameObject.SetActive(!hasSprite);

        SetQuizVisible(false);
    }

    void SetQuizVisible(bool visible)
    {
        timerBar.gameObject.SetActive(visible);
        foreach (var b in optionButtons) b.gameObject.SetActive(visible);
    }

    void SetTimer(float fraction, bool warning)
    {
        timerFill.anchorMax = new Vector2(fraction, 1f);
        timerFillImage.color = warning ? TimerWarningColor : Accent;
    }

    string StageLabel(int stage)
    {
        switch (stage)
        {
            case 0: return "Etapa 1/3 · Silueta";
            case 1: return "Etapa 2/3 · Vocea";
            default: return "Etapa 3/3 · Numele";
        }
    }

    // ───────────────────────────── UI built from code ─────────────────────────────

    void BuildUI()
    {
        canvas = UIFactory.CreateCanvas("CatchFlow_Canvas", 100, transform);

        var background = UIFactory.CreateImage("Background", canvas.transform, BackgroundColor);
        UIFactory.Stretch(background.rectTransform);

        content = UIFactory.CreateRect("Content", canvas.transform);
        UIFactory.Stretch(content, 60, 60, 110, 80);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 20;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        stageText = UIFactory.CreateText("Stage", content, "", 40, Accent);
        UIFactory.SetHeight(stageText, 60);

        var frame = UIFactory.CreateImage("ArtistFrame", content, new Color(1f, 1f, 1f, 0.06f));
        UIFactory.SetHeight(frame, 420);
        artistImage = UIFactory.CreateImage("Artist", frame.transform, Color.clear);
        artistImage.preserveAspect = true;
        artistImage.raycastTarget = false;
        UIFactory.Stretch(artistImage.rectTransform, 20, 20, 20, 20);
        artistPlaceholder = UIFactory.CreateText("Placeholder", frame.transform, "?", 260, new Color(1f, 1f, 1f, 0.35f));
        UIFactory.Stretch(artistPlaceholder.rectTransform);

        nameText = UIFactory.CreateText("Name", content, "???", 90, Color.white);
        nameText.fontStyle = FontStyles.Bold;
        UIFactory.SetHeight(nameText, 120);

        var timerBackground = UIFactory.CreateImage("TimerBar", content, new Color(1f, 1f, 1f, 0.15f));
        UIFactory.SetHeight(timerBackground, 22);
        timerBar = timerBackground.rectTransform;
        timerFillImage = UIFactory.CreateImage("Fill", timerBar, Accent);
        timerFill = timerFillImage.rectTransform;
        UIFactory.Stretch(timerFill);

        questionText = UIFactory.CreateText("Question", content, "", 50, Color.white);
        UIFactory.SetHeight(questionText, 260);

        for (int i = 0; i < 4; i++)
        {
            int index = i;
            var button = UIFactory.CreateButton($"Option{i + 1}", content, "", OptionColor, OptionTextColor, 44,
                () => { if (acceptingAnswers) chosenIndex = index; }, out var label, out var image);
            UIFactory.SetHeight(button, 110);
            optionButtons.Add(button);
            optionLabels.Add(label);
            optionImages.Add(image);
        }

        rewardText = UIFactory.CreateText("Rewards", content, "", 56, Accent);
        rewardText.fontStyle = FontStyles.Bold;
        UIFactory.SetHeight(rewardText, 160);

        continueButton = UIFactory.CreateButton("Continue", content, "Continuă", Accent, Color.white, 50,
            () => continuePressed = true, out continueLabel, out _);
        UIFactory.SetHeight(continueButton, 130);
    }

    // ───────────────────────────── Helpers ─────────────────────────────

    void StartMusic(AudioClip clip)
    {
        musicSource.Stop();
        if (clip == null) return;
        musicSource.clip = clip;
        musicSource.volume = beatVolume;
        musicSource.Play();
    }

    void Play(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip);
    }

    static void Vibrate()
    {
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    static void Cue(string lineId) => ShellyLines.Say(lineId);

    static IEnumerator Wait(float seconds) => new WaitForSecondsRealtime(seconds);

    static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    static IEnumerator Pop(RectTransform target)
    {
        const float duration = 0.45f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            // 0.3 → 1.15 → 1.0
            float scale = p < 0.7f ? Mathf.Lerp(0.3f, 1.15f, p / 0.7f) : Mathf.Lerp(1.15f, 1f, (p - 0.7f) / 0.3f);
            target.localScale = Vector3.one * scale;
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    static IEnumerator Shake(RectTransform target, float duration, float strength)
    {
        Vector2 start = target.anchoredPosition;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float falloff = 1f - Mathf.Clamp01(t / duration);
            target.anchoredPosition = start + UnityEngine.Random.insideUnitCircle * strength * falloff;
            yield return null;
        }
        target.anchoredPosition = start;
    }
}
}
