using UnityEngine;

public class DeadZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            player p = other.GetComponent<player>();
            if (p != null)
            {
                p.Respawn();
            }
        }
    }
}