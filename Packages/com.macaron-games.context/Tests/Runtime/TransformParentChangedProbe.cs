#nullable enable

using UnityEngine;

namespace Macaron.Context.Tests
{
    public sealed class TransformParentChangedProbe : MonoBehaviour
    {
        public int ChangeCount { get; private set; }

        void OnTransformParentChanged()
        {
            ChangeCount++;
        }
    }
}
