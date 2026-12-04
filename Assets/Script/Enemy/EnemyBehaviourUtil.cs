using UnityEngine;

/// Hàm dùng chung cho ShooterEnemyBehaviour, ChargerEnemyBehaviour, ExploderEnemyBehaviour.
public static class EnemyBehaviourUtil
{
    public static bool HasParameter(Animator animator, string parameterName)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(parameterName))
            return false;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == parameterName) return true;
        }
        return false;
    }

    /// Xoay dần để "đầu" enemy (transform.up) hướng về direction. Sprite enemy hướng lên +Y.
    public static void FaceTowards(Rigidbody2D rb, Vector2 direction, float turnSpeed)
    {
        if (direction.sqrMagnitude < 0.0001f) return;

        float target = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
    }

    public static Transform FindPlayer()
    {
        PlayerMovement p = Object.FindFirstObjectByType<PlayerMovement>();
        return p != null ? p.transform : null;
    }
}
