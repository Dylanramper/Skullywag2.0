using UnityEngine;

public class TentacleDamage : MonoBehaviour
{
    private CursedBoss cursedBoss;

    [SerializeField] private int tentacleIndex;

    private void Awake()
    {
        cursedBoss = GetComponentInParent<CursedBoss>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            cursedBoss.TentacleHitPlayer(tentacleIndex);
        }
    }
}