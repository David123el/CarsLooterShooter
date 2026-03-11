using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Setup")]
    public GameObject enemyPrefab;    // פריפאב האויב שיצרנו
    public Transform player;         // השחקן

    [Header("Spawn Settings")]
    public float spawnRate = 3f;      // כל כמה שניות ייווצר אויב
    public float spawnRadius = 15f;   // מרחק מהשחקן (וודא שזה מחוץ למצלמה)
    public int maxEnemies = 10;      // מקסימום אויבים בו-זמנית על המסך

    private float nextSpawnTime;

    void Update()
    {
        if (player == null) return;

        // העלאת הקושי: מקטין את זמן ההמתנה בין אויבים ככל שהזמן עובר
        // Mathf.Max מבטיח שזה לא ירד מתחת ל-0.5 שניות (כדי שלא יהיה בלתי אפשרי)
        spawnRate = Mathf.Max(0.5f, spawnRate - 0.01f * Time.deltaTime);

        // בדיקה אם הגיע הזמן לייצר אויב ואם לא עברנו את המכסה
        if (Time.time >= nextSpawnTime && GameObject.FindGameObjectsWithTag("Enemy").Length < maxEnemies)
        {
            SpawnEnemy();
            nextSpawnTime = Time.time + spawnRate;
        }
    }

    void SpawnEnemy()
    {
        if (player == null) return;

        // יצירת מיקום אקראי על מעגל מסביב לשחקן
        Vector2 spawnPos = (Vector2)player.position + Random.insideUnitCircle.normalized * spawnRadius;

        // יצירת האויב
        Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
    }

    // ציור המעגל ב-Editor כדי שנדע מאיפה הם מגיעים
    void OnDrawGizmos()
    {
        if (player != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(player.position, spawnRadius);
        }
    }
}