// ============================================================
//  DragDrop.cs
//  Waffle Wonder | Scripts/Gameplay/
//  Mobil dokunuş + sürükle-bırak sistemi.
//  Input System (com.unity.inputsystem) kullanır.
//  GDD Bölüm 3.5 — Kontrol Şeması ile uyumlu.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class DragDrop : MonoBehaviour
{
    // ─── Inspector ────────────────────────────────────────────────────────────
    [Header("Sürükleme")]
    [SerializeField] private float dragElevation   = 1f;    // Sürüklenirken Z ofseti
    [SerializeField] private float snapDistance     = 1.2f;  // Müşteriye snap eşiği
    [SerializeField] private LayerMask customerLayer;        // CustomerAI layer maskesi

    [Header("Görsel Geri Bildirim")]
    [SerializeField] private SpriteRenderer plateRenderer;   // Tepsi sprite'ı
    [SerializeField] private Color  normalColor  = Color.white;
    [SerializeField] private Color  snapColor    = Color.green;
    [SerializeField] private Color  invalidColor = new Color(1f, 0.4f, 0.4f);

    [Header("Referanslar")]
    [SerializeField] private WaffleCooker waffleCooker;
    [SerializeField] private Camera       gameCamera;

    // ─── State ────────────────────────────────────────────────────────────────
    private bool        _isDragging;
    private Vector3     _originPosition;
    private CustomerAI  _snapTarget;        // Snap mesafesindeki müşteri
    private float       _longPressTimer;
    private bool        _longPressTriggered;

    private const float LongPressDuration = 0.6f;  // Uzun basış eşiği (sn)

    // ─── Lifecycle ────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (gameCamera == null) gameCamera = Camera.main;
        _originPosition = transform.position;
    }

    private void Update()
    {
        HandleTouchInput();
        if (_isDragging) UpdateDrag();
    }

    // ─── Dokunuş Girişi ───────────────────────────────────────────────────────
    private void HandleTouchInput()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        // Editor'da mouse ile test
        if (Mouse.current.leftButton.wasPressedThisFrame)   OnPressDown();
        if (Mouse.current.leftButton.wasReleasedThisFrame)  OnPressUp();
        if (Mouse.current.leftButton.isPressed)             _longPressTimer += Time.deltaTime;
#else
        if (Touchscreen.current == null) return;

        foreach (var touch in Touchscreen.current.touches)
        {
            if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)   OnPressDown();
            if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended)   OnPressUp();
            if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Stationary) _longPressTimer += Time.deltaTime;
        }
#endif

        // Uzun basış — müşteri ipucusu göster (GDD Bölüm 3.5)
        if (_longPressTimer >= LongPressDuration && !_longPressTriggered)
        {
            _longPressTriggered = true;
            OnLongPress();
        }
    }

    // ─── Basış Başladı ────────────────────────────────────────────────────────
    private void OnPressDown()
    {
        // UI tıklamalarını atla
        if (IsPointerOverUI()) return;

        // Waffle hazır değilse sürükleme başlatma
        if (waffleCooker == null || waffleCooker.State != CookerState.Ready) return;

        _isDragging         = true;
        _longPressTimer     = 0f;
        _longPressTriggered = false;
        _originPosition     = transform.position;

        Debug.Log("[DragDrop] Sürükleme başladı.");
    }

    // ─── Sürükleme ────────────────────────────────────────────────────────────
    private void UpdateDrag()
    {
        Vector3 worldPos = GetPointerWorldPosition();
        worldPos.z = transform.position.z - dragElevation;
        transform.position = worldPos;

        // En yakın müşteriyi bul
        _snapTarget = FindNearestCustomer(worldPos);

        // Renk geri bildirimi
        if (plateRenderer != null)
            plateRenderer.color = _snapTarget != null ? snapColor : normalColor;
    }

    // ─── Basış Bırakıldı ──────────────────────────────────────────────────────
    private void OnPressUp()
    {
        _longPressTimer = 0f;

        if (!_isDragging)
        {
            // Sadece tap — waffle tavası dokunuşu
            waffleCooker?.OnTapped();
            return;
        }

        _isDragging = false;

        if (_snapTarget != null && _snapTarget.IsWaiting)
        {
            // GDD Adım 4: Müşteriye servis et
            waffleCooker?.ServeToCustomer(_snapTarget);
            Debug.Log($"[DragDrop] Servis: {_snapTarget.Data.customerName}");
        }
        else
        {
            // Orijin pozisyona geri dön
            ReturnToOrigin();
            if (plateRenderer != null) plateRenderer.color = normalColor;
            Debug.Log("[DragDrop] Hedef yok — geri döndü.");
        }

        _snapTarget = null;
    }

    // ─── Uzun Basış — İpucu Göster ────────────────────────────────────────────
    private void OnLongPress()
    {
        // Pointer altındaki müşteriyi bul ve tarif ipucunu göster
        Vector3 worldPos = GetPointerWorldPosition();
        CustomerAI customer = FindNearestCustomer(worldPos);

        if (customer != null)
        {
            UIManager.Instance?.ShowRecipeTooltip(customer.Recipe, worldPos);
            Debug.Log($"[DragDrop] Uzun basış — tarif ipucu: {customer.Recipe.recipeName}");
        }
    }

    // ─── Yardımcılar ──────────────────────────────────────────────────────────
    private CustomerAI FindNearestCustomer(Vector3 worldPos)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, snapDistance, customerLayer);
        if (hits.Length == 0) return null;

        CustomerAI nearest   = null;
        float      nearestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            var customer = hit.GetComponent<CustomerAI>();
            if (customer == null || !customer.IsWaiting) continue;

            float dist = Vector3.Distance(worldPos, hit.transform.position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest     = customer;
            }
        }

        return nearest;
    }

    private Vector3 GetPointerWorldPosition()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        Vector3 screen = Mouse.current.position.ReadValue();
#else
        Vector2 screen = Touchscreen.current.primaryTouch.position.ReadValue();
#endif
        screen.z = Mathf.Abs(gameCamera.transform.position.z);
        return gameCamera.ScreenToWorldPoint(screen);
    }

    private bool IsPointerOverUI()
    {
        var eventData = new PointerEventData(EventSystem.current)
        {
            position = GetScreenPosition()
        };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    private Vector2 GetScreenPosition()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        return Mouse.current.position.ReadValue();
#else
        return Touchscreen.current.primaryTouch.position.ReadValue();
#endif
    }

    private void ReturnToOrigin()
    {
        transform.position = _originPosition;
    }

    // ─── Gizmos (Scene View) ──────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, snapDistance);
    }
}
