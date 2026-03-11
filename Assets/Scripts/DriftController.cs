using UnityEngine;

public class DriftController : MonoBehaviour
{
    [Header("Drift Physics")]
    public float driftGrip = 0.85f;
    public float normalGrip = 1f;

    [Header("Visual Juice")]
    public ParticleSystem[] tireSmoke; // גרור כאן את מערכות החלקיקים
    public TrailRenderer[] tireTracks; // אפשר להשתמש ב-TrailRenderer לסימני צמיגים

    private PlayerController player;
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        player = GetComponent<PlayerController>();

        // כיבוי סימנים בהתחלה
        SetEffects(false);
    }

    void FixedUpdate()
    {
        ApplyDriftPhysics();
        HandleEffects();
    }

    private void ApplyDriftPhysics()
    {
        float currentGrip = player.IsDrifting ? driftGrip : normalGrip;
        Vector2 forwardVelocity = transform.up * Vector2.Dot(rb.linearVelocity, transform.up);
        Vector2 rightVelocity = transform.right * Vector2.Dot(rb.linearVelocity, transform.right);

        rb.linearVelocity = forwardVelocity + (rightVelocity * currentGrip);
    }

    private void HandleEffects()
    {
        // האם אנחנו מבצעים דריפט משמעותי? 
        // בודקים אם יש מהירות צידית גבוהה או שהכפתור לחוץ
        bool isSkidding = player.IsDrifting && rb.linearVelocity.magnitude > 2f;
        SetEffects(isSkidding);
    }

    private void SetEffects(bool active)
    {
        foreach (var ps in tireSmoke)
        {
            var emission = ps.emission;
            emission.enabled = active;

            emission.rateOverTime = active ? (rb.linearVelocity.magnitude * 5f) : 0f;
        }

        foreach (var trail in tireTracks)
        {
            if (trail != null)
            {
                trail.emitting = active;
            }
        }
    }
}