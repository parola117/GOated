using BeachPleaseGo.UI;
using UnityEngine;

namespace BeachPleaseGo.Hunt
{
    /// <summary>
    /// Entry controller for the MainMenu scene. Boots the full Beach Please Go Figma-matched UI
    /// (Live Map, Main Menu, Mystery Encounter, Artist Revealed, Catalogue, Quests &amp; Admin/Demo tools).
    /// Keeps the exact MainMenuController class name and scene GUID so MainMenu.unity works seamlessly.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private void Start()
        {
            if (GetComponent<BeachPleaseAppUI>() == null)
            {
                gameObject.AddComponent<BeachPleaseAppUI>();
            }
        }
    }
}
