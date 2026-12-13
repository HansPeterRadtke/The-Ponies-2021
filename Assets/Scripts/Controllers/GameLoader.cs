using System.Collections;
using PoneCrafter;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Controllers {

/// <summary>
/// Controller for the load screen that is responsible for activating the load functions of other components and
/// continuing to the property scene when done loading.
/// </summary>
public class GameLoader : MonoBehaviour {
    private IEnumerator Start() {
        yield return LoadGame();
    }

    /// <summary>
    /// Coroutine that loads all game content while the game displays the loading screen.
    /// </summary>
    private IEnumerator LoadGame() {
        yield return PoneCrafterImporter.Instance.Import();
        yield return ContentController.Instance.LoadContent();
        MusicController.Instance.LoadAllMusic();

        SceneManager.LoadScene("PropertyScene");
    }
}

}