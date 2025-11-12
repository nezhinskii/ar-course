using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject scoreRowPrefab;

    [Header("Data")]
    [SerializeField] private ScoreStorage scoreStorage;

    private void Awake()
    {
        closeButton.onClick.AddListener(Hide);
        panel.SetActive(false);
    }

    public void Show()
    {
        panel.SetActive(true);
        RefreshLeaderboard();
    }

    public void Hide()
    {
        panel.SetActive(false);
    }

    private void RefreshLeaderboard()
    {
        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        var topScores = scoreStorage.GetTopScores();
        for (int i = 0; i < topScores.Count; i++)
        {
            var record = topScores[i];
            var rowObj = Instantiate(scoreRowPrefab, contentParent);
            var text = rowObj.GetComponent<TextMeshProUGUI>();

            string formattedDate = System.DateTime.Parse(record.dateTime)
                .ToString("dd.MM.yyyy HH:mm");

            text.text = $"{i + 1}. {record.score} — {formattedDate}";
        }

        if (topScores.Count == 0)
        {
            var emptyObj = Instantiate(scoreRowPrefab, contentParent);
            emptyObj.GetComponent<TextMeshProUGUI>().text = "No records yet";
        }
    }
}