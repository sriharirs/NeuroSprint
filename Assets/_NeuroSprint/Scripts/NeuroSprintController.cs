using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class NeuroSprintController : MonoBehaviour
{
    [Header("HUD References")]
    public TextMeshProUGUI reactionCueText;
    public TextMeshProUGUI sessionStatusText;
    public TextMeshProUGUI trialCountText;
    public TextMeshProUGUI accuracyText;
    public TextMeshProUGUI avgReactionText;
    public TextMeshProUGUI scoreText;

    [Header("Start Screen")]
    public GameObject startScreenPanel;
    public Button startButton;

    [Header("Results Dashboard")]
    public GameObject resultsPanel;
    public TextMeshProUGUI resultAccuracyText;
    public TextMeshProUGUI resultAvgRTText;
    public TextMeshProUGUI resultFastestRTText;
    public TextMeshProUGUI resultMissesText;
    public TextMeshProUGUI resultScoreText;
    public Button restartButton;

    [Header("Direction Targets")]
    public GameObject targetNorth;
    public GameObject targetSouth;
    public GameObject targetEast;
    public GameObject targetWest;

    [Header("Target Highlight")]
    public Color activeTargetColor = Color.yellow;

    [Header("Session Settings")]
    public int totalTrials = 20;
    public float cueTimeout = 3f;
    public int pointsPerCorrectAnswer = 20;

    // CSV trial data
    private List<string> trialData = new List<string>();

    private int currentTrial = 0;
    private int correctResponses = 0;
    private int incorrectResponses = 0;
    private int misses = 0;
    private int totalScore = 0;

    private float totalReactionTime = 0f;
    private float fastestReactionTime = float.MaxValue;

    private string currentDirection = "";
    private string previousDirection = "";

    private float cueStartTime;

    private bool waitingForResponse = false;
    private bool sessionRunning = false;

    private GameObject activeTarget;
    private Renderer[] activeRenderers;
    private Color[] originalColors;

    void Start()
    {
        startScreenPanel.SetActive(true);
        resultsPanel.SetActive(false);

        startButton.onClick.AddListener(StartSession);
        restartButton.onClick.AddListener(StartSession);

        reactionCueText.text = "GET READY";
        sessionStatusText.text = "PRESS START TRAINING";

        trialCountText.text = "TRIAL: 0 / " + totalTrials;
        accuracyText.text = "ACCURACY: --";
        avgReactionText.text = "AVG REACTION: -- ms";

        scoreText.text = "SCORE: 0 / " +
                         (totalTrials * pointsPerCorrectAnswer);

        ClearTargetHighlight();

        Debug.Log("NEUROSPRINT | SYSTEM READY");
    }

    void Update()
    {
        if (sessionRunning && waitingForResponse)
        {
            CheckInput();

            if (waitingForResponse &&
                Time.time - cueStartTime >= cueTimeout)
            {
                RegisterMiss();
            }
        }
    }

    public void StartSession()
    {
        if (sessionRunning)
            return;

        // Reset all session statistics and CSV data.
        trialData.Clear();
        trialData.Add(
            "Trial,Cue Direction,Player Response,Result,Reaction Time (ms)"
        );

        currentTrial = 0;
        correctResponses = 0;
        incorrectResponses = 0;
        misses = 0;
        totalScore = 0;

        totalReactionTime = 0f;
        fastestReactionTime = float.MaxValue;
        previousDirection = "";

        waitingForResponse = false;
        sessionRunning = true;

        startScreenPanel.SetActive(false);
        resultsPanel.SetActive(false);

        ClearTargetHighlight();

        sessionStatusText.text = "SESSION IN PROGRESS";

        UpdateHUD();

        Debug.Log("NEUROSPRINT | SESSION STARTED");

        StartCoroutine(RunTrials());
    }

    IEnumerator RunTrials()
    {
        while (currentTrial < totalTrials)
        {
            ClearTargetHighlight();

            reactionCueText.text = "GET READY";

            yield return new WaitForSeconds(
                UnityEngine.Random.Range(0.8f, 1.5f)
            );

            currentDirection = GetRandomDirection();

            reactionCueText.text =
                GetDirectionDisplay(currentDirection);

            HighlightTarget(currentDirection);

            cueStartTime = Time.time;
            waitingForResponse = true;

            Debug.Log("NEUROSPRINT | TRIAL "
                      + (currentTrial + 1)
                      + " | CUE: " + currentDirection);

            yield return new WaitUntil(
                () => !waitingForResponse
            );

            currentTrial++;

            UpdateHUD();

            yield return new WaitForSeconds(0.7f);
        }

        EndSession();
    }

    string GetRandomDirection()
    {
        string[] directions =
        {
            "NORTH",
            "SOUTH",
            "EAST",
            "WEST"
        };

        string direction;

        do
        {
            direction = directions[
                UnityEngine.Random.Range(0, directions.Length)
            ];
        }
        while (direction == previousDirection);

        previousDirection = direction;

        return direction;
    }

    string GetDirectionDisplay(string direction)
    {
        switch (direction)
        {
            case "NORTH":
                return "NORTH  ↑";

            case "SOUTH":
                return "SOUTH  ↓";

            case "EAST":
                return "EAST  →";

            case "WEST":
                return "WEST  ←";

            default:
                return direction;
        }
    }

    void HighlightTarget(string direction)
    {
        ClearTargetHighlight();

        switch (direction)
        {
            case "NORTH":
                activeTarget = targetNorth;
                break;

            case "SOUTH":
                activeTarget = targetSouth;
                break;

            case "EAST":
                activeTarget = targetEast;
                break;

            case "WEST":
                activeTarget = targetWest;
                break;
        }

        if (activeTarget == null)
        {
            Debug.LogWarning(
                "NEUROSPRINT | Target not assigned: " + direction
            );
            return;
        }

        activeRenderers =
            activeTarget.GetComponentsInChildren<Renderer>();

        originalColors = new Color[activeRenderers.Length];

        for (int i = 0; i < activeRenderers.Length; i++)
        {
            originalColors[i] =
                activeRenderers[i].material.color;

            activeRenderers[i].material.color =
                activeTargetColor;
        }
    }

    void ClearTargetHighlight()
    {
        if (activeRenderers != null &&
            originalColors != null)
        {
            for (int i = 0; i < activeRenderers.Length; i++)
            {
                if (activeRenderers[i] != null)
                {
                    activeRenderers[i].material.color =
                        originalColors[i];
                }
            }
        }

        activeTarget = null;
        activeRenderers = null;
        originalColors = null;
    }

    void CheckInput()
    {
        string response = "";

        if (Input.GetKeyDown(KeyCode.UpArrow) ||
            Input.GetKeyDown(KeyCode.W))
        {
            response = "NORTH";
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) ||
                 Input.GetKeyDown(KeyCode.S))
        {
            response = "SOUTH";
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) ||
                 Input.GetKeyDown(KeyCode.D))
        {
            response = "EAST";
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) ||
                 Input.GetKeyDown(KeyCode.A))
        {
            response = "WEST";
        }

        if (response == "")
            return;

        float reactionTime = Time.time - cueStartTime;

        waitingForResponse = false;

        ClearTargetHighlight();

        bool isCorrect = response == currentDirection;

        // Record this trial for CSV export.
        trialData.Add(
            (currentTrial + 1) + "," +
            currentDirection + "," +
            response + "," +
            (isCorrect ? "CORRECT" : "INCORRECT") + "," +
            (reactionTime * 1000f).ToString("F0")
        );

        Debug.Log(
            "NEUROSPRINT | RESPONSE: " + response
            + " | EXPECTED: " + currentDirection
            + " | RT: " + (reactionTime * 1000f).ToString("F0")
            + " ms | "
            + (isCorrect ? "CORRECT" : "INCORRECT")
        );

        if (isCorrect)
        {
            correctResponses++;

            totalScore += pointsPerCorrectAnswer;

            totalReactionTime += reactionTime;

            if (reactionTime < fastestReactionTime)
            {
                fastestReactionTime = reactionTime;
            }

            reactionCueText.text = "CORRECT!";
        }
        else
        {
            incorrectResponses++;

            reactionCueText.text = "INCORRECT!";
        }
    }

    void RegisterMiss()
    {
        waitingForResponse = false;

        ClearTargetHighlight();

        misses++;

        // Record missed trial for CSV export.
        trialData.Add(
            (currentTrial + 1) + "," +
            currentDirection + "," +
            "NO RESPONSE,MISSED," +
            (cueTimeout * 1000f).ToString("F0")
        );

        reactionCueText.text = "TIME OUT!";

        Debug.Log(
            "NEUROSPRINT | TRIAL "
            + (currentTrial + 1)
            + " | MISSED | TIMEOUT"
        );
    }

    void UpdateHUD()
    {
        trialCountText.text =
            "TRIAL: " + currentTrial + " / " + totalTrials;

        float accuracy =
            currentTrial > 0
            ? (float)correctResponses / currentTrial * 100f
            : 0f;

        accuracyText.text =
            "ACCURACY: " + accuracy.ToString("F0") + "%";

        scoreText.text =
            "SCORE: " + totalScore + " / " +
            (totalTrials * pointsPerCorrectAnswer);

        if (correctResponses > 0)
        {
            float averageMs =
                totalReactionTime / correctResponses * 1000f;

            avgReactionText.text =
                "AVG REACTION: "
                + averageMs.ToString("F0") + " ms";
        }
    }

    void EndSession()
    {
        sessionRunning = false;
        waitingForResponse = false;

        ClearTargetHighlight();

        reactionCueText.text = "SESSION COMPLETE";
        sessionStatusText.text = "TRAINING FINISHED";

        UpdateHUD();

        float accuracy =
            totalTrials > 0
            ? (float)correctResponses / totalTrials * 100f
            : 0f;

        resultAccuracyText.text =
            "ACCURACY: " + accuracy.ToString("F0") + "%";

        resultScoreText.text =
            "FINAL SCORE: " + totalScore + " / " +
            (totalTrials * pointsPerCorrectAnswer);

        if (correctResponses > 0)
        {
            float averageMs =
                totalReactionTime / correctResponses * 1000f;

            float fastestMs =
                fastestReactionTime * 1000f;

            resultAvgRTText.text =
                "AVG REACTION: "
                + averageMs.ToString("F0") + " ms";

            resultFastestRTText.text =
                "FASTEST RESPONSE: "
                + fastestMs.ToString("F0") + " ms";
        }
        else
        {
            resultAvgRTText.text = "AVG REACTION: N/A";

            resultFastestRTText.text =
                "FASTEST RESPONSE: N/A";
        }

        resultMissesText.text =
            "MISSES: " + misses;

        // Save trial data and session summary to CSV.
        SaveCSV();

        resultsPanel.SetActive(true);

        Debug.Log("==================================");
        Debug.Log("NEUROSPRINT | SESSION COMPLETED");
        Debug.Log("Correct: " + correctResponses);
        Debug.Log("Incorrect: " + incorrectResponses);
        Debug.Log("Misses: " + misses);
        Debug.Log("Score: " + totalScore);
        Debug.Log("Accuracy: " + accuracy.ToString("F1") + "%");
        Debug.Log("==================================");
    }

    void SaveCSV()
    {
        string fileName =
            "NeuroSprint_Results_" +
            DateTime.Now.ToString("yyyyMMdd_HHmmss") +
            ".csv";

        string resultsFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Tanner NeuroSprint",
            "Results"
        );

        string filePath = Path.Combine(
            resultsFolder,
            fileName
        );

        try
        {
            Directory.CreateDirectory(resultsFolder);

            List<string> exportData = new List<string>(trialData);

            float accuracy = totalTrials > 0
                ? (float)correctResponses / totalTrials * 100f
                : 0f;

            float averageMs = correctResponses > 0
                ? totalReactionTime / correctResponses * 1000f
                : 0f;

            string fastestMs = correctResponses > 0
                ? (fastestReactionTime * 1000f).ToString("F0")
                : "N/A";

            // Session summary.
            exportData.Add("");
            exportData.Add("SESSION SUMMARY");
            exportData.Add("Total Trials," + totalTrials);
            exportData.Add("Correct Responses," + correctResponses);
            exportData.Add("Incorrect Responses," + incorrectResponses);
            exportData.Add("Missed Responses," + misses);
            exportData.Add("Total Score," + totalScore);
            exportData.Add("Maximum Score," +
                           (totalTrials * pointsPerCorrectAnswer));
            exportData.Add("Accuracy (%)," + accuracy.ToString("F1"));
            exportData.Add("Average Reaction Time (ms)," +
                           averageMs.ToString("F0"));
            exportData.Add("Fastest Reaction Time (ms)," + fastestMs);

            File.WriteAllLines(filePath, exportData);

            Debug.Log("NEUROSPRINT | CSV SAVED: " + filePath);
        }
        catch (Exception e)
        {
            Debug.LogError(
                "NEUROSPRINT | CSV SAVE FAILED: " + e.Message
            );
        }
    }

    public void QuitApplication()
    {
        Debug.Log("NEUROSPRINT | APPLICATION CLOSED");

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
