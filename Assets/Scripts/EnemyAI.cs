using UnityEngine;

/// <summary>
/// Enemigo inteligente: Patrulla -> Detección -> Persecución -> Retorno -> Patrulla.
/// Tarea práctica "Patrullaje, seguimiento y detección visual".
/// </summary>
public class EnemyAI : MonoBehaviour
{
    // ---------------------------------------------------------------
    // Estados
    // ---------------------------------------------------------------
    public enum EnemyState { Patrol, Chase, Return }

    // Condición para abandonar la persecución (Parte B)
    public enum AbandonCondition
    {
        DistanciaAlPersonaje,        // Opción A
        DistanciaAlAreaDePatrulla,   // Opción B (recomendada)
        DistanciaAUltimaPosicion     // Opción C
    }

    [Header("Patrulla (PingPong)")]
    [SerializeField] private Transform posA;
    [SerializeField] private Transform posB;
    [SerializeField] private float speed = 3f;

    [Header("Persecución (Follower)")]
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private float chaseSpeed = 4.5f;
    [Tooltip("Distancia mínima: el enemigo deja de avanzar dentro de este radio.")]
    [SerializeField] private float minDistance = 1.5f;

    [Header("Detección (Looking)")]
    [Tooltip("Campo visual TOTAL en grados (90 = 45° a cada lado).")]
    [Range(1f, 360f)]
    [SerializeField] private float viewAngle = 90f;
    [Tooltip("Distancia máxima de detección.")]
    [SerializeField] private float viewDistance = 8f;

    [Header("Abandono de persecución")]
    [SerializeField] private AbandonCondition abandonCondition = AbandonCondition.DistanciaAlAreaDePatrulla;
    [Tooltip("Distancia X configurable para abandonar la persecución.")]
    [SerializeField] private float abandonDistance = 10f;
    [Tooltip("Además, abandona si pierde de vista al personaje durante este tiempo (0 = desactivado).")]
    [SerializeField] private float loseSightTime = 0f;

    [Header("Orientación")]
    [SerializeField] private float turnSpeed = 720f; // grados por segundo

    [Header("Depuración")]
    [SerializeField] private EnemyState state = EnemyState.Patrol;

    private Vector3 target;              // destino actual de la patrulla
    private Vector3 lastPatrolPosition;  // dónde abandonó PingPong() (opción C)
    private Vector3 returnPoint;         // punto de la ruta al que vuelve
    private float timeWithoutSight;

    public EnemyState State => state;

    // ---------------------------------------------------------------
    // Ciclo de Unity
    // ---------------------------------------------------------------
    private void Start()
    {
        if (posA == null || posB == null)
        {
            Debug.LogError($"{name}: asigna posA y posB en el Inspector.");
            enabled = false;
            return;
        }
        target = posB.position;
        state = EnemyState.Patrol;
    }

    private void Update()
    {
        switch (state)
        {
            case EnemyState.Patrol:
                PingPong();
                if (Looking())
                {
                    lastPatrolPosition = transform.position; // se guarda al SALIR de la patrulla
                    timeWithoutSight = 0f;
                    state = EnemyState.Chase;
                }
                break;

            case EnemyState.Chase:
                Follower();
                if (ShouldAbandonChase())
                {
                    returnPoint = ClosestPointOnSegment(posA.position, posB.position, transform.position);
                    state = EnemyState.Return;
                }
                break;

            case EnemyState.Return:
                // Durante el retorno NO se llama a Looking(): evita reiniciar la persecución.
                ReturnToRoute();
                break;
        }
    }

    // ---------------------------------------------------------------
    // 01 / PingPong
    // ---------------------------------------------------------------
    private void PingPong()
    {
        MoveTo(target, speed);
        Vector3 goals = target - transform.position;
        if (goals.sqrMagnitude < .001f)
            target = (target == posB.position) ? posA.position : posB.position;
    }

