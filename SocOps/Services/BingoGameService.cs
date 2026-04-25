using SocOps.Models;
using System.Text.Json;
using Microsoft.JSInterop;

namespace SocOps.Services;

public class BingoGameService
{
    private const string STORAGE_KEY = "bingo-game-state";
    private const string STATS_KEY = "bingo-game-stats";
    private const int STORAGE_VERSION = 1;

    private readonly IJSRuntime _jsRuntime;

    public GameState CurrentGameState { get; private set; } = GameState.Menu;
    public GameDifficulty CurrentDifficulty { get; private set; } = GameDifficulty.Easy;
    public List<BingoSquareData> Board { get; private set; } = new();
    public BingoLine? WinningLine { get; private set; }
    public HashSet<int> WinningSquareIds => BingoLogicService.GetWinningSquareIds(WinningLine);
    public bool ShowBingoModal { get; private set; }
    public GameStats Stats { get; private set; } = new();
    public DateTime GameStartTime { get; private set; }
    public int ElapsedSeconds { get; private set; }

    public event Action? OnStateChanged;

    public BingoGameService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task InitializeAsync()
    {
        await LoadGameStatsAsync();
        await LoadGameStateAsync();
    }

    public void GoToMenu()
    {
        CurrentGameState = GameState.Menu;
        Board = new();
        WinningLine = null;
        ShowBingoModal = false;
        ElapsedSeconds = 0;
        _ = SaveGameStateAsync();
        NotifyStateChanged();
    }

    public void SelectDifficulty(GameDifficulty difficulty)
    {
        CurrentDifficulty = difficulty;
        CurrentGameState = GameState.DifficultySelect;
        NotifyStateChanged();
    }

    public void StartGame()
    {
        Board = BingoLogicService.GenerateBoard();
        WinningLine = null;
        CurrentGameState = GameState.Playing;
        ShowBingoModal = false;
        GameStartTime = DateTime.Now;
        ElapsedSeconds = 0;
        _ = SaveGameStateAsync();
        NotifyStateChanged();
    }

    public void UpdateElapsedTime()
    {
        if (CurrentGameState == GameState.Playing)
        {
            ElapsedSeconds = (int)(DateTime.Now - GameStartTime).TotalSeconds;
        }
    }

    public void HandleSquareClick(int squareId)
    {
        Board = BingoLogicService.ToggleSquare(Board, squareId);

        // Check for bingo after toggling
        if (WinningLine == null)
        {
            var bingo = BingoLogicService.CheckBingo(Board);
            if (bingo != null)
            {
                WinningLine = bingo;
                CurrentGameState = GameState.Bingo;
                ShowBingoModal = true;
                RecordWin();
            }
        }

        _ = SaveGameStateAsync();
        NotifyStateChanged();
    }

    public void ResetGame()
    {
        CurrentGameState = GameState.Menu;
        Board = new();
        WinningLine = null;
        ShowBingoModal = false;
        ElapsedSeconds = 0;
        _ = SaveGameStateAsync();
        NotifyStateChanged();
    }

    public void DismissModal()
    {
        ShowBingoModal = false;
        NotifyStateChanged();
    }

    private void RecordWin()
    {
        Stats.TotalWins++;
        Stats.CurrentStreak++;
        Stats.LastPlayedDate = DateTime.Now;

        if (Stats.CurrentStreak > Stats.HighestStreak)
        {
            Stats.HighestStreak = Stats.CurrentStreak;
        }

        if (Stats.BestTime == 0 || ElapsedSeconds < Stats.BestTime)
        {
            Stats.BestTime = ElapsedSeconds;
        }

        if (!Stats.WinsByDifficulty.ContainsKey(CurrentDifficulty))
        {
            Stats.WinsByDifficulty[CurrentDifficulty] = 0;
        }
        Stats.WinsByDifficulty[CurrentDifficulty]++;

        Stats.TotalGamesPlayed++;
        _ = SaveGameStatsAsync();
    }

    private void NotifyStateChanged() => OnStateChanged?.Invoke();

    private async Task LoadGameStateAsync()
    {
        try
        {
            var saved = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", STORAGE_KEY);
            if (!string.IsNullOrEmpty(saved))
            {
                var data = JsonSerializer.Deserialize<StoredGameData>(saved);
                if (data != null && data.Version == STORAGE_VERSION)
                {
                    CurrentGameState = data.GameState;
                    Board = data.Board;
                    WinningLine = data.WinningLine;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load game state: {ex.Message}");
        }
    }

    private async Task LoadGameStatsAsync()
    {
        try
        {
            var saved = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", STATS_KEY);
            if (!string.IsNullOrEmpty(saved))
            {
                var stats = JsonSerializer.Deserialize<GameStats>(saved);
                if (stats != null)
                {
                    Stats = stats;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load game stats: {ex.Message}");
        }
    }

    private async Task SaveGameStateAsync()
    {
        try
        {
            var data = new StoredGameData
            {
                Version = STORAGE_VERSION,
                GameState = CurrentGameState,
                Board = Board,
                WinningLine = WinningLine
            };
            var json = JsonSerializer.Serialize(data);
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", STORAGE_KEY, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to save game state: {ex.Message}");
        }
    }

    private async Task SaveGameStatsAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(Stats);
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", STATS_KEY, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to save game stats: {ex.Message}");
        }
    }

    private class StoredGameData
    {
        public int Version { get; set; }
        public GameState GameState { get; set; }
        public List<BingoSquareData> Board { get; set; } = new();
        public BingoLine? WinningLine { get; set; }
    }
}
