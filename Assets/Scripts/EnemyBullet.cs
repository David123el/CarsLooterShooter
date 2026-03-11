using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public float damage = 10f;
    public float lifeTime = 3f;

    void Start()
    {
        Destroy(gameObject, lifeTime); // השמדה עצמית אחרי זמן מה
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // בדיקה אם פגענו בשחקן
        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage);
            }

            // יצירת אפקט פגיעה (אם יש לך) והשמדת הקליע
            Destroy(gameObject);
        }
    }
}