    // ---------------------------------------------------------------
    // 02 / Follower
    // ---------------------------------------------------------------
    private void Follower()
    {
        if (targetCharacter == null) return;

        // El enemigo se mueve sobre el suelo: se usa la posición del personaje a la altura del enemigo.
        Vector3 goal = targetCharacter.position;
        goal.y = transform.position.y;

        Vector3 direction = goal - transform.position;
        FaceDirection(direction); // mira al personaje aunque esté detenido

        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                goal,
                chaseSpeed * Time.deltaTime);
        }
    }

    // ---------------------------------------------------------------
    // 03-A / Looking: detección con producto punto
    // ---------------------------------------------------------------
    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toTarget = targetCharacter.position - transform.position;
        toTarget.y = 0f; // visión en el plano horizontal

        float sqrDist = toTarget.sqrMagnitude;

        // Caso distancia cero: el personaje está encima del enemigo -> se considera detectado.
        if (sqrDist < 0.0001f) return true;

        // Alcance máximo (comparación con distancias al cuadrado, sin raíz)
        if (sqrDist > viewDistance * viewDistance) return false;

        Vector3 dirToTarget = toTarget.normalized;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        // Producto punto entre vectores unitarios = cos(ángulo entre ellos)
        float dot = Vector3.Dot(forward, dirToTarget);

        // Umbral: cos(mitad del campo visual). 90° total -> cos(45°) ≈ 0.707
        float threshold = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);

        return dot >= threshold;
    }

    // ---------------------------------------------------------------
    // 03-B / Condición de abandono
    // ---------------------------------------------------------------
    private bool ShouldAbandonChase()
    {
        if (targetCharacter == null) return true;

        float x2 = abandonDistance * abandonDistance;
        bool abandon = false;

        switch (abandonCondition)
        {
            case AbandonCondition.DistanciaAlPersonaje: // A
                Vector3 toPlayer = targetCharacter.position - transform.position;
                toPlayer.y = 0f;
                abandon = toPlayer.sqrMagnitude > x2;
                break;

            case AbandonCondition.DistanciaAlAreaDePatrulla: // B
                Vector3 closest = ClosestPointOnSegment(posA.position, posB.position, transform.position);
                abandon = (transform.position - closest).sqrMagnitude > x2;
                break;

            case AbandonCondition.DistanciaAUltimaPosicion: // C
                abandon = (transform.position - lastPatrolPosition).sqrMagnitude > x2;
                break;
        }

        // Condición combinada opcional: perder de vista al personaje un tiempo.
        if (!abandon && loseSightTime > 0f)
        {
            timeWithoutSight = Looking() ? 0f : timeWithoutSight + Time.deltaTime;
            abandon = timeWithoutSight >= loseSightTime;
        }

        return abandon;
    }

    // ---------------------------------------------------------------
    // Retorno a la ruta
    // ---------------------------------------------------------------
    private void ReturnToRoute()
    {
        MoveTo(returnPoint, speed);

        if ((returnPoint - transform.position).sqrMagnitude < .001f)
        {
            // Reanuda PingPong hacia el extremo más lejano para recorrer la ruta.
            float dA = (posA.position - transform.position).sqrMagnitude;
            float dB = (posB.position - transform.position).sqrMagnitude;
            target = (dA > dB) ? posA.position : posB.position;
            state = EnemyState.Patrol;
        }
    }

    // ---------------------------------------------------------------
    // Utilidades
    // ---------------------------------------------------------------

    /// Punto más cercano a p sobre el segmento AB (proyección escalar acotada a [0,1]).
    private static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return a;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        return a + ab * t;
    }

    private void MoveTo(Vector3 destination, float moveSpeed)
    {
        FaceDirection(destination - transform.position);
        transform.position = Vector3.MoveTowards(transform.position, destination, moveSpeed * Time.deltaTime);
    }

    /// Orienta transform.forward hacia la dirección de movimiento (solo en el plano XZ).
    private void FaceDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    // ---------------------------------------------------------------
    // Gizmos para la sustentación
    // ---------------------------------------------------------------
    private void OnDrawGizmos()
    {
        Vector3 pos = transform.position;

        // Cono de visión
        Gizmos.color = state == EnemyState.Chase ? Color.red :
                       state == EnemyState.Return ? Color.cyan : Color.yellow;
        Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 left = Quaternion.Euler(0, -viewAngle * 0.5f, 0) * fwd;
        Vector3 right = Quaternion.Euler(0, viewAngle * 0.5f, 0) * fwd;
        Gizmos.DrawLine(pos, pos + left * viewDistance);
        Gizmos.DrawLine(pos, pos + right * viewDistance);
        Gizmos.DrawLine(pos, pos + fwd * viewDistance);

        // Distancia mínima
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(pos, minDistance);

        // Ruta y territorio
        if (posA != null && posB != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(posA.position, posB.position);
            Gizmos.DrawWireSphere(posA.position, 0.3f);
            Gizmos.DrawWireSphere(posB.position, 0.3f);

            if (abandonCondition == AbandonCondition.DistanciaAlAreaDePatrulla)
            {
                Gizmos.color = new Color(1f, 0.5f, 0f);
                Gizmos.DrawWireSphere(posA.position, abandonDistance);
                Gizmos.DrawWireSphere(posB.position, abandonDistance);
            }
        }

        if (Application.isPlaying && state == EnemyState.Return)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pos, returnPoint);
            Gizmos.DrawSphere(returnPoint, 0.2f);
        }
    }
}
