#nullable enable

using System.Collections.Generic;

namespace Macaron.Context
{
    static class Utility
    {
        public static bool TrySet<T>(ref T target, T value)
        {
            if (EqualityComparer<T>.Default.Equals(target, value))
            {
                return false;
            }

            target = value;

            return true;
        }
    }
}
