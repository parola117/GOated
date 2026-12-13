using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using BeachPleaseGo.Core;
using BeachPleaseGo.Hunt;
using BeachPleaseGo.Progression;
using BeachPleaseGo.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    static readonly Color BackgroundColor = BpgTheme.Hex("#070A15", 0.94f);
    static readonly Color Accent = BpgTheme.BpLime;
    static readonly Color OptionColor = BpgTheme.Hex("#161D33");
    static readonly Color OptionBorderColor = BpgTheme.Hex("#33416B");
    static readonly Color OptionTextColor = BpgTheme.TextPrimary;
    static readonly Color CorrectColor = BpgTheme.BpLime;
    static readonly Color WrongColor = BpgTheme.Danger;
    static readonly Color TimerWarningColor = BpgTheme.Danger;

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
    readonly List<Image> optionBorders = new List<Image>();
    TextMeshProUGUI rewardText;
    Button continueButton;
    TextMeshProUGUI continueLabel;
    BpgArtistRevealOverlay revealOverlay;

    int chosenIndex = -1;
    bool acceptingAnswers;
    bool continuePressed;
    bool goToCatalogueAfterCatch;
    string lastCaughtArtistId;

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
        revealOverlay?.Hide();
        if (content != null) content.gameObject.SetActive(true);
        canvas.gameObject.SetActive(false);
        running = false;
        onFinished?.Invoke(success);

        if (success && goToCatalogueAfterCatch)
        {
            goToCatalogueAfterCatch = false;
            var appUi = FindAnyObjectByType<BeachPleaseAppUI>();
            if (appUi != null)
            {
                appUi.ShowScreen(BpgScreen.Catalogue);
            }
            else
            {
                BeachPleaseNavigation.RequestScreen(BpgScreen.Catalogue, lastCaughtArtistId);
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
        }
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
            optionLabels[i].color = OptionTextColor;
            optionImages[i].color = OptionColor;
            if (i < optionBorders.Count && optionBorders[i] != null)
                optionBorders[i].color = OptionBorderColor;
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
        if (correctIndex >= 0)
        {
            optionImages[correctIndex].color = CorrectColor;
            optionLabels[correctIndex].color = BpgTheme.TextInverse;
            if (correctIndex < optionBorders.Count && optionBorders[correctIndex] != null)
                optionBorders[correctIndex].color = BpgTheme.BpChartreuse;
        }

        if (ok)
        {
            Play(sfxCorrect);
            Cue("lyric_correct");
        }
        else
        {
            if (chosenIndex >= 0)
            {
                optionImages[chosenIndex].color = WrongColor;
                optionLabels[chosenIndex].color = Color.white;
                if (chosenIndex < optionBorders.Count && optionBorders[chosenIndex] != null)
                    optionBorders[chosenIndex].color = WrongColor;
            }
            Play(sfxWrong);
            Vibrate();
            StartCoroutine(Shake(content, 0.25f, 14f));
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

        // The silhouette lights up in soft royal purple: a sign that we're getting closer.
        if (artistImage.sprite != null) artistImage.color = BpgTheme.SubPurpleSoft;
        StartCoroutine(Pop(nameText.rectTransform));

        yield return Wait(wait);
        musicSource.volume = beatVolume;
    }

    IEnumerator ShowSuccess(ArtistData artist)
    {
        musicSource.Stop();
        SetQuizVisible(false);
        Play(sfxSuccess);
        Vibrate();

        int xp = artist.xpReward > 0 ? artist.xpReward : balance?.rewards?.catchXp ?? 100;
        int coins = artist.coinReward > 0 ? artist.coinReward : balance?.rewards?.catchCoins ?? 50;
        Vector2Int added = PlayerProgress.AddRewards(xp, coins);
        PlayerProgress.MarkCaught(artist.id);
        GameEvents.RaiseArtistCaught(artist);
        Cue("catch_success");

        // Seamless victory transition directly into Screen 04 (Collectible Artist Revealed Card + FE!N equalizer!)
        lastCaughtArtistId = artist.id;
        goToCatalogueAfterCatch = false;
        continuePressed = false;
        content.gameObject.SetActive(false);

        var profile = BpgArtistProfile.FromArtistData(artist, added.x);
        revealOverlay.Show(
            profile,
            onCollect: () =>
            {
                goToCatalogueAfterCatch = true;
                continuePressed = true;
            },
            onKeepExploring: () =>
            {
                goToCatalogueAfterCatch = false;
                continuePressed = true;
            });

        while (!continuePressed) yield return null;
        revealOverlay.Hide();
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
        goToCatalogueAfterCatch = false;
        revealOverlay?.Hide();
        if (content != null) content.gameObject.SetActive(true);

        nameText.text = "???";
        nameText.rectTransform.localScale = Vector3.one;
        rewardText.gameObject.SetActive(false);
        continueButton.gameObject.SetActive(false);
        stageText.text = StageLabel(0);
        questionText.text = artist.isSecret ? "Un artist secret! Arată că ești fan adevărat." : "Arată că-i știi piesele!";

        // Silhouette: custom silhouette sprite -> darkened portrait -> Figma mystery silhouette icon.
        var fallbackSil = BpgSprites.LoadFigma("Icon_Silhouette");
        if (artist.silhouette != null)
        {
            artistImage.sprite = artist.silhouette;
            artistImage.color = Color.white;
        }
        else if (artist.portrait != null)
        {
            artistImage.sprite = artist.portrait;
            artistImage.color = BpgTheme.Hex("#0A0D18");
        }
        else if (fallbackSil != null)
        {
            artistImage.sprite = fallbackSil;
            artistImage.color = Color.white;
        }
        else
        {
            artistImage.sprite = null;
            artistImage.color = Color.clear;
        }
        artistPlaceholder.gameObject.SetActive(artistImage.sprite == null);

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
        timerFillImage.color = warning ? TimerWarningColor : BpgTheme.BpChartreuse;
    }

    string StageLabel(int stage)
    {
        switch (stage)
        {
            case 0: return "ETAPA 1/3 · SILUETA";
            case 1: return "ETAPA 2/3 · VOCEA";
            default: return "ETAPA 3/3 · NUMELE";
        }
    }

    // ───────────────────────────── UI built from code ─────────────────────────────

    void BuildUI()
    {
        canvas = BpgUiKit.CreatePortraitCanvas("CatchFlow_Canvas", 100, transform);

        var background = UIFactory.CreateImage("Background", canvas.transform, BackgroundColor);
        UIFactory.Stretch(background.rectTransform);

        var safeRoot = BpgUiKit.CreateSafeAreaRoot(canvas.transform);

        content = UIFactory.CreateRect("Content", safeRoot);
        UIFactory.Stretch(content, BpgTheme.Px(20), BpgTheme.Px(20), BpgTheme.Px(18), BpgTheme.Px(22));
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = BpgTheme.Px(14);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // Top Stage Pill
        var stageRow = UIFactory.CreateRect("StageRow", content);
        var srHlg = stageRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        srHlg.childAlignment = TextAnchor.MiddleCenter;
        srHlg.childControlWidth = true;
        srHlg.childControlHeight = true;
        srHlg.childForceExpandWidth = false;
        srHlg.childForceExpandHeight = false;
        var stagePill = BpgUiKit.CreateBadgePill("StagePill", stageRow, "ETAPA 1/3 · SILUETA", BpgTheme.SubPurpleSoft,
            BpgTheme.WithAlpha(BpgTheme.SubPurple, 0.2f), true, 10.5f, 14f, 6f);
        stageText = stagePill.GetComponentInChildren<TextMeshProUGUI>();

        // Rounded Artist Silhouette Card
        var frame = BpgUiKit.CreateRoundedBox("ArtistFrame", content, BpgTheme.SubPurpleDark, 24, BpgTheme.BorderPurple, 1.4f, false);
        BpgUiKit.SetPreferredSize(frame.rectTransform, -1f, BpgTheme.Px(180));
        artistImage = UIFactory.CreateImage("Artist", frame.transform, Color.clear);
        artistImage.preserveAspect = true;
        artistImage.raycastTarget = false;
        UIFactory.Stretch(artistImage.rectTransform, BpgTheme.Px(22), BpgTheme.Px(22), BpgTheme.Px(22), BpgTheme.Px(22));
        artistPlaceholder = BpgUiKit.CreateLabel("Placeholder", frame.transform, "?", 76f, BpgTheme.WithAlpha(BpgTheme.SubPurpleSoft, 0.55f), true, TextAlignmentOptions.Center);
        UIFactory.Stretch(artistPlaceholder.rectTransform);

        // Mystery Name Heading
        nameText = BpgUiKit.CreateLabel("Name", content, "???", 30f, BpgTheme.TextPrimary, true, TextAlignmentOptions.Center, 1.2f);
        BpgUiKit.SetPreferredSize(nameText.rectTransform, -1f, BpgTheme.Px(40));

        // Rounded Lime Countdown Bar
        timerBar = BpgUiKit.CreateProgressBar("TimerBar", content, 8f, 1f, BpgTheme.BpChartreuse, BpgTheme.BpChartreuse, "quiz_timer", out timerFill);
        timerFillImage = timerFill.GetComponent<Image>();

        // Frosted Question Prompt Card
        var qCard = BpgUiKit.CreateRoundedBox("QuestionCard", content, BpgTheme.SurfaceBase, 20, BpgTheme.BorderSubtle, 1.1f, false);
        BpgUiKit.SetPreferredSize(qCard.rectTransform, -1f, BpgTheme.Px(116));
        var qVlg = qCard.gameObject.AddComponent<VerticalLayoutGroup>();
        qVlg.padding = new RectOffset(
            Mathf.RoundToInt(BpgTheme.Px(16)), Mathf.RoundToInt(BpgTheme.Px(16)),
            Mathf.RoundToInt(BpgTheme.Px(14)), Mathf.RoundToInt(BpgTheme.Px(14)));
        qVlg.childAlignment = TextAnchor.MiddleCenter;
        qVlg.childControlWidth = true;
        qVlg.childControlHeight = true;
        qVlg.childForceExpandWidth = true;
        qVlg.childForceExpandHeight = true;

        questionText = BpgUiKit.CreateLabel("Question", qCard.transform, "", 16.5f, BpgTheme.TextPrimary, false, TextAlignmentOptions.Center, 0f, true);
        questionText.lineSpacing = 8f;

        // 4 Rounded Answer Option Buttons
        optionButtons.Clear();
        optionLabels.Clear();
        optionImages.Clear();
        optionBorders.Clear();
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            var button = BpgUiKit.CreatePillButton(
                $"Option{i + 1}", content, "", 54f,
                OptionColor, OptionTextColor, OptionBorderColor,
                () => { if (acceptingAnswers) chosenIndex = index; },
                out var label, out var image, 15f, true);
            optionButtons.Add(button);
            optionLabels.Add(label);
            optionImages.Add(image);
            optionBorders.Add(image.transform.Find("Border")?.GetComponent<Image>());
        }

        rewardText = BpgUiKit.CreateLabel("Rewards", content, "", 18f, Accent, true, TextAlignmentOptions.Center, 0f, true);
        BpgUiKit.SetPreferredSize(rewardText.rectTransform, -1f, BpgTheme.Px(54));

        continueButton = BpgUiKit.CreatePillButton(
            "Continue", content, "Continuă", 52f,
            Accent, BpgTheme.TextInverse, null,
            () => continuePressed = true, out continueLabel, out _, 15f, true);

        // Screen 04 Collectible Artist Reveal Overlay (shown automatically on quiz victory!)
        revealOverlay = new BpgArtistRevealOverlay(safeRoot);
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
