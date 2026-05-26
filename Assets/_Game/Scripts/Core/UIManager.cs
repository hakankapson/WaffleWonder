// ============================================================
//  UIManager.cs  —  Singleton
//  Waffle Wonder | Scripts/UI/
//  Tüm UI elemanlarını yönetir: skor, kalp, timer, ekranlar.
//  GDD Bölüm 5 — UI/UX Tasarımı ile uyumlu.
// ============================================================

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    // ─── Singleton ────────────────────────────────────────────────────────────
    public static UIManager Instance { get; private set; }

    // ─── Inspector — HUD (GDD 5.1) ────────────────────────────────────────────
    [Header("Üst Bar")]
    [SerializeField] private TextMeshProUGUI levelNameText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image[]         heartIcons;    // 3 kalp ikonu

    [Header("Geri Bildirim (GDD 5.3)")]
    [SerializeField] private GameObject      starBurstEffect;    // Doğru servis
    [SerializeField] private GameObject      wrongIndicator;     // Yanlış — X
    [SerializeField] private GameObject      smokePuff;          // Yanık waffle
    [SerializeField] private GameObject      confettiEffect;     // Level tamamlama
    [SerializeField] private TextMeshProUGUI feedbackText;       // "Mükemmel!", "Yanık!" vb.
    [SerializeField] private float           feedbackDuration = 1.5f;

    [Header("Ekranlar")]
    [SerializeField] private GameObject mainMenuScreen;
    [SerializeField] private GameObject gameHUD;
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private GameObject levelCompleteScreen;
    [SerializeField] private GameObject gameOverScreen;

    [Header("Level Complete")]
    [SerializeField] private TextMeshProUGUI finalScoreText;
    [SerializeField] private Image[]         starImages;         // 3 yıldız
    [SerializeField] private Sprite          starFilledSprite;
    [SerializeField] private Sprite          starEmptySprite;

    [Header("Tooltip")]
    [SerializeField] private GameObject      tooltipPanel;
    [SerializeField] private TextMeshProUGUI tooltipRecipeName;
    [SerializeField] private Image[]         tooltipIngredientIcons;

    // ─── Lifecycle ────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        GameManager.OnScoreChanged     += UpdateScore;
        GameManager.OnHeartsChanged    += UpdateHearts;
        GameManager.OnTimeChanged      += UpdateTimer;
        GameManager.OnLevelComplete    += ShowLevelComplete;
        GameManager.OnLevelFailed      += ShowGameOver;
        GameManager.OnGameStateChanged += HandleStateChange;
    }

    private void OnDisable()
    {
        GameManager.OnScoreChanged     -= UpdateScore;
        GameManager.OnHeartsChanged    -= UpdateHearts;
        GameManager.OnTimeChanged      -= UpdateTimer;
        GameManager.OnLevelComplete    -= ShowLevelComplete;
        GameManager.OnLevelFailed      -= ShowGameOver;
        GameManager.OnGameStateChanged -= HandleStateChange;
    }

    // ─── Level Başlangıcı ─────────────────────────────────────────────────────
    public void OnLevelStart(LevelData level)
    {
        if (levelNameText != null) levelNameText.text = level.levelName;
        UpdateScore(0);
        UpdateHearts(3);
        HideTooltip();
    }

    // ─── HUD Güncellemeleri ───────────────────────────────────────────────────
    private void UpdateScore(int score)
    {
        if (scoreText != null) scoreText.text = score.ToString("N0");
    }

    private void UpdateHearts(int hearts)
    {
        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] == null) continue;
            // Dolu kalp = hearts > i, boş = gri
            heartIcons[i].color = i < hearts ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.5f);
        }
    }

    private void UpdateTimer(float timeLeft)
    {
        if (timerText == null) return;
        int secs = Mathf.CeilToInt(timeLeft);
        timerText.text = secs.ToString();
        // Son 10 saniye kırmızı ve büyük
        timerText.color = timeLeft <= 10f ? Color.red : Color.white;
        if (timeLeft <= 10f)
            timerText.transform.localScale = Vector3.Lerp(
                timerText.transform.localScale,
                Vector3.one * 1.3f,
                Time.deltaTime * 5f
            );
        else
            timerText.transform.localScale = Vector3.one;
    }

    // ─── Geri Bildirim (GDD 5.3) ──────────────────────────────────────────────
    /// <summary>Doğru servis: Yıldız patlaması + ses</summary>
    public void ShowCorrectFeedback(Vector3 worldPos)
    {
        SpawnEffect(starBurstEffect, worldPos);
        ShowFeedback("Mükemmel! ⭐", Color.yellow);
    }

    /// <summary>Yanlış malzeme: Kart sarsılır, kırmızı X</summary>
    public void ShowWrongFeedback(Vector3 worldPos)
    {
        SpawnEffect(wrongIndicator, worldPos);
        ShowFeedback("Yanlış malzeme! ❌", Color.red);
    }

    /// <summary>Yanık waffle: Duman efekti + titreşim</summary>
    public void ShowBurnFeedback(Vector3 worldPos)
    {
        SpawnEffect(smokePuff, worldPos);
        ShowFeedback("Yandı! 🔥", new Color(1f, 0.4f, 0f));
        StartCoroutine(ScreenShake(0.3f, 0.15f));
    }

    private void ShowFeedback(string message, Color color)
    {
        if (feedbackText == null) return;
        StopCoroutine(nameof(HideFeedbackAfterDelay));
        feedbackText.text  = message;
        feedbackText.color = color;
        feedbackText.gameObject.SetActive(true);
        StartCoroutine(HideFeedbackAfterDelay());
    }

    private IEnumerator HideFeedbackAfterDelay()
    {
        yield return new WaitForSeconds(feedbackDuration);
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);
    }

    // ─── Level Complete / Game Over ───────────────────────────────────────────
    private void ShowLevelComplete(int stars)
    {
        StartCoroutine(ShowLevelCompleteCoroutine(stars));
    }

    private IEnumerator ShowLevelCompleteCoroutine(int stars)
    {
        // Konfeti oynat
        SpawnEffect(confettiEffect, Vector3.zero);

        yield return new WaitForSeconds(0.8f);

        gameHUD?.SetActive(false);
        levelCompleteScreen?.SetActive(true);

        if (finalScoreText != null)
            finalScoreText.text = GameManager.Instance.Score.ToString("N0");

        // Yıldızları animasyonla göster
        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null) continue;
            starImages[i].sprite = i < stars ? starFilledSprite : starEmptySprite;
            if (i < stars)
            {
                starImages[i].transform.localScale = Vector3.zero;
                LeanTween.scale(starImages[i].gameObject, Vector3.one, 0.4f)
                    .setDelay(i * 0.25f)
                    .setEaseOutBack();
            }
        }
    }

    private void ShowGameOver()
    {
        gameHUD?.SetActive(false);
        gameOverScreen?.SetActive(true);
    }

    // ─── Ekran Yönetimi ───────────────────────────────────────────────────────
    private void HandleStateChange()
    {
        var state = GameManager.Instance.CurrentState;

        mainMenuScreen?.SetActive(state == GameState.Menu);
        gameHUD?.SetActive(state == GameState.Playing);
        pauseScreen?.SetActive(state == GameState.Paused);

        if (state != GameState.LevelComplete) levelCompleteScreen?.SetActive(false);
        if (state != GameState.GameOver)      gameOverScreen?.SetActive(false);
    }

    // ─── Tooltip (GDD 3.5 — Uzun Basış) ──────────────────────────────────────
    public void ShowRecipeTooltip(RecipeData recipe, Vector3 worldPos)
    {
        if (tooltipPanel == null) return;

        tooltipPanel.SetActive(true);
        if (tooltipRecipeName != null) tooltipRecipeName.text = recipe.recipeName;

        // Malzeme ikonlarını doldur
        for (int i = 0; i < tooltipIngredientIcons.Length; i++)
        {
            bool hasIng = i < recipe.requiredIngredients.Count;
            tooltipIngredientIcons[i].gameObject.SetActive(hasIng);
            // Gerçek projede ingredient sprite map kullanılır
        }

        // Tooltip'i pointer yakınına taşı
        Vector2 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        ((RectTransform)tooltipPanel.transform).anchoredPosition = screenPos;

        // 2 saniye sonra otomatik gizle
        CancelInvoke(nameof(HideTooltip));
        Invoke(nameof(HideTooltip), 2f);
    }

    public void HideTooltip()
    {
        tooltipPanel?.SetActive(false);
    }

    // ─── Buton Callback'leri ──────────────────────────────────────────────────
    // Bunlar Unity Button.OnClick() ile bağlanır
    public void OnPauseButton()   => GameManager.Instance?.PauseLevel();
    public void OnResumeButton()  => GameManager.Instance?.ResumeLevel();
    public void OnRestartButton() => GameManager.Instance?.StartCurrentLevel();
    public void OnNextButton()    => GameManager.Instance?.GoToNextLevel();
    public void OnMenuButton()    => GameManager.Instance?.GoToMenu();

    // ─── Yardımcılar ──────────────────────────────────────────────────────────
    private void SpawnEffect(GameObject prefab, Vector3 worldPos)
    {
        if (prefab == null) return;
        var obj = Instantiate(prefab, worldPos, Quaternion.identity);
        Destroy(obj, 3f);
    }

    private IEnumerator ScreenShake(float duration, float magnitude)
    {
        Vector3 originalPos = Camera.main.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            Camera.main.transform.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Camera.main.transform.localPosition = originalPos;
    }
}
