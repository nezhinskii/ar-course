using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class ScoreRecord
{
    public int score;
    public string dateTime;

    public ScoreRecord(int score, string dateTime)
    {
        this.score = score;
        this.dateTime = dateTime;
    }
}

public class ScoreStorage : MonoBehaviour
{
    [SerializeField] private int maxRecords = 40;

    private string filePath;
    private List<ScoreRecord> records = new List<ScoreRecord>();

    private void Awake()
    {
        filePath = Path.Combine(Application.persistentDataPath, "scores.json");
        LoadScores();
    }

    public void AddScore(int score)
    {
        string dateTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        records.Add(new ScoreRecord(score, dateTime));
        records.Sort((a, b) => b.score.CompareTo(a.score));
        if (records.Count > maxRecords)
            records.RemoveRange(maxRecords, records.Count - maxRecords);
        SaveScores();
    }

    public List<ScoreRecord> GetTopScores()
    {
        return new List<ScoreRecord>(records);
    }

    private void SaveScores()
    {
        string json = JsonUtility.ToJson(new ScoreWrapper { records = this.records }, true);
        File.WriteAllText(filePath, json);
        Debug.Log($"Saved {records.Count} scores: {filePath}");
    }

    private void LoadScores()
    {
        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            ScoreWrapper wrapper = JsonUtility.FromJson<ScoreWrapper>(json);
            records = wrapper.records ?? new List<ScoreRecord>();
            Debug.Log($"Loaded {records.Count} scores");
        }
    }

    [System.Serializable]
    private class ScoreWrapper
    {
        public List<ScoreRecord> records;
    }
}
