using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

public class OrderDelivery : MonoBehaviour
{
    [Header("Order Settings")]
    public int goalCount = 12;

    [Header("Timer")]
    public float totalTime = 120f;
    public float lowTimeWarning = 20f;

    private float timeRemaining;
    private bool timerRunning;
    private bool orderComplete;
    private bool timeUp;
    private bool readyMessageShown;
    private bool halfwayMessageShown;
    private bool lowTimeMessageShown;

    [Header("UI References")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI feedbackText;
    public TextMeshProUGUI goalText;
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI cookieText;
    public TextMeshProUGUI resultTitleText;
    public TextMeshProUGUI resultBodyText;
    public Button quickRestartButton;
    public Button resultRestartButton;

    [Header("Feedback Timing")]
    public float messageDuration = 2.35f;
    private float messageTimer;

    private Canvas canvas;
    private GameObject hudRoot;
    private GameObject toastPanel;
    private GameObject resultPanel;

    private readonly List<Image> progressPips = new List<Image>();
    private readonly List<TextMeshProUGUI> stationRows = new List<TextMeshProUGUI>();

    private readonly Color darkBrown = new Color(0.075f, 0.045f, 0.025f, 0.92f);
    private readonly Color softBrown = new Color(0.18f, 0.105f, 0.055f, 0.94f);
    private readonly Color cream = new Color(1f, 0.92f, 0.76f, 1f);
    private readonly Color mutedCream = new Color(0.78f, 0.68f, 0.53f, 1f);
    private readonly Color gold = new Color(1f, 0.68f, 0.22f, 1f);
    private readonly Color green = new Color(0.55f, 1f, 0.55f, 1f);
    private readonly Color red = new Color(1f, 0.35f, 0.32f, 1f);
    private readonly Color warning = new Color(1f, 0.50f, 0.18f, 1f);
    private readonly Color emptyPip = new Color(0.22f, 0.16f, 0.10f, 1f);

    private void Start()
    {
        SetupCanvas();
        EnsureEventSystem();
        RemoveOldGeneratedHUD();
        BuildCafeHUD();
        RestartOrder("New order: one dozen cookies.");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartOrder("Fresh order started.");
            return;
        }

        if (!orderComplete && !timeUp)
        {
            UpdateTimer();
            CheckMilestoneMessages();
        }

        UpdateMessageTimer();
        UpdateAllUI();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (orderComplete || timeUp)
        {
            return;
        }

        if (!other.CompareTag("Player"))
        {
            return;
        }

        TryDeliverOrder();
    }

    private void RestartOrder(string startMessage)
    {
        Time.timeScale = 1f;

        timeRemaining = totalTime;
        timerRunning = true;
        orderComplete = false;
        timeUp = false;
        readyMessageShown = false;
        halfwayMessageShown = false;
        lowTimeMessageShown = false;
        messageTimer = 0f;

        HideAllResultPanels();
        HideAllToastPanels();
        ClearSpawnedCookies();

        if (PlayerCookies.instance != null)
        {
            PlayerCookies.instance.SetOrderGoal(goalCount);
            PlayerCookies.instance.cookieCounter = cookieText;
            PlayerCookies.instance.ResetCookies();
        }

        UpdateAllUI();
        ShowFeedback(startMessage);
    }

    private void SetupCanvas()
    {
        canvas = FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void EnsureEventSystem()
    {
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem != null)
        {
            return;
        }

        GameObject eventObj = new GameObject("EventSystem");
        eventObj.AddComponent<EventSystem>();
        eventObj.AddComponent<StandaloneInputModule>();
    }

