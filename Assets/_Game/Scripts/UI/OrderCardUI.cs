// ============================================================
//  OrderCardUI.cs
//  Waffle Wonder | Scripts/UI/
//  Sipariş kartı görsel bileşeni.
//  GDD Bölüm 5.2 — Sipariş Kartı ile uyumlu.
// ============================================================

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OrderCardUI : MonoBehaviour
{
    // ─── Inspector ────────────────────────────────────────────────────────────
    [Header("Kart Elemanları")]
    [SerializeField] private Image            customerAvatar;
    [SerializeField] private TextMeshProUGUI  customerNameText;
    [SerializeField] private TextMeshProUGUI  recipeNameText;
    [SerializeField] private Image            patienceBar;        // Fill image
    [SerializeField] private Image[]          heartIcons;         // 3 kalp
    [SerializeField] private Transform        ingredientIconParent;
    [SerializeField] private GameObject       ingredientIconPrefab; // Malzeme ikonu prefabı

    [Header("Durum Göstergeleri")]
    [SerializeField] private GameObject       checkmark;    // Yeşil tik
    [SerializeField] private GameObject       wrongMark;    // Kırmızı X
    [SerializeField] private Image            cardBackground;

    [Header("Renkler")]
    [SerializeField] private Color colorNormal   = Color.white;
    [SerializeField] private Color colorComplete = new Color(0.7f, 1f, 0.7f);
    [SerializeField] private Color colorWrong    = new Color(1f, 0.7f, 0.7f);
    [SerializeField] private Color colorUrgent   = new Color(1f, 0.9f, 0.7f);

    [Header("Animasyon")]
    [SerializeField] private float shakeStrength = 8f;

    // ─── State ────────────────────────────────────────────────────────────────
    private CustomerAI _customer;
    private bool       _completed;

    // ─── Kurulum ──────────────────────────────────────────────────────────────
    public void Setup(CustomerAI customer)
    {
        _customer  = customer;
        _completed = false;

        // Müşteri bilgileri
        if (customerAvatar  != null && customer.Data.idleSprite != null)
            customerAvatar.sprite = customer.Data.idleSprite;
        if (customerNameText != null) customerNameText.text = customer.Data.customerName;
        if (recipeNameText   != null) recipeNameText.text   = customer.Recipe.recipeName;

        // Malzeme ikonları
        BuildIngredientIcons(customer.Recipe);

        // Kalpler
        UpdateHearts(customer.Data.startingHearts);

        // Temizle
        checkmark?.SetActive(false);
        wrongMark?.SetActive(false);
        if (cardBackground != null) cardBackground.color = colorNormal;

        // Giriş animasyonu
        transform.localScale = Vector3.zero;
        LeanTween.scale(gameObject, Vector3.one, 0.35f).setEaseOutBack();
    }

    // ─── Malzeme İkonları ─────────────────────────────────────────────────────
    private void BuildIngredientIcons(RecipeData recipe)
    {
        // Eski ikonları temizle
        foreach (Transform child in ingredientIconParent)
            Destroy(child.gameObject);

        // Her malzeme için bir ikon oluştur
        foreach (var ingredient in recipe.requiredIngredients)
        {
            GameObject icon = Instantiate(ingredientIconPrefab, ingredientIconParent);
            // Gerçek projede ingredient -> sprite map kullanılır
            var img = icon.GetComponent<Image>();
            // img.sprite = IngredientSpriteMap.Get(ingredient);
            var label = icon.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = ingredient.ToString();
        }
    }

    // ─── Güncelleme ───────────────────────────────────────────────────────────
    /// <summary>OrderManager tarafından çerçevede çağrılır (0–1).</summary>
    public void UpdatePatienceBar(float normalized)
    {
        if (patienceBar != null)
        {
            patienceBar.fillAmount = normalized;
            patienceBar.color = normalized > 0.5f ? Color.green
                              : normalized > 0.25f ? Color.yellow
                              : Color.red;
        }

        // Acil durum arka plan rengi
        if (cardBackground != null && normalized < 0.25f)
            cardBackground.color = colorUrgent;
    }

    public void UpdateHearts(int hearts)
    {
        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] == null) continue;
            heartIcons[i].color = i < hearts ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.4f);
        }
    }

    // ─── Tamamlanma Animasyonu ────────────────────────────────────────────────
    /// <summary>
    /// Servis tamamlandığında çağrılır.
    /// GDD 5.2: Yeşil onay animasyonu
    /// </summary>
    public void PlayCompleteAnimation(bool correct)
    {
        _completed = true;

        if (correct)
        {
            checkmark?.SetActive(true);
            if (cardBackground != null) cardBackground.color = colorComplete;
            LeanTween.scale(checkmark, Vector3.one * 1.4f, 0.15f).setLoopPingPong(1).setEaseOutBack();
        }
        else
        {
            wrongMark?.SetActive(true);
            if (cardBackground != null) cardBackground.color = colorWrong;
            StartCoroutine(ShakeCard());
        }
    }

    private IEnumerator ShakeCard()
    {
        Vector3 origin = transform.localPosition;
        float elapsed  = 0f;
        float duration = 0.4f;

        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * shakeStrength;
            transform.localPosition = origin + new Vector3(x, 0f, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localPosition = origin;
    }

    // ─── Gizle & Yok Et ───────────────────────────────────────────────────────
    public void Hide()
    {
        LeanTween.scale(gameObject, Vector3.zero, 0.25f)
            .setEaseInBack()
            .setOnComplete(() => Destroy(gameObject));
    }
}
