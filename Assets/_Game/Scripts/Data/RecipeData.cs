// ============================================================
//  RecipeData.cs  —  ScriptableObject
//  Waffle Wonder | Data/
//  Her waffle tarifinin verilerini tutar.
//  Kullanım: Assets/_Game/ScriptableObjects/ altında oluştur
// ============================================================

using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Recipe_New", menuName = "WaffleWonder/Recipe Data")]
public class RecipeData : ScriptableObject
{
    [Header("Tarif Bilgisi")]
    public string recipeName;           // "Çikolatalı Waffle"
    public Sprite recipeIcon;           // Sipariş kartında gösterilecek ikon

    [Header("Malzemeler")]
    public List<IngredientType> requiredIngredients;  // Sıra önemli değil, sadece içerik

    [Header("Pişirme")]
    [Range(2f, 8f)]
    public float cookTime = 4f;         // Saniye — ideal pişirme süresi
    [Range(1f, 5f)]
    public float burnBuffer = 3f;       // Pişirme bittikten kaç saniye sonra yanar

    [Header("Puanlama")]
    public int baseScore = 100;         // Doğru serviste kazanılan puan
    public int perfectBonus = 50;       // Mükemmel zamanlama bonusu

    // ─── Doğrulama ────────────────────────────────────────────────────────────
    /// <summary>
    /// Verilen malzeme listesinin bu tarife uyup uymadığını kontrol eder.
    /// Sıra ve fazladan malzeme önemli değildir — içerik eşleşmesi yeterlidir.
    /// </summary>
    public bool Matches(List<IngredientType> servedIngredients)
    {
        if (servedIngredients.Count != requiredIngredients.Count) return false;

        foreach (var ing in requiredIngredients)
        {
            if (!servedIngredients.Contains(ing)) return false;
        }
        return true;
    }
}

// ─── Enum: Malzeme Tipleri ─────────────────────────────────────────────────────
// GDD Bölüm 4.2 — Malzeme Açılış Sırası ile uyumlu
public enum IngredientType
{
    None        = 0,
    Strawberry  = 1,    // Level 2
    Banana      = 2,    // Level 2
    Chocolate   = 3,    // Level 4
    Honey       = 4,    // Level 4
    Walnut      = 5,    // Level 7
    Coconut     = 6,    // Level 7
    IceCream    = 7,    // Level 10 — 2. tava açılır
    Caramel     = 8,    // Level 14
    PeanutButter= 9,    // Level 14
    VIPSpecial  = 10,   // Level 19
}
