using UnityEngine;
using System.Collections.Generic;

public class DamageNumberManager : MonoBehaviour
{
    public static DamageNumberManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] GameObject damageNumberPrefab;
    [SerializeField] int poolSize = 30;

    Queue<DamageNumber> _pool = new Queue<DamageNumber>();

    void Awake()
    {
        // 单例初始化
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        // 预生成对象池
        for (int i = 0; i < poolSize; i++)
        {
            CreatePooledInstance();
        }
    }

    DamageNumber CreatePooledInstance()
    {
        GameObject obj = Instantiate(damageNumberPrefab, transform);
        DamageNumber dn = obj.GetComponent<DamageNumber>();
        dn.SetActive(false);
        _pool.Enqueue(dn);
        return dn;
    }

    public void ShowDamage(Vector3 worldPos, int damage, Color color)
    {
        DamageNumber instance = null;
        
        // 从池中获取实例
        if (_pool.Count > 0)
        {
            instance = _pool.Dequeue();
        }
        else
        {
            // 池为空，创建新实例
            instance = CreatePooledInstance();
        }
        
        // 显示伤害数字
        instance.SetActive(true);
        instance.Show(worldPos, damage, color);
    }

    public void ReturnToPool(DamageNumber dn)
    {
        dn.SetActive(false);
        _pool.Enqueue(dn);
    }
}