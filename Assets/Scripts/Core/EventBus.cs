using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tunisia.Core
{
    // Marker for anything that can be published on the bus.
    public interface IGameEvent { }

    // A tiny publish and subscribe system so modules never call each other directly.
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : IGameEvent
        {
            var type = typeof(T);
            handlers.TryGetValue(type, out var existing);
            handlers[type] = Delegate.Combine(existing, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : IGameEvent
        {
            var type = typeof(T);
            if (!handlers.TryGetValue(type, out var existing)) return;
            var result = Delegate.Remove(existing, handler);
            if (result == null) handlers.Remove(type);
            else handlers[type] = result;
        }

        public static void Publish<T>(T evt) where T : IGameEvent
        {
            // The delegate is immutable, so unsubscribing inside a handler is safe.
            if (handlers.TryGetValue(typeof(T), out var d)) ((Action<T>)d)(evt);
        }

        public static void Clear() { handlers.Clear(); }

        // Keeps stale handlers from surviving between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { handlers.Clear(); }
    }
}
