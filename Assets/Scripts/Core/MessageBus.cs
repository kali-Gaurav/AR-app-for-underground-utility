using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeospatialTesting
{
    public class MessageBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> action)
        {
            if (!_subscribers.ContainsKey(typeof(T)))
            {
                _subscribers[typeof(T)] = new List<Delegate>();
            }
            _subscribers[typeof(T)].Add(action);
        }

        public static void Unsubscribe<T>(Action<T> action)
        {
            if (_subscribers.ContainsKey(typeof(T)))
            {
                _subscribers[typeof(T)].Remove(action);
            }
        }

        public static void Publish<T>(T message)
        {
            if (_subscribers.ContainsKey(typeof(T)))
            {
                foreach (var subscriber in _subscribers[typeof(T)])
                {
                    (subscriber as Action<T>)?.Invoke(message);
                }
            }
        }
    }
}
