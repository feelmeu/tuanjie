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

    Transform _player;
    Renderer _renderer;
    Material _materialInstance;
    Color _originalColor;
    int _currentHealth;
    bool _isActive;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer != null)
        {
            _materialInstance = _renderer.material;
            _originalColor = GetMaterialColor();
        }
    }

    void OnEnable()
    {
        _currentHealth = maxHealth;
        _isActive = true;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        _player = playerObj != null ? playerObj.transform : null;
    }

    void Update()
    {
        if (!_isActive || _player == null)
            return;

        Vector3 direction = _player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();
        transform.position += direction * moveSpeed * Time.deltaTime;
        transform.rotation = Quaternion.LookRotation(direction);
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
        StopAllCoroutines();
        SetMaterialColor(_originalColor);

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
