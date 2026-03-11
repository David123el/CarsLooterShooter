using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [Header("Car Physics")]
    public float acceleration = 15f;    // עוצמת האצה
    public float steeringSpeed = 200f;  // מהירות סיבוב ההגה
    public float maxSpeed = 10f;        // מהירות מקסימלית
    public float boostMaxSpeed = 18f;    // מהירות מקסימלית מוגבלת בזמן בוסט
    public float boostAcceleration = 30f; // עוצמת הדחיפה של הבוסט
    public float reverseMultiplier = 0.5f; // רוורס איטי יותר

    [Header("Health System")]
    public float maxHealth = 100f;
    public float currentHealth;
    public Slider healthSlider;
    public float iFramesDuration = 1.5f;
    private bool isInvincible = false;

    [Header("Camera & Visuals")]
    public CinemachineCamera vCam;
    public float normalFOV = 5f;
    public float boostFOV = 6f;
    public float driftFOV = 5.5f;
    public Volume globalVolume;

    [Header("Attack Settings")]
    public float blastRadius = 3f;
    public float blastForce = 20f;
    public float hitStopDuration = 0.1f;

    [Header("Resources")]
    public int maxAmmo = 30;
    public int currentAmmo;
    public float maxEnergy = 100f;
    public float currentEnergy;
    public float energyCostPerBlast = 40f;
    public float energyRegenRate = 5f; // טעינת 5% בשנייה

    [Header("UI Resources")]
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI energyText;
    public TextMeshProUGUI scrapText;
    private int scrapCount = 0;

    // רכיבי Post Processing
    private ChromaticAberration chromatic;
    private LensDistortion lensDist;
    private PaniniProjection panini;
    private Bloom bloom;
    private CinemachineImpulseSource impulseSource;

    // מצבי שחקן
    public bool IsBoosting { get; private set; }
    public bool IsDrifting { get; private set; }

    private Rigidbody2D rb;
    private Vector2 moveInput; // Y = גז/ברקס, X = הגה
    private TrailRenderer trail;
    private SpriteRenderer playerSprite;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        trail = GetComponent<TrailRenderer>();
        impulseSource = GetComponent<CinemachineImpulseSource>();
        playerSprite = GetComponentInChildren<SpriteRenderer>();

        currentHealth = maxHealth;

        currentAmmo = maxAmmo;
        currentEnergy = maxEnergy;
        UpdateResourceUI();
    }

    void Start()
    {
        // שליפת אפקטים מה-Volume
        if (globalVolume && globalVolume.profile.TryGet(out chromatic)) { }
        if (globalVolume && globalVolume.profile.TryGet(out lensDist)) { }
        if (globalVolume && globalVolume.profile.TryGet(out panini)) { }
        if (globalVolume && globalVolume.profile.TryGet(out bloom)) { }

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        UpdateScrapUI();
    }

    void Update()
    {
        // עדכון FOV דינמי
        float targetFOV = IsBoosting ? boostFOV : (IsDrifting ? driftFOV : normalFOV);
        var lens = vCam.Lens;
        lens.OrthographicSize = Mathf.Lerp(lens.OrthographicSize, targetFOV, Time.deltaTime * 4f);
        vCam.Lens = lens;

        if (trail) trail.emitting = IsBoosting;

        // טעינת אנרגיה פסיבית (אקורד התמדה)
        if (currentEnergy < maxEnergy)
        {
            currentEnergy += energyRegenRate * Time.deltaTime;
            UpdateResourceUI();
        }

        HandleEffectRecovery();

        // עדכון UI
        if (healthSlider != null)
            healthSlider.value = Mathf.Lerp(healthSlider.value, currentHealth, Time.deltaTime * 10f);

        if (scrapText != null && scrapText.transform.localScale != Vector3.one)
            scrapText.transform.localScale = Vector3.Lerp(scrapText.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 10f);
    }

    void FixedUpdate()
    {
        ApplyEngineForce();
        ApplySteering();
        ApplyFriction();
    }

    private void ApplyEngineForce()
    {
        // חישוב מהירות קדימה ביחס לרכב
        float forwardSpeed = Vector2.Dot(transform.up, rb.linearVelocity);

        // קביעת התקרה הנוכחית (מהירות רגילה או בוסט)
        float currentMaxSpeed = IsBoosting ? boostMaxSpeed : maxSpeed;

        // אם אנחנו כבר מעל המהירות המקסימלית המותרת והשחקן מנסה להאיץ - נעצור
        if (moveInput.y > 0 && forwardSpeed > currentMaxSpeed) return;

        // הגבלת מהירות ברוורס
        if (moveInput.y < 0 && forwardSpeed < -maxSpeed * reverseMultiplier) return;

        // חישוב הכוח להפעלה
        float force = moveInput.y * (IsBoosting ? boostAcceleration : acceleration);

        if (moveInput.y < 0) force *= reverseMultiplier;

        rb.AddForce(transform.up * force, ForceMode2D.Force);
    }

    private void ApplySteering()
    {
        // מאפשר היגוי רק אם יש תנועה מינימלית
        float minSpeedForSteer = rb.linearVelocity.magnitude / 5f;
        minSpeedForSteer = Mathf.Clamp01(minSpeedForSteer);

        // היפוך הגה ברוורס
        float direction = Vector2.Dot(rb.linearVelocity, transform.up) >= 0 ? 1 : -1;

        float rotation = -moveInput.x * steeringSpeed * minSpeedForSteer * direction;
        rb.angularVelocity = rotation;
    }

    private void ApplyFriction()
    {
        // חישוב מהירות צדית לעומת קדימה
        Vector2 forwardVelocity = transform.up * Vector2.Dot(rb.linearVelocity, transform.up);
        Vector2 rightVelocity = transform.right * Vector2.Dot(rb.linearVelocity, transform.right);

        // בזמן דריפט אנחנו משאירים יותר מהירות צדית (החלקה)
        float driftFactor = IsDrifting ? 0.96f : 0.1f;
        rb.linearVelocity = forwardVelocity + (rightVelocity * driftFactor);
    }

    // --- מערכת נזק ---
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy") && !isInvincible)
        {
            TakeDamage(10f);
            Vector2 pushDir = (transform.position - collision.transform.position).normalized;
            rb.AddForce(pushDir * 12f, ForceMode2D.Impulse);
        }
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        if (healthSlider != null) healthSlider.value = currentHealth;
        if (chromatic) chromatic.intensity.Override(1f);
        if (impulseSource) impulseSource.GenerateImpulse(0.6f);

        if (currentHealth <= 0) Die();
        else StartCoroutine(InvincibilityCoroutine());
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;
        Color originalColor = playerSprite.color;
        Color flashColor = new Color(originalColor.r, originalColor.g, originalColor.b, 0.3f);

        float elapsed = 0f;
        while (elapsed < iFramesDuration)
        {
            playerSprite.color = (playerSprite.color == originalColor) ? flashColor : originalColor;
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        playerSprite.color = originalColor;
        isInvincible = false;
    }

    // --- Input Action Callbacks ---
    public void OnMove(InputAction.CallbackContext context) => moveInput = context.ReadValue<Vector2>();

    public void OnBoost(InputAction.CallbackContext context)
    {
        if (context.started) IsBoosting = true;
        else if (context.canceled) IsBoosting = false;
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (context.started && currentEnergy >= energyCostPerBlast)
        {
            currentEnergy -= energyCostPerBlast;
            ExecuteBlast();
            UpdateResourceUI();
        }
    }

    // פונקציה חדשה שסקריפט הנשק חייב לקרוא לה!
    public bool UseAmmo()
    {
        if (currentAmmo > 0)
        {
            currentAmmo--;
            UpdateResourceUI();
            return true; // יש ירי
        }
        return false; // אין תחמושת
    }

    public void AddAmmo(int amount)
    {
        currentAmmo = Mathf.Min(currentAmmo + amount, maxAmmo);
        UpdateResourceUI();
    }

    public void AddEnergy(int amount)
    {
        currentEnergy = Mathf.Min(currentEnergy + amount, maxEnergy);
        UpdateResourceUI();
    }

    public void UpdateResourceUI()
    {
        if (ammoText) ammoText.text = $"AMMO: {currentAmmo}";
        if (energyText) energyText.text = $"ENERGY: {currentEnergy:0}%";
    }

    public void OnDrift(InputAction.CallbackContext context)
    {
        if (context.started) IsDrifting = true;
        if (context.canceled) IsDrifting = false;
    }

    // --- מתקפות ו-Juice ---
    private void ExecuteBlast()
    {
        // שימוש ב-OverlapCircleAll
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, blastRadius);
        bool hitAnything = false;

        foreach (var enemyCollider in hitEnemies)
        {
            if (enemyCollider.CompareTag("Enemy"))
            {
                Rigidbody2D enemyRb = enemyCollider.GetComponent<Rigidbody2D>();
                if (enemyRb != null)
                {
                    hitAnything = true;
                    Vector2 pushDir = (enemyCollider.transform.position - transform.position).normalized;

                    // חשוב: איפוס מהירות כדי שההדיפה תהיה חדה
                    enemyRb.linearVelocity = Vector2.zero;
                    enemyRb.AddForce(pushDir * blastForce, ForceMode2D.Impulse);

                    // שליחת נזק
                    enemyCollider.GetComponent<EnemyAI>()?.TakeDamage(20f, pushDir);
                }
            }
        }

        // הפעלת Juice רק אם באמת פגענו במשהו
        if (hitAnything)
        {
            if (impulseSource) impulseSource.GenerateImpulse();
            StartCoroutine(HitStopCoroutine(hitStopDuration));
        }
    }

    private IEnumerator HitStopCoroutine(float duration)
    {
        if (chromatic) chromatic.intensity.Override(1f);
        if (lensDist) lensDist.intensity.Override(-0.5f);
        if (bloom) bloom.intensity.Override(8f);
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
    }

    private void HandleEffectRecovery()
    {
        float speed = Time.unscaledDeltaTime * 5f;
        if (bloom) bloom.intensity.value = Mathf.Lerp(bloom.intensity.value, 0.5f, speed);
        if (lensDist) lensDist.intensity.value = Mathf.Lerp(lensDist.intensity.value, 0, speed);
        if (chromatic) chromatic.intensity.value = Mathf.Lerp(chromatic.intensity.value, 0, speed);
    }

    void Die() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    public void AddScrap(int amount) { scrapCount += amount; UpdateScrapUI(); }
    private void UpdateScrapUI() { if (scrapText != null) scrapText.text = $"SCRAP: {scrapCount:D3}"; }
}