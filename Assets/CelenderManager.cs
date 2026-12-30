using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CelenderManager : MonoBehaviour
{
    public TextMeshProUGUI StreakText;
    public TextMeshProUGUI MonthText;
    public Button NextMonth;
    public Button PrevMonth;

    public List<TextMeshProUGUI> Row1;
    public List<TextMeshProUGUI> Row2;
    public List<TextMeshProUGUI> Row3;
    public List<TextMeshProUGUI> Row4;
    public List<TextMeshProUGUI> Row5;

    private List<TextMeshProUGUI> allCells = new List<TextMeshProUGUI>();

    private int currentMonth;
    private int currentYear;

    public Color ActiveColor;
    public Color InActiveColor;
    [Header("Streak Testing")]
    public bool UseSecondsForTesting = false;
    [Min(1)] public int OneDayInSeconds = 10;

    private const string STREAK_KEY = "CurrentStreak";
    private const string LAST_DATE_KEY = "LastActiveDate";
    private const string TEST_VIRTUAL_DATE_KEY = "TestVirtualDate";
    private float testModeCheckTimer;

    void Start()
    {
        // Combine all rows (35 cells)
        allCells.AddRange(Row1);
        allCells.AddRange(Row2);
        allCells.AddRange(Row3);
        allCells.AddRange(Row4);
        allCells.AddRange(Row5);

        DateTime now = DateTime.Now;
        currentMonth = now.Month;
        currentYear = now.Year;
        UpdateStreakOnLogin();
        UpdateCalendar();

        NextMonth.onClick.AddListener(() =>
        {
            if(AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCalenderButtonClick();
            }
            currentMonth++;
            if (currentMonth > 12)
            {
                currentMonth = 1;
                currentYear++;
            }
            UpdateCalendar();
        });

        PrevMonth.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCalenderButtonClick();
            }
            currentMonth--;
            if (currentMonth < 1)
            {
                currentMonth = 12;
                currentYear--;
            }
            UpdateCalendar();
        });
    }

    void Update()
    {
        if (!UseSecondsForTesting)
        {
            return;
        }

        testModeCheckTimer += Time.unscaledDeltaTime;
        if (testModeCheckTimer < 1f)
        {
            return;
        }

        testModeCheckTimer = 0f;

        if (ShouldApplyTestDayTick())
        {
            UpdateStreakOnLogin();
            UpdateCalendar();
        }
    }

    bool ShouldApplyTestDayTick()
    {
        string savedDate = PlayerPrefs.GetString(LAST_DATE_KEY, "");
        if (string.IsNullOrEmpty(savedDate))
        {
            return false;
        }

        DateTime lastDate;
        if (!DateTime.TryParse(savedDate, out lastDate))
        {
            return true;
        }

        double elapsedSeconds = (DateTime.Now - lastDate).TotalSeconds;
        return elapsedSeconds >= Mathf.Max(1, OneDayInSeconds);
    }

    void UpdateStreakOnLogin()
    {
        DateTime now = DateTime.Now;
        DateTime today = GetLogicalTodayDate();

        string savedDate = PlayerPrefs.GetString(LAST_DATE_KEY, "");
        int streak = PlayerPrefs.GetInt(STREAK_KEY, 1);

        if (!string.IsNullOrEmpty(savedDate))
        {
            DateTime lastDate;
            if (!DateTime.TryParse(savedDate, out lastDate))
            {
                lastDate = now;
            }

            if (UseSecondsForTesting)
            {
                double elapsedSeconds = (now - lastDate).TotalSeconds;
                double oneDaySeconds = Mathf.Max(1, OneDayInSeconds);
                int passedTestDays = Mathf.FloorToInt((float)(elapsedSeconds / oneDaySeconds));

                if (passedTestDays == 1)
                {
                    // Continued streak in test mode.
                    streak++;
                    today = today.AddDays(1);
                }
                else if (passedTestDays > 1)
                {
                    // Missed "test days" -> reset.
                    streak = 1;
                    today = today.AddDays(passedTestDays);
                }
                // passedTestDays == 0 => still same test day.
            }
            else
            {
                lastDate = lastDate.Date;
                int diff = (today - lastDate).Days;

                if (diff == 1)
                {
                    // Continued streak
                    streak++;
                }
                else if (diff > 1)
                {
                    // Missed days -> reset
                    streak = 1;
                }
                // diff == 0 => already counted today (do nothing)
            }
        }
        else
        {
            // First time
            streak = 1;
        }

        // Every day the player opens the game, mark that date active.
        SetDayActive(today.Year, today.Month, today.Day);
        SaveLogicalTodayDate(today);
        currentMonth = today.Month;
        currentYear = today.Year;

        // Save updated values
        PlayerPrefs.SetInt(STREAK_KEY, streak);
        PlayerPrefs.SetString(LAST_DATE_KEY, now.ToString("O"));
        PlayerPrefs.Save();

        UpdateStreakUI(streak);
    }
    void UpdateStreakUI(int streak)
    {
        StreakText.text = $" {streak}";
    }
    // 🔑 Generate unique key for each date
    string GetDayKey(int year, int month, int day)
    {
        return $"Active_{year}_{month}_{day}";
    }

    // 💾 Save active day
    public void SetDayActive(int year, int month, int day)
    {
        PlayerPrefs.SetInt(GetDayKey(year, month, day), 1);
        PlayerPrefs.Save();
    }

    // 🔍 Check if day is active
    bool IsDayActive(int year, int month, int day)
    {
        return PlayerPrefs.GetInt(GetDayKey(year, month, day), 0) == 1;
    }

    DateTime GetLogicalTodayDate()
    {
        if (!UseSecondsForTesting)
        {
            return DateTime.Now.Date;
        }

        string savedVirtualDate = PlayerPrefs.GetString(TEST_VIRTUAL_DATE_KEY, "");
        DateTime virtualDate;
        if (DateTime.TryParse(savedVirtualDate, out virtualDate))
        {
            return virtualDate.Date;
        }

        virtualDate = DateTime.Now.Date;
        SaveLogicalTodayDate(virtualDate);
        return virtualDate;
    }

    void SaveLogicalTodayDate(DateTime logicalDate)
    {
        PlayerPrefs.SetString(TEST_VIRTUAL_DATE_KEY, logicalDate.ToString("yyyy-MM-dd"));
    }

    void UpdateCalendar()
    {
        // Reset all cells
        foreach (var cell in allCells)
        {
            cell.text = "";
            cell.color = InActiveColor;
        }

        DateTime firstDayOfMonth = new DateTime(currentYear, currentMonth, 1);
        MonthText.text = firstDayOfMonth.ToString("MMMM yyyy");

        int startDayIndex = (int)firstDayOfMonth.DayOfWeek;
        int daysInMonth = DateTime.DaysInMonth(currentYear, currentMonth);

        DateTime today = GetLogicalTodayDate();

        for (int day = 1; day <= daysInMonth; day++)
        {
            int cellIndex = startDayIndex + (day - 1);

            if (cellIndex < allCells.Count)
            {
                var cell = allCells[cellIndex];
                cell.text = day.ToString();

                // Apply saved state
                if (IsDayActive(currentYear, currentMonth, day))
                {
                    cell.color = ActiveColor;
                }
                else
                {
                    cell.color = InActiveColor;
                }

                if (day == today.Day && currentMonth == today.Month && currentYear == today.Year)
                {
                    cell.color = ActiveColor;
                }
            }
        }
    }

    // 🎯 Call this when user completes a lesson
    public void MarkTodayComplete()
    {
        DateTime now = DateTime.Now;

        // Mark calendar day active
        SetDayActive(now.Year, now.Month, now.Day);

        // Keep streak consistent when this is called from gameplay flow.
        UpdateStreakOnLogin();

        UpdateCalendar();
    }
}