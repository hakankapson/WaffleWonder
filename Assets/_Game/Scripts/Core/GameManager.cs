// ============================================================
//  GameManager.cs  —  Singleton
//  Waffle Wonder | Scripts/Core/
//  Oyun durumu, level yönetimi ve skor sistemi.
//  GDD Bölüm 6.2 ile uyumlu.
// ============================================================

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // ─── Singleton ────────────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ─── Inspector ────────────────────────────────────────────────────────────
    [Header("Level Konfigürasyonu")]
    [SerializeField] private LevelData[] allLevels;     // Tüm level asset'leri sıralı
    [SerializeField] private int startLevelIndex = 0;

    [Header("Referanslar")]
    [SerializeField] private OrderManager  orderManager;
    [SerializeField] private UIManager     uiManager;

    // ─── State ────────────────────────────────────────────────────────────────
    public GameState CurrentState { get; private set; } = GameState.Menu;
    public LevelData  CurrentLevel { get; private set; }

    public int   Score       { get; private set; }
    public int   Hearts      { get; private set; }
    public float TimeLeft    { get; private set; }
    public int   Stars       { get; private set; }

    private int  _currentLevelIndex;
    private bool _levelRunning;

    // ─── Events ───────────────────────────────────────────────────────────────
    public static event Action<int>   OnScoreChanged;
    public static event Action<int>   OnHeartsChanged;
    public static event Action<float> OnTimeChanged;
    public static event Action<int>   OnLevelComplete;   // stars
    public static event Action        OnLevelFailed;
    public static event Action        OnGameStateChanged;

    // ─── Lifecycle ────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Singleton kurulumu
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // İlk açılışta menüye git
        ChangeState(GameState.Menu);
    }

    private void Update()
    {
        if (!_levelRunning) return;

        // Sayaç geri say
        TimeLeft -= Time.deltaTime;
        OnTimeChanged?.Invoke(TimeLeft);

        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndLevel();
        }
    }

    // ─── Durum Yönetimi ───────────────────────────────────────────────────────
    public void ChangeState(GameState newState)
    {
        CurrentState = newState;
        OnGameStateChanged?.Invoke();

        switch (newState)
        {
            case GameState.Menu:
                _levelRunning = false;
                break;
            case GameState.Playing:
                // Oyun başlarken çağrılmaz; StartLevel() kullan
                break;
            case GameState.Paused:
                _levelRunning = false;
                Time.timeScale = 0f;
                break;
            case GameState.LevelComplete:
            case GameState.GameOver:
                _levelRunning = false;
                break;
        }
    }

    // ─── Level Kontrolü ───────────────────────────────────────────────────────
    /// <summary>
    /// Belirtilen index'teki leveli başlatır.
    /// </summary>
    public void StartLevel(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= allLevels.Length)
        {
            Debug.LogWarning($"[GameManager] Geçersiz level index: {levelIndex}");
            return;
        }

        _currentLevelIndex = levelIndex;
        CurrentLevel = allLevels[levelIndex];

        // Sıfırla
        Score    = 0;
        Hearts   = 3;
        TimeLeft = CurrentLevel.levelDuration;

        OnScoreChanged?.Invoke(Score);
        OnHeartsChanged?.Invoke(Hearts);
        OnTimeChanged?.Invoke(TimeLeft);

        // Sistemleri başlat
        orderManager?.StartLevel(CurrentLevel);
        uiManager?.OnLevelStart(CurrentLevel);

        _levelRunning = true;
        ChangeState(GameState.Playing);

        Debug.Log($"[GameManager] Level başladı: {CurrentLevel.levelName}");
    }

    public void StartCurrentLevel() => StartLevel(_currentLevelIndex);

    public void GoToNextLevel()
    {
        int next = _currentLevelIndex + 1;
        if (next < allLevels.Length) StartLevel(next);
        else GoToMenu();
    }

    public void GoToMenu()
    {
        ChangeState(GameState.Menu);
        SceneManager.LoadScene("MainMenu");
    }

    public void PauseLevel()
    {
        if (CurrentState != GameState.Playing) return;
        ChangeState(GameState.Paused);
    }

    public void ResumeLevel()
    {
        if (CurrentState != GameState.Paused) return;
        Time.timeScale = 1f;
        _levelRunning = true;
        ChangeState(GameState.Playing);
    }

    // ─── Skor & Kalp ──────────────────────────────────────────────────────────
    /// <summary>
    /// Skora puan ekler. delta negatif olabilir.
    /// </summary>
    public void AddScore(int delta)
    {
        Score = Mathf.Max(0, Score + delta);
        OnScoreChanged?.Invoke(Score);
    }

    /// <summary>
    /// Kalp düşürür. GDD: geç servis -1, yanık waffle -2.
    /// </summary>
    public void LoseHeart(int amount = 1)
    {
        Hearts = Mathf.Max(0, Hearts - amount);
        OnHeartsChanged?.Invoke(Hearts);

        if (Hearts <= 0) EndLevel();
    }

    // ─── Level Sonu ───────────────────────────────────────────────────────────
    private void EndLevel()
    {
        if (!_levelRunning) return;
        _levelRunning = false;

        Stars = CurrentLevel.GetStars(Score);

        // PlayerPrefs'e en iyi skoru kaydet
        string key = $"Level_{_currentLevelIndex}_BestScore";
        int saved = PlayerPrefs.GetInt(key, 0);
        if (Score > saved) PlayerPrefs.SetInt(key, Score);

        string starsKey = $"Level_{_currentLevelIndex}_Stars";
        int savedStars = PlayerPrefs.GetInt(starsKey, 0);
        if (Stars > savedStars) PlayerPrefs.SetInt(starsKey, Stars);

        PlayerPrefs.Save();

        if (Hearts > 0)
        {
            ChangeState(GameState.LevelComplete);
            OnLevelComplete?.Invoke(Stars);
            Debug.Log($"[GameManager] Level tamamlandı! Puan: {Score}, Yıldız: {Stars}");
        }
        else
        {
            ChangeState(GameState.GameOver);
            OnLevelFailed?.Invoke();
            Debug.Log("[GameManager] Level başarısız — kalpler bitti.");
        }
    }

    // ─── Kayıt Okuma ──────────────────────────────────────────────────────────
    public int GetBestScore(int levelIndex)
        => PlayerPrefs.GetInt($"Level_{levelIndex}_BestScore", 0);

    public int GetBestStars(int levelIndex)
        => PlayerPrefs.GetInt($"Level_{levelIndex}_Stars", 0);

    public bool IsLevelUnlocked(int levelIndex)
    {
        if (levelIndex == 0) return true;
        return GetBestStars(levelIndex - 1) > 0;
    }
}

// ─── Enum: Oyun Durumu ────────────────────────────────────────────────────────
public enum GameState
{
    Menu,
    Playing,
    Paused,
    LevelComplete,
    GameOver,
}
