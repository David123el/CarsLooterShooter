using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 20f;
    public float damage = 10f;
    public float lifeTime = 2f;
    public GameObject impactEffect; // אפקט חלקיקים לפיצוץ קטן

    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        // הקליע טס קדימה מיד עם היווצרותו (transform.up הוא הכיוון הקדמי של הקליע)
        rb.linearVelocity = transform.up * speed;

        // השמדה עצמית אחרי זמן מה
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            // מחפשים את סקריפט האויב על האובייקט שפגענו בו
            EnemyAI enemy = other.GetComponent<EnemyAI>();

            if (enemy != null)
            {
                // שליחת נזק לאויב יחד עם כיוון הקליע (transform.up) עבור ההדף הפיזיקלי
                enemy.TakeDamage(damage, transform.up);
            }

            // יצירת אפקט פגיעה
            if (impactEffect != null)
            {
                Instantiate(impactEffect, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }

        // אם פגענו בקיר (וודא שיש להם Tag או Layer מתאים)
        if (other.CompareTag("Obstacle"))
        {
            // גם פה אפשר ליצור אפקט פגיעה אם רוצים "ג'וס" כשמפספסים את האויב
            Destroy(gameObject);
        }
    }
}