
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Enemy : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 2f;

    [Header("Health")]
    [SerializeField] int maxHealth = 2;

    [Header("Hit Feedback")]
    [SerializeField] float flashDuration = 0.1f;

    [Header("Obstacle Avoidance")]
    [SerializeField] float obstacleCheckRadius = 0.4f;
    [SerializeField] LayerMask obstacleLayerMask;

    Transform _player;
    Renderer _renderer;
    Material _materialInstance;
    Color _originalColor;
    int _currentHealth;
    bool _isActive;

    float _slowTimer;
    float _slowPercent;
    float _originalSpeed;
    Vector3 _steerDirection;
    float _steerTimer;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer != null)
        {
            _materialInstance = _renderer.material;
            _originalColor = GetMaterialColor();
        }
        _originalSpeed = moveSpeed;

        // 临时测试：让敌人减速50%，持续99秒
        //ApplySlow(0.9f, 99f);
    }

    void OnEnable()
    {
        _currentHealth = maxHealth;
        _isActive = true;
        moveSpeed = _originalSpeed;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        _player = playerObj != null ? playerObj.transform : null;
    }

    void Update()
    {
        if (!_isActive || _player == null)
            return;

        if (_slowTimer > 0)
        {
            _slowTimer -= Time.deltaTime;
            moveSpeed = _originalSpeed * (1f - _slowPercent);
        }
        else
        {
            moveSpeed = _originalSpeed;
        }

        Vector3 dirToPlayer = (_player.position - transform.position);
        dirToPlayer.y = 0f;

        if (dirToPlayer.sqrMagnitude < 0.001f)
            return;

        dirToPlayer.Normalize();

        if (Physics.CheckSphere(transform.position + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask))
        {
            if (_steerTimer <= 0f)
            {
                Vector3 leftDir = -transform.right;
                Vector3 rightDir = transform.right;
                leftDir.y = 0f;
                rightDir.y = 0f;
                leftDir.Normalize();
                rightDir.Normalize();

                bool leftBlocked = Physics.CheckSphere(transform.position + leftDir * obstacleCheckRadius * 1.5f + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask);
                bool rightBlocked = Physics.CheckSphere(transform.position + rightDir * obstacleCheckRadius * 1.5f + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask);

                if (!leftBlocked && !rightBlocked)
                    _steerDirection = (Random.value < 0.5f ? leftDir : rightDir);
                else if (!leftBlocked)
                    _steerDirection = leftDir;
                else if (!rightBlocked)
                    _steerDirection = rightDir;
                else
                    _steerDirection = -dirToPlayer;

                _steerTimer = 0.3f;
            }
            else
            {
                _steerTimer -= Time.deltaTime;
            }

            dirToPlayer = (_steerDirection * 0.7f + dirToPlayer * 0.3f);
            dirToPlayer.y = 0f;
            if (dirToPlayer.sqrMagnitude < 0.0001f)
                return;
            dirToPlayer.Normalize();
        }
        else
        {
            _steerTimer = 0f;
            _steerDirection = Vector3.zero;
        }

        transform.position += dirToPlayer * moveSpeed * Time.deltaTime;
        transform.rotation = Quaternion.LookRotation(dirToPlayer);
    }

    void SteerAroundObstacles(ref Vector3 directionToPlayer)
    {
        directionToPlayer.y = 0f;
        if (directionToPlayer.sqrMagnitude < 0.0001f)
            return;

        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        Vector3 leftDir = -transform.right;
        Vector3 rightDir = transform.right;
        leftDir.y = 0f;
        rightDir.y = 0f;
        leftDir.Normalize();
        rightDir.Normalize();

        float sideCheckDistance = obstacleCheckRadius * 1.5f;
        Vector3 leftCheckCenter = checkCenter + leftDir * sideCheckDistance;
        Vector3 rightCheckCenter = checkCenter + rightDir * sideCheckDistance;

        Collider[] leftHits = Physics.OverlapSphere(leftCheckCenter, obstacleCheckRadius, obstacleLayerMask);
        Collider[] rightHits = Physics.OverlapSphere(rightCheckCenter, obstacleCheckRadius, obstacleLayerMask);

        bool leftClear = leftHits.Length == 0;
        bool rightClear = rightHits.Length == 0;

        Vector3 chosenSide = Vector3.zero;

        if (leftClear && !rightClear)
        {
            chosenSide = leftDir;
        }
        else if (rightClear && !leftClear)
        {
            chosenSide = rightDir;
        }
        else if (leftClear && rightClear)
        {
            if (leftHits.Length == rightHits.Length)
            {
                chosenSide = (Random.value < 0.5f) ? leftDir : rightDir;
            }
            else
            {
                chosenSide = (leftHits.Length < rightHits.Length) ? leftDir : rightDir;
            }
        }
        else
        {
            chosenSide = (leftHits.Length <= rightHits.Length) ? leftDir : rightDir;
        }

        if (chosenSide == Vector3.zero)
            return;

        Vector3 adjusted = chosenSide + directionToPlayer * 0.5f;
        adjusted.y = 0f;
        if (adjusted.sqrMagnitude < 0.0001f)
            return;

        directionToPlayer = adjusted.normalized;
    }

    public void ApplySlow(float percent, float duration)
    {
        _slowPercent = percent;
        _slowTimer = duration;
    }

    public void TakeDamage(int amount)
    {
        if (!_isActive)
            return;

        _currentHealth -= amount;
        StartCoroutine(FlashWhite());

        if (_currentHealth <= 0)
            ReturnToPool();
    }

    IEnumerator FlashWhite()
    {
        SetMaterialColor(Color.white);
        yield return new WaitForSeconds(flashDuration);
        SetMaterialColor(_originalColor);
    }

    Color GetMaterialColor()
    {
        if (_materialInstance == null)
            return Color.red;

        if (_materialInstance.HasProperty(BaseColorId))
            return _materialInstance.GetColor(BaseColorId);

        return _materialInstance.color;
    }

    void SetMaterialColor(Color color)
    {
        if (_materialInstance == null)
            return;

        if (_materialInstance.HasProperty(BaseColorId))
            _materialInstance.SetColor(BaseColorId, color);
        else
            _materialInstance.color = color;
    }

    void ReturnToPool()
    {
        _isActive = false;
        _slowTimer = 0f;
        _slowPercent = 0f;
        StopAllCoroutines();
        SetMaterialColor(_originalColor);

        if (PoolManager.Instance != null)
        {
            ExperienceOrb orb = PoolManager.Instance.ExperienceOrbPool.Get();
            if (orb != null)
            {
                orb.transform.position = transform.position;
                orb.gameObject.SetActive(true);
            }
        }

        if (PoolManager.Instance != null)
            PoolManager.Instance.EnemyPool.Return(this);
        else
            gameObject.SetActive(false);
    }

    void OnDisable()
    {
        _isActive = false;
    }
}
