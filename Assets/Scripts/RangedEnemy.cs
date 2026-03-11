using UnityEngine;

public class RangedEnemy : MonoBehaviour
{
    public Transform player;
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float shootingRange = 7f;
    public float stopRange = 5f;
    public float fireRate = 2f;
    private float nextFireTime;

    void Update()
    {
        if (player == null) return;

        float distance = Vector2.Distance(transform.position, player.position);

        // סיבוב לכיוון השחקן
        Vector2 dir = (player.position - transform.position).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        // תנועה (רק אם רחוק מדי)
        if (distance > stopRange)
        {
            transform.position = Vector2.MoveTowards(transform.position, player.position, 2f * Time.deltaTime);
        }

        // ירי
        if (distance <= shootingRange && Time.time >= nextFireTime)
        {
            // יצירת הכדור בנקודת היציאה ולא במרכז
            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);

            // וודא שלקליע יש מהירות!
            Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = firePoint.up * 10f; // 10 זה מהירות הכדור
            }

            nextFireTime = Time.time + fireRate;
        }
    }
}