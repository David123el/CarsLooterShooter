using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI; // חובה עבור ה-Slider

public class WeaponSystem : MonoBehaviour
{
    [Header("Setup")]
    public Transform firePoint;
    public GameObject projectilePrefab;

    [Header("Stats")]
    public float fireRate = 0.2f;
    public float assistAngle = 30f;
    public float scanRange = 10f;

    [Header("Drift Boost Settings")]
    public float driftFireRate = 0.1f;
    public float driftBulletScale = 1.5f;
    public float driftDamageMultiplier = 1.5f;
    public Color driftBulletColor = Color.cyan;

    [Header("Heat System")]
    public Slider heatSlider;            // גרור לכאן את הסליידר מה-Hierarchy
    public float currentHeat = 0f;
    public float maxHeat = 100f;
    public float heatPerShot = 5f;
    public float driftHeatPerShot = 12f;
    public float coolDownRate = 20f;
    public float overheatCooldownTime = 2f;

    private bool isOverheated = false;
    private float overheatTimer = 0f;

    [Header("Physics Interaction")]
    public float recoilForce = 2f;
    public float maxRecoilVelocity = 8f;

    private float nextFireTime;
    private bool isFiring;
    private Transform currentTarget;
    private Rigidbody2D playerRb;
    private PlayerController playerController;

    void Awake()
    {
        playerRb = GetComponentInParent<Rigidbody2D>();
        playerController = GetComponentInParent<PlayerController>();
    }

    void Start()
    {
        isFiring = false;

        // אתחול הסליידר
        if (heatSlider != null)
        {
            heatSlider.maxValue = maxHeat;
            heatSlider.value = 0;
        }
    }

    public void OnFire(InputAction.CallbackContext context)
    {
        if (context.started) isFiring = true;
        if (context.canceled) isFiring = false;
    }

    void Update()
    {
        HandleHeat();
        FindTarget();
        UpdateHeatUI();

        if (isOverheated) return;

        if (playerController == null) return;

        float currentFireRate = (playerController != null && playerController.IsDrifting) ? driftFireRate : fireRate;

        // בדיקה נוספת כאן לפני הקריאה ל-Shoot
        if (isFiring && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + currentFireRate;
        }
        else if (playerController != null && playerController.currentAmmo <= 0)
        {
            isFiring = false; // מפסיק ירי אוטומטית אם נגמר הכדורים
        }
    }

    private void HandleHeat()
    {
        if (isOverheated)
        {
            overheatTimer -= Time.deltaTime;
            if (overheatTimer <= 0)
            {
                isOverheated = false;
                currentHeat = 0;
            }
        }
        else
        {
            if (currentHeat > 0)
            {
                currentHeat -= coolDownRate * Time.deltaTime;
            }
        }
    }

    private void UpdateHeatUI()
    {
        if (heatSlider != null)
        {
            heatSlider.value = currentHeat;

            // בונוס: שינוי צבע הסליידר לאדום כהה בזמן Overheat
            Image fillImage = heatSlider.fillRect.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.color = isOverheated ? Color.red : Color.Lerp(Color.yellow, Color.red, currentHeat / maxHeat);
            }
        }
    }

    private void FindTarget()
    {
        Collider2D[] potentialTargets = Physics2D.OverlapCircleAll(transform.position, scanRange);
        float closestAngle = assistAngle;
        currentTarget = null;

        foreach (var col in potentialTargets)
        {
            if (col.CompareTag("Enemy"))
            {
                Vector2 dirToEnemy = (col.transform.position - transform.position).normalized;
                float angle = Vector2.Angle(transform.up, dirToEnemy);

                if (angle < closestAngle)
                {
                    closestAngle = angle;
                    currentTarget = col.transform;
                }
            }
        }
    }

    private void Shoot()
    {
        // 1. בדיקת תחמושת דרך הפונקציה החדשה ב-PlayerController
        if (!playerController.UseAmmo())
        {
            isFiring = false; // מפסיק לנסות לירות אם אין כדורים
            return;
        }

        bool isDrifting = playerController != null && playerController.IsDrifting;

        // 2. ניהול מערכת החום (Heat System)
        currentHeat += isDrifting ? driftHeatPerShot : heatPerShot;

        if (currentHeat >= maxHeat)
        {
            isOverheated = true;
            currentHeat = maxHeat;
            overheatTimer = overheatCooldownTime;
            isFiring = false;

            // אקורד ה-Juice: אפשר להוסיף כאן אפקט של עשן שיוצא מהקנה בגלל התחממות
            return;
        }

        // 3. יצירת הקליע
        GameObject bullet = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);

        // 4. התאמות בזמן דריפט (אקורד עוצמה)
        if (isDrifting)
        {
            bullet.transform.localScale *= driftBulletScale;
            SpriteRenderer bulletRenderer = bullet.GetComponentInChildren<SpriteRenderer>();
            if (bulletRenderer != null) bulletRenderer.color = driftBulletColor;

            Projectile projScript = bullet.GetComponent<Projectile>();
            if (projScript != null)
            {
                projScript.damage *= driftDamageMultiplier;
            }
        }

        // 5. Aim Assist (היצמדות למטרה בתוך זווית הסיוע)
        if (currentTarget != null)
        {
            Vector2 direction = (currentTarget.position - firePoint.position).normalized;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            bullet.transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        // 6. רתע פיזיקלי (Recoil)
        if (playerRb != null)
        {
            // רתע חזק יותר בזמן דריפט מוסיף לתחושת ה"כאוס" הנשלט
            float finalRecoil = isDrifting ? recoilForce * 1.5f : recoilForce;
            Vector2 recoilDir = -firePoint.up; // דחיפה נגד כיוון הירי

            float currentBackwardsSpeed = Vector2.Dot(playerRb.linearVelocity, recoilDir);

            if (currentBackwardsSpeed < maxRecoilVelocity)
            {
                playerRb.AddForce(recoilDir * finalRecoil, ForceMode2D.Impulse);
            }
        }

        // 7. רעידת מצלמה (Juice)
        CinemachineImpulseSource impulse = GetComponent<CinemachineImpulseSource>();
        if (impulse)
        {
            float impulseStrength = isDrifting ? 0.25f : 0.15f;
            impulse.GenerateImpulse(firePoint.up * -impulseStrength);
        }
    }
}