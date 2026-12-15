using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Pooling
{
    /// <summary>Simple stack pool. Instantiates only when empty; released items go back under the pool root, inactive.</summary>
    public sealed class ComponentPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _root;
        private readonly Stack<T> _free = new();

        public ComponentPool(T prefab, Transform root, int prewarm)
        {
            _prefab = prefab;
            _root = root;
            for (int i = 0; i < prewarm; i++)
            {
                Release(Create());
            }
        }

        public T Get(Transform parent)
        {
            T item = _free.Count > 0 ? _free.Pop() : Create();
            item.transform.SetParent(parent, false);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            item.transform.SetParent(_root, false);
            _free.Push(item);
        }

        private T Create() => Object.Instantiate(_prefab, _root);
    }
}
