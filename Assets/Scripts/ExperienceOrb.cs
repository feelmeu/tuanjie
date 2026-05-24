
using UnityEngine;

public class ExperienceOrb : MonoBehaviour
{
    [Header("Attraction")]
    [SerializeField] float attractRange = 3f;
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] int experienceAmount = 10;

    [Header("Float Animation")]
    [SerializeField] float floatAmplitude = 0.1f;
    [SerializeField] float floatFrequency = 2f;

    Transform _player;
    Vector3 _startPosition;
    float _floatOffset;

    void OnEnable()
    {
        _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        _startPosition = transform.position;
        _floatOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (_player == null)
        {
            FloatAnimation();
            return;
        }

        Vector3 playerPos = _player.position;
        playerPos.y = 0f;
        Vector3 myPos = transform.position;
        myPos.y = 0f;

        float distance = Vector3.Distance(myPos, playerPos);

        if (distance <= attractRange)
        {
            Vector3 direction = playerPos - myPos;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
                direction.Normalize();

            transform.position += direction * moveSpeed * Time.deltaTime;
            transform.position = new Vector3(transform.position.x, _startPosition.y, transform.position.z);

            if (distance < 0.3f)
            {
                PlayerController playerController = _player.GetComponent<PlayerController>();
                if (playerController != null)
                {
                    playerController.GainExperience(experienceAmount);
                }
                if (PoolManager.Instance != null)
                    PoolManager.Instance.ExperienceOrbPool.Return(this);
                else
                    gameObject.SetActive(false);
            }
        }
        else
        {
            FloatAnimation();
        }
    }

    void FloatAnimation()
    {
        float floatY = _startPosition.y + Mathf.Sin(Time.time * floatFrequency + _floatOffset) * floatAmplitude;
        transform.position = new Vector3(_startPosition.x, floatY, _startPosition.z);
    }
}
