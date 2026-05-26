// ============================================================
//  WaffleCooker.cs
//  Waffle Wonder | Scripts/Gameplay/
//  Pişirme timer, yanma/çiğ durumu ve görsel güncelleme.
//  GDD Bölüm 3.2 — Waffle Yapım Aşamaları ile uyumlu.
// ============================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WaffleCooker : MonoBehaviour
{
    // ─── Inspector ────────────────────────────────────────────────────────────
    [Header("Görsel — Waffle Renk Aşamaları")]
    [SerializeField] private SpriteRenderer waffleRenderer;
    [SerializeField] private Sprite waffleRawSprite;
    [SerializeField] private Sprite waffleGoodSprite;
    [SerializeField] private Sprite wafflePerfectSprite;
    [SerializeField] private Sprite waffleBurnedSprite;

    [Header("Görsel — Progress Bar")]
    [SerializeField] private Image  progressBar;            // Fill image
    [SerializeField] private Image  progressBarBg;
    [SerializeField] private Color  colorRaw     = Color.white;
    [SerializeField] private Color  colorGood    = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color  colorPerfect = new Color(0.85f, 0.55f, 0.1f);
    [SerializeField] private Color  colorBurned  = new Color(0.2f, 0.05f, 0f);

    [Header("Efektler")]
    [SerializeField] private ParticleSystem smokeEffect;    // Yanma dumanı
    [SerializeField] private ParticleSystem steamEffect;    // Pişerken buhar
    [SerializeField] private AudioSource    audioSource;
    [SerializeField] private AudioClip      sizzleClip;
    [SerializeField] private AudioClip      dingClip;
    [SerializeField] private AudioClip      burnClip;

    [Header("Bölgeler (0–1 arası)")]
    [SerializeField, Range(0f, 1f)] private float rawZone     = 0.30f;  // 0–30% = çiğ
    [SerializeField, Range(0f, 1f)] private float goodZone    = 0.60f;  // 30–60% = iyi
    [SerializeField, Range(0f, 1f)] private float perfectZone = 0.90f;  // 60–90% = mükemmel
                                                                          // 90–100% = yanıyor

    // ─── State ────────────────────────────────────────────────────────────────
    public CookerState State     { get; private set; } = CookerState.Empty;
    public float        Progress { get; private set; } = 0f;   // 0–1
    public WaffleQuality Quality => GetQuality();

    private float _cookDuration;    // Bu level için toplam pişirme süresi (saniye)
    private float _burnBuffer;      // Mükemmel bölge bittikten sonra kaç saniye
    private float _elapsed;
    private bool  _cooking;
    private bool  _burnStarted;

    public readonly List<IngredientType> PlacedIngredients = new();

    // ─── Events ───────────────────────────────────────────────────────────────
    public event Action<WaffleCooker>          OnWaffleReady;   // Mükemmel bölge başladı
    public event Action<WaffleCooker>          OnWaffleBurned;  // Yandı
    public event Action<WaffleCooker, WaffleQuality> OnWaffleServed; // Servis edildi

    // ─── Referanslar ──────────────────────────────────────────────────────────
    private OrderManager _orderManager;

    private void Awake()
    {
        _orderManager = FindObjectOfType<OrderManager>();
        SetRendererVisible(false);
    }

    // ─── Başlatma ─────────────────────────────────────────────────────────────
    public void ConfigureForLevel(LevelData level)
    {
        // Tarif cook time ortalaması baz alınabilir; burada level multiplier kullanılır
        _cookDuration = 4f / level.cookSpeedMultiplier;
        _burnBuffer   = 3f;
    }

    // ─── Pişirme Kontrolleri ──────────────────────────────────────────────────
    /// <summary>
    /// Dokunuş ile çağrılır. Tava boşsa pişirme başlatır.
    /// GDD Adım 1: Hamur dök
    /// </summary>
    public void OnTapped()
    {
        if (State == CookerState.Empty)
        {
            StartCooking();
        }
        else if (State == CookerState.Ready || State == CookerState.Burned)
        {
            // Yanmış / hazır waffle'ı temizle
            Reset();
        }
    }

    private void StartCooking()
    {
        State       = CookerState.Cooking;
        _elapsed    = 0f;
        _cooking    = true;
        _burnStarted= false;
        Progress    = 0f;

        PlacedIngredients.Clear();
        SetRendererVisible(true);
        UpdateVisuals();

        PlaySFX(sizzleClip);
        steamEffect?.Play();

        Debug.Log("[WaffleCooker] Pişirme başladı.");
    }

    // ─── Güncelleme ───────────────────────────────────────────────────────────
    private void Update()
    {
        if (!_cooking) return;

        _elapsed += Time.deltaTime;
        Progress = Mathf.Clamp01(_elapsed / _cookDuration);

        UpdateVisuals();

        // Mükemmel bölgeye girdi mi?
        if (!_burnStarted && Progress >= perfectZone)
        {
            _burnStarted = true;
            StartCoroutine(BurnCountdown());
            PlaySFX(dingClip);
            OnWaffleReady?.Invoke(this);
            State = CookerState.Ready;
            Debug.Log("[WaffleCooker] ✅ Waffle hazır!");
        }
    }

    // ─── Yanma ────────────────────────────────────────────────────────────────
    private IEnumerator BurnCountdown()
    {
        yield return new WaitForSeconds(_burnBuffer);

        if (State != CookerState.Ready) yield break;  // Servis edildiyse atla

        State = CookerState.Burned;
        _cooking = false;

        UpdateVisuals();
        PlaySFX(burnClip);
        smokeEffect?.Play();
        steamEffect?.Stop();

        OnWaffleBurned?.Invoke(this);

        // GDD: Yanık waffle = -2 kalp
        GameManager.Instance?.LoseHeart(2);

        Debug.Log("[WaffleCooker] 🔥 Waffle yandı! -2 kalp");
    }

    // ─── Malzeme Ekleme ───────────────────────────────────────────────────────
    /// <summary>
    /// Malzeme ikonu üzerine dokunulduğunda çağrılır.
    /// GDD Adım 3: Malzeme ekle
    /// </summary>
    public bool AddIngredient(IngredientType ingredient)
    {
        if (State != CookerState.Ready)
        {
            Debug.LogWarning("[WaffleCooker] Waffle hazır değil — malzeme eklenemiyor.");
            return false;
        }

        if (PlacedIngredients.Contains(ingredient))
        {
            Debug.Log($"[WaffleCooker] {ingredient} zaten eklendi.");
            return false;
        }

        PlacedIngredients.Add(ingredient);
        Debug.Log($"[WaffleCooker] Malzeme eklendi: {ingredient}");
        return true;
    }

    public bool RemoveIngredient(IngredientType ingredient)
    {
        return PlacedIngredients.Remove(ingredient);
    }

    // ─── Servis ───────────────────────────────────────────────────────────────
    /// <summary>
    /// DragDrop sistemi müşteriye bırakıldığında çağrılır.
    /// GDD Adım 4: Servis et
    /// </summary>
    public void ServeToCustomer(CustomerAI customer)
    {
        if (State != CookerState.Ready && State != CookerState.Burned)
        {
            Debug.LogWarning("[WaffleCooker] Waffle servis için hazır değil.");
            return;
        }

        WaffleQuality quality = Quality;
        _orderManager?.ServeOrder(customer, new List<IngredientType>(PlacedIngredients), quality);

        OnWaffleServed?.Invoke(this, quality);
        Reset();
    }

    // ─── Görsel Güncelleme ────────────────────────────────────────────────────
    private void UpdateVisuals()
    {
        if (progressBar != null)
        {
            progressBar.fillAmount = Progress;
            progressBar.color      = GetProgressColor();
        }

        if (waffleRenderer == null) return;

        switch (State)
        {
            case CookerState.Cooking when Progress < goodZone:
                waffleRenderer.sprite = waffleRawSprite;
                break;
            case CookerState.Cooking when Progress < perfectZone:
                waffleRenderer.sprite = waffleGoodSprite;
                break;
            case CookerState.Ready:
                waffleRenderer.sprite = wafflePerfectSprite;
                break;
            case CookerState.Burned:
                waffleRenderer.sprite = waffleBurnedSprite;
                break;
        }
    }

    private Color GetProgressColor()
    {
        if (Progress < rawZone)     return colorRaw;
        if (Progress < goodZone)    return colorGood;
        if (Progress < perfectZone) return colorPerfect;
        return colorBurned;
    }

    // ─── Yardımcılar ──────────────────────────────────────────────────────────
    private WaffleQuality GetQuality()
    {
        if (State == CookerState.Burned) return WaffleQuality.Burned;
        if (Progress < rawZone)          return WaffleQuality.Raw;
        if (Progress < goodZone)         return WaffleQuality.Good;
        return WaffleQuality.Perfect;
    }

    public void Reset()
    {
        _cooking      = false;
        _burnStarted  = false;
        State         = CookerState.Empty;
        Progress      = 0f;

        PlacedIngredients.Clear();
        SetRendererVisible(false);

        if (progressBar != null) progressBar.fillAmount = 0f;
        smokeEffect?.Stop();
        steamEffect?.Stop();

        StopAllCoroutines();
    }

    private void SetRendererVisible(bool visible)
    {
        if (waffleRenderer != null)
            waffleRenderer.enabled = visible;
    }

    private void PlaySFX(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}

// ─── Enum: Pişirici Durumu ────────────────────────────────────────────────────
public enum CookerState
{
    Empty   = 0,   // Boş tava
    Cooking = 1,   // Pişiyor
    Ready   = 2,   // Hazır (servis bekliyor)
    Burned  = 3,   // Yandı
}
