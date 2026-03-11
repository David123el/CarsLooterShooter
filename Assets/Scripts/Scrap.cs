using UnityEngine;

public class Scrap : MonoBehaviour
{
    [Header("Magnet Settings")]
    public float attractSpeed = 10f;
    public float collectDistance = 0.5f;
    public float magnetRange = 5f;

    [Header("Cleanup & Fade Settings")]
    public float lifeTime = 10f;          // זמן מקסימלי לקיום
    public float maxDistance = 20f;       // מרחק מקסימלי מהשחקן לפני השמדה
    public float fadeStartDistance = 5f;  // באיזה מרחק מהגבול להתחיל להעלם

    private Transform player;
    private Vector3 initialScale;
    private float spawnTime;

    void Start()
    {
        initialScale = transform.localScale;
        spawnTime = Time.time;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector2.Distance(transform.position, player.position);
        float timeLived = Time.time - spawnTime;
        float timeLeft = lifeTime - timeLived;

        // 1. השמדה סופית
        if (timeLeft <= 0 || distance > maxDistance)
        {
            Destroy(gameObject);
            return;
        }

        // 2. לוגיקת מגנטיות (עדיפות עליונה)
        if (distance < magnetRange)
        {
            transform.position = Vector2.MoveTowards(transform.position, player.position, attractSpeed * Time.deltaTime);
            transform.localScale = initialScale;
        }
        // 3. לוגיקת הבהוב והתפוגגות (כשנשאר פחות מ-30% מהזמן או כשמתרחקים)
        else
        {
            float timeRatio = timeLeft / lifeTime; // 1 בהתחלה, 0 בסוף
            float distRatio = Mathf.InverseLerp(maxDistance, maxDistance - fadeStartDistance, distance);

            // בוחרים את הערך הנמוך מביניהם כדי שהאפקט יקרה בכל מקרה
            float finalRatio = Mathf.Min(timeRatio, distRatio);

            if (finalRatio < 0.3f) // מתחיל להבהב ב-30% האחרונים
            {
                // הבהוב: ככל ש-finalRatio קטן יותר, ההבהוב מהיר יותר
                float blinkSpeed = Mathf.Lerp(30f, 10f, finalRatio);
                float blink = Mathf.Sin(Time.time * blinkSpeed);

                if (blink < 0)
                {
                    transform.localScale = Vector3.zero;
                }
                else
                {
                    transform.localScale = initialScale * (finalRatio * 2f); // קצת יותר גדול מהיחס כדי שיראו אותו
                }
            }
            else
            {
                transform.localScale = initialScale;
            }
        }

        // 4. איסוף
        if (distance < collectDistance)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null) pc.AddScrap(1);
            Destroy(gameObject);
        }
    }
}