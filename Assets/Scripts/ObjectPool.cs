using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic object pool backed by a Queue. Grows when empty.
/// </summary>
public class ObjectPool<T> where T : Component
{
    readonly Queue<T> _available = new Queue<T>();
    readonly T _prefab;
    readonly Transform _container;

    public ObjectPool(T prefab, Transform container, int initialCapacity)
    {
        _prefab = prefab;
        _container = container;

        for (int i = 0; i < initialCapacity; i++)
            Return(CreateInstance());
    }

    T CreateInstance()
    {
        T instance = Object.Instantiate(_prefab, _container);
        instance.gameObject.SetActive(false);
        return instance;
    }

    public T Get()
    {
        T item = _available.Count > 0 ? _available.Dequeue() : CreateInstance();
        item.gameObject.SetActive(true);
        return item;
    }

    public void Return(T item)
    {
        if (item == null)
            return;

        item.gameObject.SetActive(false);
        item.transform.SetParent(_container, false);
        _available.Enqueue(item);
    }

    public int AvailableCount => _available.Count;
}
