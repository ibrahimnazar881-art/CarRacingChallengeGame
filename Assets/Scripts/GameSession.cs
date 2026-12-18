/// <summary>
/// Static container that carries the race result from the Gameplay scene to the Results scene.
/// </summary>
public static class GameSession
{
    public static bool HasResult;
    public static bool Won;
    public static int Score;
    public static int CoinsCollected;
    public static int LapsCompleted;
    public static int TotalLaps = 3;
    public static float TimeRemaining;
    public static string Reason = "";

    public static void Reset()
    {
        HasResult = false;
        Won = false;
        Score = 0;
        CoinsCollected = 0;
        LapsCompleted = 0;
        TimeRemaining = 0f;
        Reason = "";
    }
}
