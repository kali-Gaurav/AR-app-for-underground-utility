using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeospatialTesting.Core.DI
{
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            if (!_services.ContainsKey(typeof(T)))
            {
                _services.Add(typeof(T), service);
                Debug.Log($"ServiceLocator: Registered service of type {typeof(T).Name}");
            }
            else
            {
                Debug.LogWarning($"ServiceLocator: Attempted to register service of type {typeof(T).Name} which is already registered.");
            }
        }

        public static T Resolve<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out object service))
            {
                return service as T;
            }
            Debug.LogError($"ServiceLocator: No service of type {typeof(T).Name} registered.");
            return null;
        }

        public static void Clear()
        {
            _services.Clear();
            Debug.Log("ServiceLocator: All services cleared.");
        }
        
        // Optional: Unregister a specific service
        public static void Unregister<T>() where T : class
        {
            if (_services.ContainsKey(typeof(T)))
            {
                _services.Remove(typeof(T));
                Debug.Log($"ServiceLocator: Unregistered service of type {typeof(T).Name}");
            }
        }
    }
}
