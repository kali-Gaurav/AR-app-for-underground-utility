using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeospatialTesting
{
    public class MessageBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();
        private static readonly object _lock = new object();

        public static void Subscribe<T>(Action<T> action)
        {
            lock (_lock)
            {
                if (!_subscribers.ContainsKey(typeof(T)))
                {
                    _subscribers[typeof(T)] = new List<Delegate>();
                }
                _subscribers[typeof(T)].Add(action);
            }
        }

        public static void Unsubscribe<T>(Action<T> action)
        {
            lock (_lock)
            {
                if (_subscribers.ContainsKey(typeof(T)))
                {
                    _subscribers[typeof(T)].Remove(action);
                }
            }
        }

        public static void Publish<T>(T message)
        {
            List<Delegate> subscriberList;
            lock (_lock)
            {
                if (!_subscribers.ContainsKey(typeof(T)))
                {
                    return;
                }
                subscriberList = new List<Delegate>(_subscribers[typeof(T)]);
            }

            foreach (var subscriber in subscriberList)
            {
                try
                {
                    (subscriber as Action<T>)?.Invoke(message);
                }
                catch (Exception e)
                {
                    Debug.LogError($"Error in MessageBus subscriber: {e}");
                }
            }
        }
    }
}
