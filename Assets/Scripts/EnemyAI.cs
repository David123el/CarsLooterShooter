using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    public Transform player;
    public float baseSpeed = 2f;
    public float chaseSpeed = 5.5f;
    public GameObject scrapPrefab;

    [Header("Health Settings")]
    public float maxHealth = 30f;
    private float currentHealth;

    private Rigidbody2D rb;
    private PlayerController playerScript;
    private float stunTimer;

    [Header("Detection Settings")]
    public float quietRange = 8f;
    public float noisyRange = 15f;

    [Header("Drops")]
    public GameObject ammoPickupPrefab;
    public GameObject energyPickupPrefab;
    [Range(0, 1)] public float dropChance = 0.5f; // 50% סיכוי להפיל משהו

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth; // אתחול חיים

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            playerScript = player.GetComponent<PlayerController>();
        }
    }

    // עדכון הפונקציה לקבלת נזק והדף
    public void TakeDamage(float amount, Vector2 bulletDirection)
    {
        currentHealth -= amount;
        stunTimer = 1.0f; // קיצור זמן ההלם כדי לשמור על קצב מהיר

        // הוספת Knockback פיזיקלי - האויב נדחף אחורה מהקליע
        rb.AddForce(bulletDirection * 5f, ForceMode2D.Impulse);

        // יצירת רסיסים
        SpawnScrap(Random.Range(2, 4));

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void SpawnScrap(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject s = Instantiate(scrapPrefab, transform.position, Quaternion.identity);
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            s.GetComponent<Rigidbody2D>()?.AddForce(randomDir * 3f, ForceMode2D.Impulse);
        }
    }

    void Die()
    {
        if (Random.value <= dropChance)
        {
            // בוחרים רנדומלית בין תחמושת לאנרגיה
            GameObject prefabToSpawn = (Random.value > 0.5f) ? ammoPickupPrefab : energyPickupPrefab;
            Instantiate(prefabToSpawn, transform.position, Quaternion.identity);
        }

        SpawnScrap(Random.Range(5, 8)); // בונוס סקראפ במוות

        Destroy(gameObject);
    }

    void FixedUpdate()
    {
        if (player == null || playerScript == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        // האויב שומע אותך גם אם אתה בדריפט (זה רועש!)
        bool isMakingNoise = playerScript.IsBoosting || playerScript.IsDrifting;
        float currentDetectionRange = isMakingNoise ? noisyRange : quietRange;

        if (distanceToPlayer > currentDetectionRange)
        {
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, Time.fixedDeltaTime * 2f);
            return;
        }

        if (stunTimer > 0)
        {
            stunTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector2 direction = (player.position - transform.position).normalized;

        // האויב מאיץ אם השחקן בורח מהר (Boost או דריפט מהיר)
        float currentSpeed = isMakingNoise ? chaseSpeed : baseSpeed;
        rb.linearVelocity = direction * currentSpeed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        rb.rotation = angle - 90;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, quietRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, noisyRange);
    }
}