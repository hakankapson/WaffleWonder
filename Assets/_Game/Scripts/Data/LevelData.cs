// ============================================================
//  LevelData.cs  —  ScriptableObject
//  Waffle Wonder | Data/
//  Her levelin konfigürasyonunu tutar.
//  GDD Bölüm 4.1 — Level Yapısı ile uyumlu
// ============================================================

using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Level_01", menuName = "WaffleWonder/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Genel")]
    public int levelNumber;
    public string levelName;            // "Sabah Açılışı"
    public int chapterNumber;           // 1, 2 veya 3

    [Header("Süre")]
    public float levelDuration = 120f;  // Level kaç saniye sürer

    [Header("Müşteri")]
    public int totalCustomers = 6;      // Level boyunca kaç müşteri gelir
    [Range(3f, 15f)]
    public float spawnInterval = 6f;    // Müşteriler arası süre (saniye)
    public int maxSimultaneous = 3;     // Ekranda aynı anda max müşteri

    [Header("Waffle")]
    public int panCount = 1;            // Kaç tava aktif (1 veya 2)
    [Range(0.5f, 2f)]
    public float cookSpeedMultiplier = 1f;  // 1 = normal, 0.8 = daha hızlı

    [Header("Tarifler")]
    public List<RecipeData> availableRecipes;   // Bu levelde çıkabilecek tarifler

    [Header("Müşteri Havuzu")]
    public List<CustomerData> customerPool;     // Bu levelde spawn olabilecek müşteriler

    [Header("Kazanma Koşulları")]
    public int oneStarScore  = 100;
    public int twoStarScore  = 250;
    public int threeStarScore= 450;

    [Header("Ödüller")]
    public string unlockMessage;        // Level bitince gösterilecek açılış mesajı
    public IngredientType newIngredient = IngredientType.None;  // Bu levelda açılan yeni malzeme

    // ─── Yardımcı ─────────────────────────────────────────────────────────────
    public int GetStars(int score)
    {
        if (score >= threeStarScore) return 3;
        if (score >= twoStarScore)   return 2;
        if (score >= oneStarScore)   return 1;
        return 0;
    }

    /// <summary>
    /// Havuzdan ağırlıklı rastgele bir müşteri seçer.
    /// </summary>
    public CustomerData GetRandomCustomer()
    {
        if (customerPool == null || customerPool.Count == 0) return null;

        float totalWeight = 0f;
        foreach (var c in customerPool) totalWeight += c.spawnWeight;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        foreach (var c in customerPool)
        {
            cumulative += c.spawnWeight;
            if (roll <= cumulative) return c;
        }

        return customerPool[customerPool.Count - 1];
    }

    /// <summary>
    /// Havuzdan rastgele bir tarif seçer.
    /// </summary>
    public RecipeData GetRandomRecipe()
    {
        if (availableRecipes == null || availableRecipes.Count == 0) return null;
        return availableRecipes[Random.Range(0, availableRecipes.Count)];
    }
}
