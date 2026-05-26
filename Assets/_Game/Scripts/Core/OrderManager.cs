// ============================================================
//  OrderManager.cs
//  Waffle Wonder | Scripts/Gameplay/
//  Sipariş oluşturma, doğrulama ve sıra yönetimi.
//  GDD Bölüm 3.3 — Müşteri Memnuniyeti Sistemi ile uyumlu.
// ============================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OrderManager : MonoBehaviour
{
    // ─── Inspector ────────────────────────────────────────────────────────────
    [Header("Prefablar")]
    [SerializeField] private CustomerAI customerPrefab;
    [SerializeField] private Transform  customerSpawnPoint;    // Müşteriler buradan girer
    [SerializeField] private Transform  customerWaitArea;      // Bekleme pozisyonu kökü
    [SerializeField] private OrderCardUI orderCardPrefab;
    [SerializeField] private Transform  orderCardParent;       // Sipariş kartları buraya

    [Header("Ayarlar")]
    [SerializeField] private int maxActiveCustomers = 3;

    // ─── State ────────────────────────────────────────────────────────────────
    private LevelData _levelData;
    private readonly List<CustomerAI> _activeCustomers = new();
    private int _spawnedCount;
    private bool _spawning;

    // ─── Events ───────────────────────────────────────────────────────────────
    public static event Action<CustomerAI, bool> OnOrderServed;   // müşteri, doğru mu
    public static event Action<CustomerAI>        OnCustomerLeft;  // sabırsızlanıp gitti

    // ─── Başlatma ─────────────────────────────────────────────────────────────
    public void StartLevel(LevelData data)
    {
        _levelData     = data;
        _spawnedCount  = 0;
        _spawning      = false;

        ClearAll();
        StartCoroutine(SpawnLoop());
    }

    private void ClearAll()
    {
        foreach (var c in _activeCustomers)
            if (c != null) Destroy(c.gameObject);
        _activeCustomers.Clear();
    }

    // ─── Spawn Döngüsü ────────────────────────────────────────────────────────
    private IEnumerator SpawnLoop()
    {
        _spawning = true;

        while (_spawnedCount < _levelData.totalCustomers)
        {
            // Yer açılana kadar bekle
            yield return new WaitUntil(() => _activeCustomers.Count < maxActiveCustomers);

            SpawnCustomer();
            _spawnedCount++;

            // Sonraki müşteri için bekle
            yield return new WaitForSeconds(_levelData.spawnInterval);
        }

        _spawning = false;
    }

    private void SpawnCustomer()
    {
        CustomerData data   = _levelData.GetRandomCustomer();
        RecipeData   recipe = _levelData.GetRandomRecipe();

        if (data == null || recipe == null)
        {
            Debug.LogWarning("[OrderManager] Müşteri veya tarif bulunamadı!");
            return;
        }

        // Prefab oluştur ve başlat
        CustomerAI customer = Instantiate(customerPrefab, customerSpawnPoint.position, Quaternion.identity);
        customer.Initialize(data, recipe, _levelData);
        customer.OnPatience += HandlePatience;

        // Bekleme pozisyonu ata
        Vector3 waitPos = GetWaitPosition(_activeCustomers.Count);
        customer.MoveTo(waitPos);

        _activeCustomers.Add(customer);

        // Sipariş kartı oluştur
        OrderCardUI card = Instantiate(orderCardPrefab, orderCardParent);
        card.Setup(customer);
        customer.AssignOrderCard(card);

        Debug.Log($"[OrderManager] Müşteri spawn: {data.customerName} — {recipe.recipeName}");
    }

    // ─── Sipariş Doğrulama ────────────────────────────────────────────────────
    /// <summary>
    /// WaffleCooker'dan çağrılır. Pişen waffle'ı müşteriye servis eder.
    /// </summary>
    public void ServeOrder(CustomerAI customer, List<IngredientType> servedIngredients, WaffleQuality quality)
    {
        if (!_activeCustomers.Contains(customer)) return;

        bool recipeCorrect = customer.Recipe.Matches(servedIngredients);
        int  heartLoss     = 0;
        int  scoreGain     = 0;

        // GDD Bölüm 3.3 — ceza tablosu
        switch (quality)
        {
            case WaffleQuality.Perfect:
                if (recipeCorrect) scoreGain = customer.Recipe.baseScore + customer.Recipe.perfectBonus;
                else { scoreGain = customer.Recipe.baseScore / 2; heartLoss = 1; }
                break;

            case WaffleQuality.Good:
                scoreGain = recipeCorrect ? customer.Recipe.baseScore : customer.Recipe.baseScore / 3;
                if (!recipeCorrect) heartLoss = 1;
                break;

            case WaffleQuality.Raw:
                heartLoss = 2;   // Çiğ waffle: -2 kalp
                scoreGain = 0;
                break;

            case WaffleQuality.Burned:
                heartLoss = 2;   // Yanık waffle: -2 kalp
                scoreGain = 0;
                break;
        }

        // Uygula
        if (scoreGain > 0)  GameManager.Instance.AddScore(scoreGain);
        if (heartLoss > 0)  GameManager.Instance.LoseHeart(heartLoss);

        // Müşteriyi sahne
        RemoveCustomer(customer);
        OnOrderServed?.Invoke(customer, recipeCorrect);

        Debug.Log($"[OrderManager] Servis: {customer.Data.customerName} | Doğru: {recipeCorrect} | Puan: {scoreGain} | Kalp: -{heartLoss}");
    }

    // ─── Sabırsız Müşteri ─────────────────────────────────────────────────────
    private void HandlePatience(CustomerAI customer)
    {
        // GDD: Geç servis = -1 kalp
        GameManager.Instance.LoseHeart(1);
        RemoveCustomer(customer);
        OnCustomerLeft?.Invoke(customer);

        Debug.Log($"[OrderManager] {customer.Data.customerName} bekledi ve gitti! -1 kalp");
    }

    // ─── Yardımcılar ──────────────────────────────────────────────────────────
    private void RemoveCustomer(CustomerAI customer)
    {
        customer.OnPatience -= HandlePatience;
        _activeCustomers.Remove(customer);

        // Kart temizliği CustomerAI içinde yapılır
        customer.Leave();

        // Kalan müşterileri sıraya diz
        RearrangeCustomers();
    }

    private void RearrangeCustomers()
    {
        for (int i = 0; i < _activeCustomers.Count; i++)
            _activeCustomers[i].MoveTo(GetWaitPosition(i));
    }

    private Vector3 GetWaitPosition(int index)
    {
        // Müşterileri yatay olarak diz; pozisyon ofseti levelda ayarlanabilir
        float spacing = 2.2f;
        return customerWaitArea.position + Vector3.right * (index * spacing);
    }

    // ─── Erişim ───────────────────────────────────────────────────────────────
    public IReadOnlyList<CustomerAI> ActiveCustomers => _activeCustomers.AsReadOnly();
    public bool AllCustomersServed => _spawnedCount >= _levelData.totalCustomers && _activeCustomers.Count == 0;
}

// ─── Enum: Waffle Kalitesi ────────────────────────────────────────────────────
public enum WaffleQuality
{
    Raw     = 0,    // Erken alındı — çiğ
    Good    = 1,    // Normal
    Perfect = 2,    // Altın bölge — ideal zamanlama
    Burned  = 3,    // Geç alındı — yanık
}