    private void RemoveOldGeneratedHUD()
    {
        string[] oldNames =
        {
            "ShantiCafeHUD",
            "OrderTicket",
            "OrderTicketCard",
            "CafeTopRightHUD",
            "TopRightHUD",
            "CafeToast",
            "OrderToast",
            "ResetOrderButton",
            "RestartButton",
            "DebugAddCookieButton",
            "OrderProgressBackground",
            "OrderProgressBarBack",
            "CafeResultPanel"
        };

        foreach (string oldName in oldNames)
        {
            GameObject oldObj = GameObject.Find(oldName);
            if (oldObj != null)
            {
                Destroy(oldObj);
            }
        }

        GameObject oldCounter = GameObject.Find("CookieCounter");
        if (oldCounter != null)
        {
            oldCounter.SetActive(false);
        }
    }

    private void BuildCafeHUD()
    {
        progressPips.Clear();
        stationRows.Clear();

        hudRoot = new GameObject("ShantiCafeHUD");
        hudRoot.transform.SetParent(canvas.transform, false);

        RectTransform rootRect = hudRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        BuildOrderTicket();
        BuildTopRightHUD();
        BuildToast();
        BuildQuickRestartButton();
        BuildResultPanel();
    }

    private void BuildOrderTicket()
    {
        GameObject ticket = CreatePanel(
            "OrderTicketCard",
            hudRoot.transform,
            new Vector2(0f, 1f),
            new Vector2(24f, -24f),
            new Vector2(330f, 230f),
            darkBrown,
            false
        );

        TextMeshProUGUI headerText = CreateText(
            "TicketHeader",
            ticket.transform,
            new Vector2(0f, 1f),
            new Vector2(16f, -13f),
            new Vector2(290f, 24f),
            15,
            TextAlignmentOptions.Left
        );
        headerText.text = "CAFE ORDER";
        headerText.color = gold;

        goalText = CreateText(
            "TicketItem",
            ticket.transform,
            new Vector2(0f, 1f),
            new Vector2(16f, -42f),
            new Vector2(290f, 28f),
            20,
            TextAlignmentOptions.Left
        );

        progressText = CreateText(
            "TicketStatus",
            ticket.transform,
            new Vector2(0f, 1f),
            new Vector2(16f, -72f),
            new Vector2(290f, 22f),
            14,
            TextAlignmentOptions.Left
        );

        BuildCookiePips(ticket.transform);

        TextMeshProUGUI stationHeader = CreateText(
            "StationHeader",
            ticket.transform,
            new Vector2(0f, 1f),
            new Vector2(16f, -130f),
            new Vector2(290f, 20f),
            13,
            TextAlignmentOptions.Left
        );
        stationHeader.text = "STATIONS";
        stationHeader.color = gold;

        AddStationRow(ticket.transform, "1. Collect cookies", -153f);
        AddStationRow(ticket.transform, "2. Return to counter", -176f);
        AddStationRow(ticket.transform, "3. Serve customer", -199f);
    }

    private void BuildCookiePips(Transform parent)
    {
        float startX = 16f;
        float startY = -106f;
        float pipSize = 13f;
        float gap = 5f;

        int pipCount = Mathf.Max(1, goalCount);

        for (int i = 0; i < pipCount; i++)
        {
            float x = startX + (i * (pipSize + gap));

            GameObject pipObj = CreatePanel(
                "CookiePip_" + i,
                parent,
                new Vector2(0f, 1f),
                new Vector2(x, startY),
                new Vector2(pipSize, pipSize),
                emptyPip,
                false
            );

            Image pipImage = pipObj.GetComponent<Image>();
            progressPips.Add(pipImage);
        }
    }

    private void AddStationRow(Transform parent, string label, float y)
    {
        TextMeshProUGUI row = CreateText(
            "StationRow",
            parent,
            new Vector2(0f, 1f),
            new Vector2(20f, y),
            new Vector2(280f, 20f),
            13,
            TextAlignmentOptions.Left
        );

        row.text = label;
        row.color = mutedCream;
        stationRows.Add(row);
    }

