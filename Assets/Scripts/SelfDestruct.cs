using UnityEngine;

public class SelfDestruct : MonoBehaviour
{
    public float delay = 0.5f;

    void Start()
    {
        Destroy(gameObject, delay);
    }
}