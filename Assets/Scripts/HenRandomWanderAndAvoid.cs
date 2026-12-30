using UnityEngine;

namespace DuoProject
{
    /// <summary>
    /// Hen AI: random wandering inside parent area + short front raycast to avoid player (3D).
    /// </summary>
    public sealed class HenRandomWanderAndAvoid : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform player;

        [Header("Movement")]
        [SerializeField] private float wanderSpeed = 1.2f;
        [SerializeField] private float escapeSpeed = 2.6f;
        [SerializeField] private float turnSpeedDegrees = 240f;
        [SerializeField] private float targetReachedDistance = 0.08f;
        [SerializeField] private Vector2 wanderPauseRange = new Vector2(0.5f, 1.5f);

        [Header("Parent Area (local XZ plane)")]
        [SerializeField] private bool useParentBoxCollider = true;
        [SerializeField] private Vector2 manualHalfSize = new Vector2(2f, 2f);
        [SerializeField] private float borderPadding = 0.1f;

        [Header("Player Detection")]
        [SerializeField] private float rayDistance = 3f;
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private bool useLayerMaskFilter = true;
        [SerializeField] private bool requireFacingPlayer = false;
        [SerializeField] [Range(0f, 1f)] private float facingDotThreshold = 0.35f;
        [SerializeField] private bool requireClearLineOfSight = false;
        [SerializeField] private float escapeDuration = 0.9f;
        [SerializeField] private bool debugDetection = true;

        private Transform _parent;
        private Vector2 _localTarget;
        private float _waitTimer;
        private float _escapeTimer;
        private Vector2 _escapeDirection;
        private Vector2 _lastMoveDirection = Vector2.right; // local XZ direction.
        private Vector2 _areaHalfSize;
        private float _fixedLocalY;

        private void Awake()
        {
            _parent = transform.parent;
            _fixedLocalY = transform.localPosition.y;
            ResolveAreaHalfSize();
            PickNewWanderTarget();
        }

        private void OnValidate()
        {
            if (wanderPauseRange.x < 0f) wanderPauseRange.x = 0f;
            if (wanderPauseRange.y < wanderPauseRange.x) wanderPauseRange.y = wanderPauseRange.x;
            if (targetReachedDistance < 0.01f) targetReachedDistance = 0.01f;
            if (rayDistance < 0.05f) rayDistance = 0.05f;
            if (escapeDuration < 0f) escapeDuration = 0f;
            if (turnSpeedDegrees < 1f) turnSpeedDegrees = 1f;
            if (borderPadding < 0f) borderPadding = 0f;
            if (manualHalfSize.x < 0.05f) manualHalfSize.x = 0.05f;
            if (manualHalfSize.y < 0.05f) manualHalfSize.y = 0.05f;
        }

        private void Update()
        {
            if (_parent == null) return;
           
            ResolveAreaHalfSize();

            if (TryStartEscape())
            {
                _escapeTimer = escapeDuration;
            }

            if (_escapeTimer > 0f)
            {
                _escapeTimer -= Time.deltaTime;
                MoveLocal(_escapeDirection, escapeSpeed);
                return;
            }

            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.deltaTime;
                return;
            }

            Vector2 current = new Vector2(transform.localPosition.x, transform.localPosition.z);
            Vector2 toTarget = _localTarget - current;

            if (toTarget.magnitude <= targetReachedDistance)
            {
                _waitTimer = Random.Range(wanderPauseRange.x, wanderPauseRange.y);
                PickNewWanderTarget();
                return;
            }

