#nullable enable

using NUnit.Framework;
using UnityEngine;

namespace Macaron.Context.Tests
{
    public sealed class UnityTransformCallbacksTests
    {
        [Test]
        public void OnTransformParentChanged_IsInvokedWhileGameObjectIsInactive()
        {
            var firstParent = new GameObject("First Parent");
            var secondParent = new GameObject("Second Parent");
            var child = new GameObject("Child");

            try
            {
                child.SetActive(false);
                var probe = child.AddComponent<TransformParentChangedProbe>();
                child.transform.SetParent(firstParent.transform);
                var changeCountBeforeReparenting = probe.ChangeCount;

                child.transform.SetParent(secondParent.transform);

                Assert.That(probe.ChangeCount, Is.EqualTo(changeCountBeforeReparenting + 1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(child);
                UnityEngine.Object.DestroyImmediate(firstParent);
                UnityEngine.Object.DestroyImmediate(secondParent);
            }
        }
    }
}