    private void BuildTopRightHUD()
    {
        GameObject hud = CreatePanel(
            "CafeTopRightHUD",
            hudRoot.transform,
            new Vector2(1f, 1f),
            new Vector2(-24f, -24f),
            new Vector2(220f, 64f),
            darkBrown,
            false
        );

        TextMeshProUGUI timeLabel = CreateText(
            "TimeLabel",
            hud.transform,
            new Vector2(0f, 1f),
            new Vector2(16f, -10f),
            new Vector2(70f, 18f),
            12,
            TextAlignmentOptions.Left
        );
        timeLabel.text = "TIME";
        timeLabel.color = gold;

        timerText = CreateText(
            "TimerText",
            hud.transform,
            new Vector2(0f, 1f),
            new Vector2(16f, -29f),
            new Vector2(80f, 26f),
            19,
            TextAlignmentOptions.Left
        );

        TextMeshProUGUI cookieLabel = CreateText(
            "CookieLabel",
            hud.transform,
            new Vector2(1f, 1f),
            new Vector2(-92f, -10f),
            new Vector2(76f, 18f),
            12,
            TextAlignmentOptions.Right
        );
        cookieLabel.text = "COOKIES";
        cookieLabel.color = gold;

        cookieText = CreateText(
            "CookieCount",
            hud.transform,
            new Vector2(1f, 1f),
            new Vector2(-16f, -29f),
            new Vector2(82f, 26f),
            19,
            TextAlignmentOptions.Right
        );
    }

    private void BuildToast()
    {
        toastPanel = CreatePanel(
            "CafeToast",
            hudRoot.transform,
            new Vector2(0.5f, 0f),
            new Vector2(0f, 72f),
            new Vector2(460f, 40f),
            softBrown,
            false
        );

        feedbackText = CreateText(
            "ToastText",
            toastPanel.transform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(430f, 28f),
            16,
            TextAlignmentOptions.Center
        );

        toastPanel.SetActive(false);
    }

    private void BuildQuickRestartButton()
    {
        quickRestartButton = CreateButton(
            "ResetOrderButton",
            hudRoot.transform,
            new Vector2(1f, 0f),
            new Vector2(-24f, 24f),
            new Vector2(84f, 28f),
            "RESTART",
            11
        );

        quickRestartButton.onClick.RemoveAllListeners();
        quickRestartButton.onClick.AddListener(RestartFromButton);
    }

    private void BuildResultPanel()
    {
        resultPanel = CreatePanel(
            "CafeResultPanel",
            hudRoot.transform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(520f, 250f),
            new Color(0.06f, 0.035f, 0.02f, 0.94f),
            false
        );

        resultTitleText = CreateText(
            "ResultTitle",
            resultPanel.transform,
            new Vector2(0.5f, 1f),
            new Vector2(0f, -35f),
            new Vector2(460f, 46f),
            34,
            TextAlignmentOptions.Center
        );

        resultBodyText = CreateText(
            "ResultBody",
            resultPanel.transform,
            new Vector2(0.5f, 1f),
            new Vector2(0f, -100f),
            new Vector2(460f, 70f),
            19,
            TextAlignmentOptions.Center
        );
        resultBodyText.enableWordWrapping = true;

        resultRestartButton = CreateButton(
            "RestartButton",
            resultPanel.transform,
            new Vector2(0.5f, 0f),
            new Vector2(0f, 32f),
            new Vector2(150f, 38f),
            "RESTART",
            15
        );

        resultRestartButton.onClick.RemoveAllListeners();
        resultRestartButton.onClick.AddListener(RestartFromButton);

        resultPanel.SetActive(false);
    }