            MoveLocal(toTarget.normalized, wanderSpeed);
        }

        private bool TryStartEscape()
        {
            if (player == null) return false;

            Vector3 toPlayerWorld = player.position - transform.position;
            toPlayerWorld.y = 0f;
            float playerDistance = toPlayerWorld.magnitude;
            if (playerDistance <= 0.0001f) return false;

            Vector3 playerDirWorld = toPlayerWorld / playerDistance;
            Vector2 playerDir = new Vector2(playerDirWorld.x, playerDirWorld.z);
            Vector2 facing = _lastMoveDirection.sqrMagnitude > 0.0001f ? _lastMoveDirection.normalized : Vector2.right;

            float dot = Vector2.Dot(facing, playerDir);
            if (requireFacingPlayer)
            {
                if (dot < facingDotThreshold) return false;
            }

            // Primary detection uses assigned player transform distance/facing.
            bool playerDetected = playerDistance <= rayDistance;

            RaycastHit hit = default;
            if (requireClearLineOfSight)
            {
                int losMask = useLayerMaskFilter ? playerLayer.value : Physics.AllLayers;
                bool hasHit = Physics.Raycast(transform.position, playerDirWorld, out hit, rayDistance, losMask);
                playerDetected = playerDetected && hasHit && hit.collider != null;
               
                if (!useLayerMaskFilter)
                {
                    
                    playerDetected = playerDetected && IsPlayerCollider(hit.collider);
                }
                   
            }

            if (debugDetection)
            {
                string hitName = hit.collider != null ? hit.collider.name : "none";
                Debug.Log($"Hen detect check | dot:{dot:F2} dist:{playerDistance:F2} hit:{hitName} detected:{playerDetected}");
                Debug.DrawRay(transform.position, playerDirWorld * rayDistance, playerDetected ? Color.green : Color.red, 0.1f);
            }

            if (!playerDetected) return false;

            // Run directly opposite from player.
            _escapeDirection = -playerDir;
            if (debugDetection)
                Debug.Log($"Hen spotted player! Escaping with direction {_escapeDirection}");
            return true;
        }

        private bool IsPlayerCollider(Collider hitCollider)
        {
            if (player == null || hitCollider == null) return false;
            if (hitCollider.transform == player) return true;
            if (hitCollider.transform.IsChildOf(player)) return true;
            Rigidbody rb = hitCollider.attachedRigidbody;
            return rb != null && (rb.transform == player || rb.transform.IsChildOf(player));
        }

        private void MoveLocal(Vector2 direction, float speed)
        {
            if (direction.sqrMagnitude < 0.0001f) return;

            Vector2 desiredDirection = direction.normalized;
            _lastMoveDirection = GetSmoothedDirection(desiredDirection);

            Vector2 current = new Vector2(transform.localPosition.x, transform.localPosition.z);
            Vector2 next = current + (_lastMoveDirection * speed * Time.deltaTime);
            next.x = Mathf.Clamp(next.x, -_areaHalfSize.x, _areaHalfSize.x);
            next.y = Mathf.Clamp(next.y, -_areaHalfSize.y, _areaHalfSize.y);
            
            transform.localPosition = new Vector3(next.x, _fixedLocalY, next.y);
        }

        private Vector2 GetSmoothedDirection(Vector2 desiredDirection)
        {
            if (_lastMoveDirection.sqrMagnitude < 0.0001f)
                return desiredDirection;

            float currentAngle = Mathf.Atan2(_lastMoveDirection.y, _lastMoveDirection.x) * Mathf.Rad2Deg;
            float targetAngle = Mathf.Atan2(desiredDirection.y, desiredDirection.x) * Mathf.Rad2Deg;
            float nextAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, turnSpeedDegrees * Time.deltaTime);
            float nextAngleRad = nextAngle * Mathf.Deg2Rad;

            return new Vector2(Mathf.Cos(nextAngleRad), Mathf.Sin(nextAngleRad));
        }

        private void PickNewWanderTarget()
        {
            _localTarget = new Vector2(
                Random.Range(-_areaHalfSize.x, _areaHalfSize.x),
                Random.Range(-_areaHalfSize.y, _areaHalfSize.y)
            );
        }

        private void ResolveAreaHalfSize()
        {
            Vector2 half = manualHalfSize;
            if (useParentBoxCollider && _parent != null)
            {
                BoxCollider box = _parent.GetComponent<BoxCollider>();
                if (box != null)
                {
                    // Convert collider size to local half extents in parent XZ plane.
                    half = new Vector2(box.size.x * 0.5f, box.size.z * 0.5f);
                }
            }

            _areaHalfSize = new Vector2(
                Mathf.Max(0.05f, half.x - borderPadding),
                Mathf.Max(0.05f, half.y - borderPadding)
            );
        }

        private void OnDrawGizmosSelected()
        {
            Transform p = transform.parent;
            if (p == null) return;

            ResolveAreaHalfSize();

            Gizmos.color = Color.yellow;
            Vector3 c = p.position;
            Vector3 s = new Vector3(_areaHalfSize.x * 2f, 0.05f, _areaHalfSize.y * 2f);
            Gizmos.matrix = Matrix4x4.TRS(c, p.rotation, p.lossyScale);
            Gizmos.DrawWireCube(Vector3.zero, s);

            Vector3 dir = new Vector3(_lastMoveDirection.x, 0f, _lastMoveDirection.y);
            Gizmos.color = Color.red;
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.DrawLine(transform.position, transform.position + (dir.normalized * rayDistance));
        }
    }
}
