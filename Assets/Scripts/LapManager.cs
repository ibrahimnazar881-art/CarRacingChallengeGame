using System;
using UnityEngine;

/// <summary>
/// Tracks checkpoint order and laps. Checkpoints must be passed in sequence, so shortcuts,
/// reversing over the line and re-crossing a checkpoint can never produce a lap.
/// </summary>
public class LapManager : MonoBehaviour
{
    public static LapManager Instance { get; private set; }

    [SerializeField] private int totalLaps = 3;

    public int TotalLaps => totalLaps;
    public int CompletedLaps { get; private set; }
    public int CurrentLap => Mathf.Min(CompletedLaps + 1, totalLaps);
    public bool RaceFinished { get; private set; }

    public event Action<int, int> LapCompleted;   // (completedLaps, totalLaps)
    public event Action RaceCompleted;

    private int checkpointCount;
    private int nextCheckpoint = 1; // the car spawns behind the line, so the first target is checkpoint 1

    private void Awake()
    {
        Instance = this;
        GameSession.TotalLaps = totalLaps;
        checkpointCount = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length;
        if (checkpointCount == 0) Debug.LogWarning("LapManager: no Checkpoint objects found in the scene.");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void CheckpointPassed(int index)
    {
        if (RaceFinished || checkpointCount == 0 || index != nextCheckpoint) return;

        nextCheckpoint = (nextCheckpoint + 1) % checkpointCount;

        if (index == 0) // start/finish line crossed after a full valid circuit
        {
            CompletedLaps++;
            LapCompleted?.Invoke(CompletedLaps, totalLaps);

            if (CompletedLaps >= totalLaps)
            {
                RaceFinished = true;
                RaceCompleted?.Invoke();
            }
        }
    }
}
