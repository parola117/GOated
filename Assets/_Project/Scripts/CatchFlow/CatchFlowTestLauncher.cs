using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// For testing only (Test_CatchFlow scene): a button that starts the capture, without AR.
/// If you don't set an ArtistData, it creates a temporary "Travis Scott" one.
/// </summary>
public class CatchFlowTestLauncher : MonoBehaviour
{
    [SerializeField] ArtistData artist;
    [Tooltip("Deletes the save at Play, so every test starts from 0")]
    [SerializeField] bool resetProgressOnPlay;

    TextMeshProUGUI statusText;
    TextMeshProUGUI progressText;
    Button startButton;

    void Start()
    {
        if (resetProgressOnPlay) PlayerProgress.ResetProgress();

        var canvas = UIFactory.CreateCanvas("TestLauncher_Canvas", 0, transform);
        var bg = UIFactory.CreateImage("Background", canvas.transform, UIFactory.Hex("#14142B"));
        UIFactory.Stretch(bg.rectTransform);

        var column = UIFactory.CreateRect("Column", canvas.transform);
        UIFactory.Stretch(column, 80, 80, 400, 400);
        var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 30;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var title = UIFactory.CreateText("Title", column, "Test CatchFlow", 64, Color.white);
        UIFactory.SetHeight(title, 100);

        progressText = UIFactory.CreateText("Progress", column, "", 40, new Color(1f, 1f, 1f, 0.7f));
        UIFactory.SetHeight(progressText, 120);

        startButton = UIFactory.CreateButton("Start", column, "Pornește captura", UIFactory.Hex("#FF8A00"), Color.white,
            50, Launch, out _, out _);
        UIFactory.SetHeight(startButton, 150);

        var resetButton = UIFactory.CreateButton("Reset", column, "Reset progres", new Color(1f, 1f, 1f, 0.15f),
            Color.white, 40, () => PlayerProgress.ResetProgress(), out _, out _);
        UIFactory.SetHeight(resetButton, 110);

        statusText = UIFactory.CreateText("Status", column, "", 44, Color.white);
        UIFactory.SetHeight(statusText, 100);

        PlayerProgress.OnChanged += RefreshProgress;
        RefreshProgress();
    }

    void OnDestroy()
    {
        PlayerProgress.OnChanged -= RefreshProgress;
    }

    void Launch()
    {
        if (artist == null) artist = CreateTemporaryArtist();

        startButton.interactable = false;
        statusText.text = "";
        CatchFlow.Begin(artist, success =>
        {
            statusText.text = success ? "<color=#3DDC84>Captură reușită!</color>" : "<color=#FF5A5F>A scăpat.</color>";
            startButton.interactable = true;
        });
    }

    void RefreshProgress()
    {
        var d = PlayerProgress.Data;
        progressText.text = $"XP: {d.xp}   ·   Beach Coins: {d.coins}   ·   Hype x{d.hype:0.0}\nArtiști prinși: {d.caught.Count}";
    }

    static ArtistData CreateTemporaryArtist()
    {
        var a = ScriptableObject.CreateInstance<ArtistData>();
        a.id = "travis_scott";
        a.displayName = "Travis Scott";
        a.isSecret = true;
        a.name = "Travis Scott (temporar)";
        return a;
    }
}
