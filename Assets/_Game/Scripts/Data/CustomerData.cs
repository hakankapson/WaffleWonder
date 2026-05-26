// ============================================================
//  CustomerData.cs  —  ScriptableObject
//  Waffle Wonder | Data/
//  Müşteri tiplerinin şablon verilerini tutar.
//  GDD Bölüm 4.3 — Müşteri Tipleri ile uyumlu
// ============================================================

using UnityEngine;

[CreateAssetMenu(fileName = "Customer_New", menuName = "WaffleWonder/Customer Data")]
public class CustomerData : ScriptableObject
{
    [Header("Kimlik")]
    public string customerName;
    public CustomerType customerType;
    public Sprite idleSprite;
    public Sprite happySprite;
    public Sprite angrySprite;
    public RuntimeAnimatorController animatorController;

    [Header("Bekleme")]
    [Range(5f, 40f)]
    public float patienceSeconds = 20f;     // Müşteri kaç saniye bekler

    [Header("Puanlama")]
    public int startingHearts = 3;          // GDD: Her müşterinin 3 kalp puanı
    public int bonusStarOnPerfect = 1;      // Mükemmel serviste bonus

    [Header("Zorluk Aralığı")]
    public int unlockLevel = 1;             // Bu müşteri kaçıncı levelda çıkar
    public float spawnWeight = 1f;          // Spawn ağırlığı (1 = normal, 0.5 = nadir)
}

// ─── Enum: Müşteri Tipleri ─────────────────────────────────────────────────────
public enum CustomerType
{
    Calm    = 0,    // Sakin — uzun bekleme, basit sipariş (L1–L5)
    Hurried = 1,    // Aceleci — kısa bekleme, ekstra yıldız bonusu (L6+)
    Gourmet = 2,    // Gurme — çok malzemeli, mükemmel pişirme ister (L10+)
    VIP     = 3,    // VIP — özel animasyon, büyük bonus (L19+)
}
