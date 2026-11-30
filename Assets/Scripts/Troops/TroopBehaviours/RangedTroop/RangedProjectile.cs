using UnityEngine;

public class RangedProjectile : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField, Min(0.1f)] private float speed = 10f;
    [SerializeField, Min(0.1f)] private float lifetime = 5f;

    private ATroop attacker;
    private ATroop troopTarget;
    private BaseSystem baseTarget;
    private int damage;

    public void Initialize(ATroop attacker, ATroop target, int damage)
    {
        this.attacker = attacker;
        troopTarget = target;
        baseTarget = null;
        this.damage = damage;

        Destroy(gameObject, lifetime);
    }

    public void Initialize(ATroop attacker, BaseSystem target, int damage)
    {
        this.attacker = attacker;
        baseTarget = target;
        troopTarget = null;
        this.damage = damage;

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (troopTarget != null)
        {
            if (!CombatSystem.IsValidEnemy(attacker, troopTarget))
            {
                Destroy(gameObject);
                return;
            }

            MoveTowardsTarget(troopTarget.transform.position);
            return;
        }

        if (baseTarget != null)
        {
            if (baseTarget.IsDestroyed() || attacker.GetFaction() == baseTarget.GetFaction())
            {
                Destroy(gameObject);
                return;
            }

            MoveTowardsTarget(baseTarget.transform.position);
            return;
        }

        Destroy(gameObject);
    }

    private void MoveTowardsTarget(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        float distance = direction.magnitude;
        float movement = speed * Time.deltaTime;

        if (distance <= movement)
        {
            HitTarget();
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, movement);

        if (direction.sqrMagnitude > 0.001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void HitTarget()
    {
        if (troopTarget != null && CombatSystem.IsValidEnemy(attacker, troopTarget))
        {
            HealthComponent health = troopTarget.GetHealth();

            if (health != null)
            {
                health.TakeDamage(damage);

                if (health.IsDead())
                    health.Die();
            }
        }
        else if (baseTarget != null && !baseTarget.IsDestroyed() && attacker.GetFaction() != baseTarget.GetFaction())
        {
            HealthComponent health = baseTarget.GetHealth();

            if (health != null)
            {
                health.TakeDamage(damage);

                if (health.IsDead())
                    health.Die();
            }
        }

        Destroy(gameObject);
    }
}