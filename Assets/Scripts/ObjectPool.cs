// 引入泛型集合命名空间，用于使用 Queue<T>
using System.Collections.Generic;
// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 基于队列实现的泛型对象池类，用于高效管理可复用对象
/// 当池为空时自动增长，避免频繁创建和销毁对象
/// </summary>
/// <typeparam name="T">池中的对象类型，必须继承自 Component</typeparam>
public class ObjectPool<T> where T : Component
{
    // 存储可用对象的队列，使用 Queue 实现 O(1) 的入队和出队操作
    readonly Queue<T> _available = new Queue<T>();
    // 用于创建新实例的预制体模板
    readonly T _prefab;
    // 用于存放池对象的父容器，保持场景层级整洁
    readonly Transform _container;

    /// <summary>
    /// 对象池构造函数
    /// </summary>
    /// <param name="prefab">要池化的对象预制体</param>
    /// <param name="container">池对象的父容器 Transform</param>
    /// <param name="initialCapacity">初始容量，预创建的对象数量</param>
    public ObjectPool(T prefab, Transform container, int initialCapacity)
    {
        // 保存预制体引用
        _prefab = prefab;
        // 保存容器引用
        _container = container;

        // 预创建指定数量的对象并加入池中
        for (int i = 0; i < initialCapacity; i++)
            Return(CreateInstance());
    }

    /// <summary>
    /// 创建一个新的对象实例
    /// </summary>
    /// <returns>创建的对象实例</returns>
    T CreateInstance()
    {
        // 在容器下实例化预制体
        T instance = Object.Instantiate(_prefab, _container);
        // 初始时禁用对象，等待被获取使用
        instance.gameObject.SetActive(false);
        // 返回创建的实例
        return instance;
    }

    /// <summary>
    /// 从池中获取一个可用对象
    /// </summary>
    /// <returns>可用的对象实例（已激活）</returns>
    public T Get()
    {
        // 如果池中有可用对象则出队，否则创建新实例
        T item = _available.Count > 0 ? _available.Dequeue() : CreateInstance();
        // 激活对象使其可用
        item.gameObject.SetActive(true);
        // 返回获取的对象
        return item;
    }

    /// <summary>
    /// 将对象归还到池中
    /// </summary>
    /// <param name="item">要归还的对象</param>
    public void Return(T item)
    {
        // 空检查，防止空引用异常
        if (item == null)
            return;

        // 禁用对象，使其进入休眠状态
        item.gameObject.SetActive(false);
        // 将对象移回容器下，保持场景层级整洁
        item.transform.SetParent(_container, false);
        // 将对象入队，等待下次获取
        _available.Enqueue(item);
    }

    /// <summary>
    /// 获取池中当前可用对象的数量
    /// </summary>
    public int AvailableCount => _available.Count;
}