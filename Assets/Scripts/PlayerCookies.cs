using TMPro;
using UnityEngine;

public class PlayerCookies : MonoBehaviour
{
    public static PlayerCookies instance;

    [Header("Cookie Data")]
    public int cookies = 0;
    public int orderGoal = 12;

    [Header("UI")]
    public TextMeshProUGUI cookieCounter;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        RefreshUI();
    }

    public void AddCookie(int amount)
    {
        if (amount > 0)
        {
            cookies += amount;
        }

        RefreshUI();
    }

    public bool HasEnoughCookies(int amount)
    {
        return cookies >= amount;
    }

    public void ResetCookies()
    {
        cookies = 0;
        RefreshUI();
    }

    public void SetOrderGoal(int goal)
    {
        orderGoal = Mathf.Max(1, goal);
        RefreshUI();
    }

    public int GetCookiesNeeded()
    {
        return Mathf.Max(0, orderGoal - cookies);
    }

    public float GetProgress()
    {
        return Mathf.Clamp01((float)cookies / Mathf.Max(1, orderGoal));
    }

    public void RefreshUI()
    {
        if (cookieCounter == null)
        {
            return;
        }

        int displayCookies = Mathf.Min(cookies, orderGoal);
        cookieCounter.text = displayCookies + " / " + orderGoal;
    }
}