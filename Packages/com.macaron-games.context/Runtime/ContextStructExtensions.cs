#nullable enable

using UnityEngine;

namespace Macaron.Context
{
    public static class ContextStructExtensions
    {
        public static T? Get<T>(this GameObject gameObject)
            where T : struct
        {
            var binding = ContextBinder.Resolve<T>(gameObject);

            return binding.Provider?.Value;
        }
    }
}
