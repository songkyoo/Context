#nullable enable

using UnityEngine;

namespace Macaron.Context
{
    public static class ContextStructExtensions
    {
        public static T? GetOrNull<T>(this GameObject gameObject)
            where T : struct
        {
            return gameObject.TryGet<T>(out var value) ? value : null;
        }
    }
}
