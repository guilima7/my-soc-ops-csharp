namespace SocOps.Models;

public class GameStats
{
    public int TotalGamesPlayed { get; set; }
    public int TotalWins { get; set; }
    public int BestTime { get; set; } // in seconds
    public DateTime LastPlayedDate { get; set; }
    public int CurrentStreak { get; set; }
    public int HighestStreak { get; set; }
    public Dictionary<GameDifficulty, int> WinsByDifficulty { get; set; } = new();
    
    public double WinRate => TotalGamesPlayed > 0 ? (double)TotalWins / TotalGamesPlayed * 100 : 0;
}
