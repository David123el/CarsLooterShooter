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
    public float acceleration = 15f;
    public float steeringSpeed = 200f;
    public float maxSpeed = 10f;
    public float boostMaxSpeed = 18f;
    public float boostAcceleration = 30f;
    public float reverseMultiplier = 0.5f;

    [Header("Health System")]
    public float maxHealth = 100f;
    public float currentHealth;
    public Slider healthSlider;
    public float iFramesDuration = 1.5f;
    private bool isInvincible = false;
    private Coroutine invincibilityRoutine; // לניהול בטוח של ההבהוב

    [Header("Boost System")]
    public float maxBoostStamina = 100f;
    public float currentBoostStamina;
    public float boostDrainRate = 25f;  // כמה אחוזים יורדים בשנייה
    public float boostRegenRate = 15f; // כמה אחוזים עולים בשנייה
    public Slider boostSlider;         // גרור לכאן סליידר חדש ב-UI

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
    public float energyRegenRate = 5f;

    [Header("UI Resources")]
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI energyText;
    public TextMeshProUGUI scrapText;
    private int scrapCount = 0;

    private ChromaticAberration chromatic;
    private LensDistortion lensDist;
    private PaniniProjection panini;
    private Bloom bloom;
    private CinemachineImpulseSource impulseSource;

    public bool IsBoosting { get; private set; }
    public bool IsDrifting { get; private set; }

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private TrailRenderer trail;
    private SpriteRenderer playerSprite;
    private Color originalSpriteColor; // שמירת הצבע המקורי

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        trail = GetComponent<TrailRenderer>();
        impulseSource = GetComponent<CinemachineImpulseSource>();
        playerSprite = GetComponentInChildren<SpriteRenderer>();

        if (playerSprite != null)
            originalSpriteColor = playerSprite.color;

        currentHealth = maxHealth;
        currentBoostStamina = maxBoostStamina;
        currentAmmo = maxAmmo;
        currentEnergy = maxEnergy;
        UpdateResourceUI();
    }

    void Start()
    {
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

        // טעינת אנרגיה פסיבית
        if (currentEnergy < maxEnergy)
        {
            currentEnergy += energyRegenRate * Time.deltaTime;
            UpdateResourceUI();
        }

        HandleEffectRecovery();
        HandleBoostStamina();

        // עדכון הסליידר של הבוסט ב-UI
        if (boostSlider != null)
            boostSlider.value = currentBoostStamina;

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
        float forwardSpeed = Vector2.Dot(transform.up, rb.linearVelocity);
        float currentMaxSpeed = IsBoosting ? boostMaxSpeed : maxSpeed;

        if (moveInput.y > 0 && forwardSpeed > currentMaxSpeed) return;
        if (moveInput.y < 0 && forwardSpeed < -maxSpeed * reverseMultiplier) return;

        float force = moveInput.y * (IsBoosting ? boostAcceleration : acceleration);
        if (moveInput.y < 0) force *= reverseMultiplier;

        rb.AddForce(transform.up * force, ForceMode2D.Force);
    }

    private void ApplySteering()
    {
        float minSpeedForSteer = rb.linearVelocity.magnitude / 5f;
        minSpeedForSteer = Mathf.Clamp01(minSpeedForSteer);
        float direction = Vector2.Dot(rb.linearVelocity, transform.up) >= 0 ? 1 : -1;

        float rotation = -moveInput.x * steeringSpeed * minSpeedForSteer * direction;
        rb.angularVelocity = rotation;
    }

    private void ApplyFriction()
    {
        Vector2 forwardVelocity = transform.up * Vector2.Dot(rb.linearVelocity, transform.up);
        Vector2 rightVelocity = transform.right * Vector2.Dot(rb.linearVelocity, transform.right);

        float driftFactor = IsDrifting ? 0.96f : 0.1f;
        rb.linearVelocity = forwardVelocity + (rightVelocity * driftFactor);
    }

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
        if (isInvincible) return;

        currentHealth -= amount;
        if (healthSlider != null) healthSlider.value = currentHealth;
        if (chromatic) chromatic.intensity.Override(1f);
        if (impulseSource) impulseSource.GenerateImpulse(0.6f);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (invincibilityRoutine != null) StopCoroutine(invincibilityRoutine);
            invincibilityRoutine = StartCoroutine(InvincibilityCoroutine());
        }
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;
        Color flashColor = new Color(originalSpriteColor.r, originalSpriteColor.g, originalSpriteColor.b, 0.3f);

        float elapsed = 0f;
        while (elapsed < iFramesDuration)
        {
            playerSprite.color = (playerSprite.color == originalSpriteColor) ? flashColor : originalSpriteColor;
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }

        playerSprite.color = originalSpriteColor; // תמיד מחזיר לצבע המקורי בסוף
        isInvincible = false;
        invincibilityRoutine = null;
    }

    public void OnMove(InputAction.CallbackContext context) => moveInput = context.ReadValue<Vector2>();

    public void OnBoost(InputAction.CallbackContext context)
    {
        if (context.started && currentBoostStamina > 10f) // צריך מינימום אנרגיה כדי להתחיל
        {
            IsBoosting = true;
        }
        else if (context.canceled)
        {
            IsBoosting = false;
        }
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

    public bool UseAmmo()
    {
        if (currentAmmo > 0)
        {
            currentAmmo--;
            UpdateResourceUI();
            return true;
        }
        return false;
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

    private void ExecuteBlast()
    {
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
                    enemyRb.linearVelocity = Vector2.zero;
                    enemyRb.AddForce(pushDir * blastForce, ForceMode2D.Impulse);
                    enemyCollider.GetComponent<EnemyAI>()?.TakeDamage(20f, pushDir);
                }
            }
        }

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

    private void HandleBoostStamina()
    {
        if (IsBoosting && moveInput.y > 0) // בוסט פועל רק כשלוחצים גז
        {
            currentBoostStamina -= boostDrainRate * Time.deltaTime;

            // אם נגמר הבוסט - מפסיקים בכוח
            if (currentBoostStamina <= 0)
            {
                currentBoostStamina = 0;
                IsBoosting = false;
            }
        }
        else
        {
            // טעינה פסיבית כשאנחנו לא בבוסט
            if (currentBoostStamina < maxBoostStamina)
            {
                float currentRegen = IsDrifting ? boostRegenRate * 2f : boostRegenRate;
                currentBoostStamina += currentRegen * Time.deltaTime;
            }
        }
    }

    void Die()
    {
        StopAllCoroutines(); // ניקוי לפני החלפת סצנה
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void AddScrap(int amount) { scrapCount += amount; UpdateScrapUI(); }
    private void UpdateScrapUI() { if (scrapText != null) scrapText.text = $"SCRAP: {scrapCount:D3}"; }
}