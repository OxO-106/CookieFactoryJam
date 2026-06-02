using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RestartButtonConnector : MonoBehaviour
{
    private Button quickRestartButton;
    private Button resultRestartButton;
    private RectTransform quickRestartRect;
    private RectTransform resultRestartRect;

    private void Update()
    {
        FindAndConnectButtons();
        KeepCursorVisibleOnResultScreen();

        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }

        if (Input.GetMouseButtonDown(0))
        {
            CheckManualButtonClick();
        }
    }

    private void LateUpdate()
    {
        KeepCursorVisibleOnResultScreen();
    }

    private void FindAndConnectButtons()
    {
        if (quickRestartButton == null)
        {
            quickRestartButton = FindButtonByName("ResetOrderButton");

            if (quickRestartButton != null)
            {
                quickRestartRect = quickRestartButton.GetComponent<RectTransform>();
                quickRestartButton.onClick.RemoveAllListeners();
                quickRestartButton.onClick.AddListener(RestartGame);
                Debug.Log("Connected ResetOrderButton.");
            }
        }

        if (resultRestartButton == null)
        {
            resultRestartButton = FindButtonByName("RestartButton");

            if (resultRestartButton != null)
            {
                resultRestartRect = resultRestartButton.GetComponent<RectTransform>();
                resultRestartButton.onClick.RemoveAllListeners();
                resultRestartButton.onClick.AddListener(RestartGame);
                Debug.Log("Connected RestartButton.");
            }
        }
    }

    private Button FindButtonByName(string buttonName)
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            if (button.gameObject.name == buttonName)
            {
                return button;
            }
        }

        return null;
    }

    private void KeepCursorVisibleOnResultScreen()
    {
        GameObject resultPanel = GameObject.Find("CafeResultPanel");

        if (resultPanel == null)
        {
            return;
        }

        if (!resultPanel.activeInHierarchy)
        {
            return;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CheckManualButtonClick()
    {
        Vector2 mousePosition = Input.mousePosition;

        if (resultRestartRect != null && resultRestartButton != null && resultRestartButton.gameObject.activeInHierarchy)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(resultRestartRect, mousePosition))
            {
                RestartGame();
                return;
            }
        }

        if (quickRestartRect != null && quickRestartButton != null && quickRestartButton.gameObject.activeInHierarchy)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(quickRestartRect, mousePosition))
            {
                RestartGame();
                return;
            }
        }
    }

    public void RestartGame()
    {
        Debug.Log("Restart triggered.");

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        Scene currentScene = SceneManager.GetActiveScene();

#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(currentScene.path))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                currentScene.path,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
            return;
        }
#endif

        if (currentScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(currentScene.buildIndex);
            return;
        }

        SceneManager.LoadScene(currentScene.name);
    }
}