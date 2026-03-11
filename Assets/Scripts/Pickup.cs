using UnityEngine;

public class Pickup : MonoBehaviour
{
    public enum Type { Ammo, Energy }
    public Type type;
    public int amount = 10;

    void Update()
    {
        // תנועת ריחוף קלה למעלה ולמטה
        float yOffset = Mathf.Sin(Time.time * 3f) * 0.1f;
        transform.position += new Vector3(0, yOffset * Time.deltaTime, 0);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc == null) return;

            bool canPickup = false;

            // בדיקה האם המשאב המבוקש כבר מלא
            if (type == Type.Ammo)
            {
                if (pc.currentAmmo < pc.maxAmmo)
                {
                    pc.AddAmmo(amount);
                    canPickup = true;
                }
            }
            else if (type == Type.Energy)
            {
                if (pc.currentEnergy < pc.maxEnergy)
                {
                    pc.AddEnergy(amount);
                    canPickup = true;
                }
            }

            // איסוף והשמדה רק אם השחקן לא היה מלא
            if (canPickup)
            {
                // כאן אפשר להוסיף אפקט סאונד או חלקיקים של איסוף
                Destroy(gameObject);
            }
        }
    }
}