using UnityEngine.SceneManagement;

// Opens a scene by name. In the Editor this also works for scenes missing from the build list.
public static class SceneLoader
{
    public static void Load(string scene)
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            "Assets/Scenes/" + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene);
#endif
    }
}
