using UnityEngine;
using UnityEngine.SceneManagement;

namespace PearlPanic
{
    /// <summary>
    /// Safety net: if a scene is opened that has no Pearl Panic controller in it (for example a fresh
    /// SampleScene), this adds the right one so pressing Play always starts the game.
    /// The MainMenu and Game scenes already contain their controllers, so normally this does nothing.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureController(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureController(scene);

        static void EnsureController(Scene scene)
        {
            if (Object.FindAnyObjectByType<MainMenuController>() != null) return;
            if (Object.FindAnyObjectByType<GameManager>() != null) return;

            var go = new GameObject(scene.name == SceneNames.Game ? "Game Manager" : "Main Menu");
            if (scene.name == SceneNames.Game) go.AddComponent<GameManager>();
            else go.AddComponent<MainMenuController>();
        }
    }
}
