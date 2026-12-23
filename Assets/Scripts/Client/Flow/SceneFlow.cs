using UnityEngine;
using UnityEngine.SceneManagement;

internal static class SceneFlow
{
    internal static AsyncOperation LoadBootstrapAsync() =>
        SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);

    internal static AsyncOperation LoadMainMenuAsync() =>
        SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);

    internal static void BeginGameFromSlot(int slotNumber)
    {
        GameRoot root = GameRoot.Instance;
        root.Save.SelectSlot(slotNumber);
        root.UI.ClosePanel(UIConst.SaveSlotPanel);
        root.Game.BeginLoading();
    }

    internal static AsyncOperation LoadGameplayAsync() =>
        SceneManager.LoadSceneAsync(SceneNames.Gameplay, LoadSceneMode.Single);

    internal static void RestartGame()
    {
        GameRoot.Instance.Game.BeginLoading();
        SceneManager.LoadScene(SceneNames.Gameplay);
    }

    internal static void ReturnToMainMenu()
    {
        GameRoot.Instance.Game.EnterMainMenu();
        SceneManager.LoadScene(SceneNames.MainMenu);
    }
}