    private GameObject CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Color color, bool raycast)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;

        Image image = obj.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;

        return obj;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = cream;
        text.raycastTarget = false;
        text.enableWordWrapping = false;

        return text;
    }

    private Button CreateButton(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, string label, int fontSize)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent, false);

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;

        Image image = buttonObj.AddComponent<Image>();
        image.color = new Color(0.16f, 0.10f, 0.055f, 0.96f);
        image.raycastTarget = true;

        Button button = buttonObj.AddComponent<Button>();
        button.interactable = true;

        TextMeshProUGUI labelText = CreateText(
            "Text",
            buttonObj.transform,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            size,
            fontSize,
            TextAlignmentOptions.Center
        );

        labelText.text = label;
        labelText.color = cream;

        return button;
    }

    private void SyncCookieCounter()
    {
        if (PlayerCookies.instance == null || cookieText == null)
        {
            return;
        }

        PlayerCookies.instance.cookieCounter = cookieText;
        PlayerCookies.instance.SetOrderGoal(goalCount);
        PlayerCookies.instance.RefreshUI();
    }

    private void UpdateTimer()
    {
        if (!timerRunning)
        {
            return;
        }

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            timerRunning = false;
            OnTimeUp();
        }
    }

    private void UpdateMessageTimer()
    {
        if (messageTimer <= 0f)
        {
            return;
        }

        messageTimer -= Time.unscaledDeltaTime;

        if (messageTimer <= 0f && toastPanel != null)
        {
            toastPanel.SetActive(false);
        }
    }

    private void UpdateAllUI()
    {
        SyncCookieCounter();
        UpdateTimerText();
        UpdateOrderText();
        UpdateProgressPips();
        UpdateStationRows();
    }

    private void UpdateTimerText()
    {
        if (timerText == null)
        {
            return;
        }

        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);

        timerText.text = minutes.ToString("00") + ":" + seconds.ToString("00");

        if (timeRemaining <= lowTimeWarning && !orderComplete && !timeUp)
        {
            timerText.color = warning;
        }
        else
        {
            timerText.color = cream;
        }
    }

    private void UpdateOrderText()
    {
        if (goalText == null || progressText == null)
        {
            return;
        }

        goalText.text = "1 Dozen Cookies";

        if (orderComplete)
        {
            progressText.text = "DELIVERED";
            progressText.color = green;
            return;
        }

        if (timeUp)
        {
            progressText.text = "CUSTOMER LEFT";
            progressText.color = red;
            return;
        }

        int current = 0;
        if (PlayerCookies.instance != null)
        {
            current = PlayerCookies.instance.cookies;
        }

        if (current >= goalCount)
        {
            progressText.text = "READY FOR DELIVERY";
            progressText.color = green;
        }
        else
        {
            progressText.text = "IN PROGRESS";
            progressText.color = mutedCream;
        }
    }

    private void UpdateProgressPips()
    {
        int current = 0;

        if (PlayerCookies.instance != null)
        {
            current = PlayerCookies.instance.cookies;
        }

        for (int i = 0; i < progressPips.Count; i++)
        {
            if (progressPips[i] == null)
            {
                continue;
            }

            if (orderComplete)
            {
                progressPips[i].color = green;
            }
            else if (timeUp)
            {
                progressPips[i].color = red;
            }
            else if (i < current)
            {
                progressPips[i].color = gold;
            }
            else
            {
                progressPips[i].color = emptyPip;
            }
        }
    }

    private void UpdateStationRows()
    {
        if (stationRows.Count < 3)
        {
            return;
        }

        int current = 0;
        if (PlayerCookies.instance != null)
        {
            current = PlayerCookies.instance.cookies;
        }

        if (orderComplete)
        {
            stationRows[0].text = "[DONE] Cookies collected";
            stationRows[1].text = "[DONE] Order returned";
            stationRows[2].text = "[DONE] Customer served";

            stationRows[0].color = green;
            stationRows[1].color = green;
            stationRows[2].color = green;
            return;
        }

        if (timeUp)
        {
            stationRows[0].text = "[DONE] Cookies attempted";
            stationRows[1].text = "[MISS] Counter missed";
            stationRows[2].text = "[MISS] Customer left";

            stationRows[0].color = mutedCream;
            stationRows[1].color = red;
            stationRows[2].color = red;
            return;
        }

        if (current < goalCount)
        {
            stationRows[0].text = "> Collect cookies";
            stationRows[1].text = "- Return to counter";
            stationRows[2].text = "- Serve customer";

            stationRows[0].color = gold;
            stationRows[1].color = mutedCream;
            stationRows[2].color = mutedCream;
        }
        else
        {
            stationRows[0].text = "[DONE] Cookies collected";
            stationRows[1].text = "> Return to counter";
            stationRows[2].text = "- Serve customer";

            stationRows[0].color = green;
            stationRows[1].color = gold;
            stationRows[2].color = mutedCream;
        }
    }

    private void CheckMilestoneMessages()
    {
        if (PlayerCookies.instance == null)
        {
            return;
        }

        int current = PlayerCookies.instance.cookies;

        if (!halfwayMessageShown && current >= goalCount / 2 && current < goalCount)
        {
            halfwayMessageShown = true;
            ShowFeedback("Half dozen collected. Keep going.");
        }

        if (!readyMessageShown && current >= goalCount)
        {
            readyMessageShown = true;
            ShowFeedback("Order ready. Bring it to the counter.");
        }

        if (!lowTimeMessageShown && timeRemaining <= lowTimeWarning)
        {
            lowTimeMessageShown = true;
            ShowFeedback("Hurry. The customer is getting impatient.");
        }
    }

    private void TryDeliverOrder()
    {
        if (PlayerCookies.instance == null)
        {
            ShowFeedback("Cookie counter missing.");
            return;
        }

        if (PlayerCookies.instance.HasEnoughCookies(goalCount))
        {
            OrderSuccess();
        }
        else
        {
            int needed = PlayerCookies.instance.GetCookiesNeeded();
            ShowFeedback("Counter reached. Still missing " + needed + " cookies.");
        }

        UpdateAllUI();
    }

    private void RestartFromButton()
    {
        RestartOrder("Fresh order started.");
    }

    private void HideAllResultPanels()
    {
        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (GameObject obj in allObjects)
        {
            if (obj.name == "CafeResultPanel")
            {
                obj.SetActive(false);
            }
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    private void HideAllToastPanels()
    {
        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (GameObject obj in allObjects)
        {
            if (obj.name == "CafeToast")
            {
                obj.SetActive(false);
            }
        }

        if (toastPanel != null)
        {
            toastPanel.SetActive(false);
        }
    }

    private void ClearSpawnedCookies()
    {
        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        foreach (GameObject obj in allObjects)
        {
            if (obj.name.Contains("Baked_Cookie(Clone)") || obj.name.Contains("Cookie(Clone)"))
            {
                Destroy(obj);
            }
        }
    }

    private void OrderSuccess()
    {
        orderComplete = true;
        timerRunning = false;

        ShowResult(
            true,
            "YOU WIN!",
            "Successfully delivered 12 cookies to the customer."
        );

        ShowFeedback("Order delivered.");
        UpdateAllUI();
    }

    private void OnTimeUp()
    {
        timeUp = true;
        timerRunning = false;

        ShowResult(
            false,
            "TIME'S UP",
            "The customer left before the dozen cookies were delivered."
        );

        ShowFeedback("Time's up. Customer left.");
        UpdateAllUI();
    }

    private void ShowResult(bool success, string title, string body)
    {
        if (resultPanel == null || resultTitleText == null || resultBodyText == null)
        {
            return;
        }

        resultTitleText.text = title;
        resultBodyText.text = body;

        resultTitleText.color = success ? green : red;
        resultBodyText.color = cream;

        resultPanel.SetActive(true);
        resultPanel.transform.SetAsLastSibling();
    }

    private void ShowFeedback(string message)
    {
        if (toastPanel == null || feedbackText == null)
        {
            return;
        }

        feedbackText.text = message;
        toastPanel.SetActive(true);
        toastPanel.transform.SetAsLastSibling();
        messageTimer = messageDuration;
    }
}