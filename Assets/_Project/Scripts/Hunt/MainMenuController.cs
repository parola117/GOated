using BeachPleaseGo.AR;
using BeachPleaseGo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeachPleaseGo.Hunt
{
    /// <summary>
    /// Temporary main menu built from code. The colleague's real MainMenu (UI prefabs) replaces it later;
    /// keep the scene name "MainMenu" so navigation keeps working.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private TextMeshProUGUI _info;

        private void Start()
        {
            var ui = new RuntimeUI("Menu UI");
            ui.AddText(new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.9f), 90, "<b>BeachPleaseGO</b>", false);
            _info = ui.AddText(new Vector2(0.05f, 0.6f), new Vector2(0.95f, 0.7f), 34, "", false);

            ui.AddButton(new Vector2(0.1f, 0.44f), new Vector2(0.9f, 0.54f), "Vânătoare", () => SceneManager.LoadScene(SceneNames.Hunt));
            ui.AddButton(new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.42f), "Admin: scanează scena", () => SceneManager.LoadScene(SceneNames.AdminScan));
            ui.AddButton(new Vector2(0.1f, 0.08f), new Vector2(0.48f, 0.15f), "Reset progres", ResetProgress);
            ui.AddButton(new Vector2(0.52f, 0.08f), new Vector2(0.9f, 0.15f), "Uită anchor-ele", ForgetAnchors);
            Refresh();
        }

        private void ResetProgress()
        {
            PlayerProgress.ResetAll();
            Refresh();
        }

        private void ForgetAnchors()
        {
            SpawnPointStore.ResetLocal();
            Refresh();
        }

        private void Refresh()
        {
            var data = PlayerProgress.Data;
            var anchors = 0;
            foreach (var spot in SpawnPointStore.Spots)
            {
                if (!string.IsNullOrEmpty(spot.cloudAnchorId))
                {
                    anchors++;
                }
            }

            _info.text = $"XP: {data.xp} · Monede: {data.coins} · Artiști prinși: {data.caughtArtistIds.Count}\n" +
                         $"Spoturi scanate: {anchors}/{SpawnPointStore.Spots.Count}";
        }
    }
}
