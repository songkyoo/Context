#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

using static UnityEngine.Object;

namespace Macaron.Context.Tests
{
    public sealed class ContextExtensionsTests
    {
        [Test]
        public void TryGetValue_WhenProviderExists_ReturnsTrueAndCurrentValue()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");

            try
            {
                var provider = providerObject.AddComponent<StringContextProviderComponent>();

                consumerObject.transform.SetParent(providerObject.transform);

                var found = consumerObject.TryGetValue<string>(out var value);

                Assert.That(found, Is.True);
                Assert.That(value, Is.EqualTo(provider.Value));
            }
            finally
            {
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void TryGetValue_WhenProviderIsMissing_ReturnsFalseAndDefaultValue()
        {
            var consumerObject = new GameObject("Consumer");

            try
            {
                var found = consumerObject.TryGetValue<int>(out var value);

                Assert.That(found, Is.False);
                Assert.That(value, Is.Zero);
            }
            finally
            {
                DestroyImmediate(consumerObject);
            }
        }

        [Test]
        public void GetValueOrNull_WhenProvidersAreMissing_ReturnsNullForValueAndReferenceTypes()
        {
            var consumerObject = new GameObject("Consumer");

            try
            {
                var intValue = consumerObject.GetValueOrNull<int>();
                var stringValue = consumerObject.GetValueOrNull<string>();

                Assert.That(intValue, Is.Null);
                Assert.That(stringValue, Is.Null);
            }
            finally
            {
                DestroyImmediate(consumerObject);
            }
        }

        [Test]
        public void GetValueOrNull_WhenProviderValueIsZero_ReturnsZero()
        {
            var providerObject = new GameObject("Provider");

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();

                provider.Value = 0;

                var value = providerObject.GetValueOrNull<int>();

                Assert.That(value, Is.EqualTo(0));
            }
            finally
            {
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void GetValueOrThrow_WhenProviderIsMissing_ThrowsWithContextTypeAndGameObjectName()
        {
            var consumerObject = new GameObject("Consumer");

            try
            {
                var exception = Assert.Throws<InvalidOperationException>(() => consumerObject.GetValueOrThrow<int>());

                Assert.That(exception!.Message, Does.Contain(typeof(int).FullName));
                Assert.That(exception.Message, Does.Contain(consumerObject.name));
            }
            finally
            {
                DestroyImmediate(consumerObject);
            }
        }

        [Test]
        public void Use_WhenProviderAlreadyExists_InvokesOnConnectedWithCurrentValue()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;
                consumerObject.transform.SetParent(providerObject.transform);

                var connectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(changedValues, Is.Empty);
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenProviderAlreadyExists_ReceivesLaterValueChanges()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;
                consumerObject.transform.SetParent(providerObject.transform);

                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: _ => { }
                );

                provider.Value = 11;

                Assert.That(changedValues, Is.EqualTo(new[] { 11 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenProviderRetainsConnectionWithinHierarchy_IgnoresNestedProviderAfterReparenting()
        {
            var providerObject = new GameObject("Provider");
            var firstBranch = new GameObject("First Branch");
            var nestedProviderObject = new GameObject("Nested Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.RetainConnectionWithinHierarchy = true;
                provider.Value = 10;

                var nestedProvider = nestedProviderObject.AddComponent<IntContextProviderComponent>();
                nestedProvider.Value = 20;

                firstBranch.transform.SetParent(providerObject.transform);
                nestedProviderObject.transform.SetParent(providerObject.transform);
                consumerObject.transform.SetParent(firstBranch.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                consumerObject.transform.SetParent(nestedProviderObject.transform);
                provider.Value = 11;
                nestedProvider.Value = 21;

                Assert.That(consumerObject.GetValueOrThrow<int>(), Is.EqualTo(11));
                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(disconnectedValues, Is.Empty);
                Assert.That(changedValues, Is.EqualTo(new[] { 11 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenRetainedProviderHierarchyIsExited_ConnectsToNewProvider()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.RetainConnectionWithinHierarchy = true;
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 20;

                consumerObject.transform.SetParent(firstProviderObject.transform);

                var changedValues = new List<int>();
                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: _ => { }
                );

                consumerObject.transform.SetParent(secondProviderObject.transform);
                firstProvider.Value = 11;
                secondProvider.Value = 21;

                Assert.That(consumerObject.GetValueOrThrow<int>(), Is.EqualTo(21));
                Assert.That(changedValues, Is.EqualTo(new[] { 20, 21 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenProviderDoesNotRetainConnectionWithinHierarchy_SelectsNestedProvider()
        {
            var providerObject = new GameObject("Provider");
            var nestedProviderObject = new GameObject("Nested Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;

                var nestedProvider = nestedProviderObject.AddComponent<IntContextProviderComponent>();
                nestedProvider.Value = 20;

                nestedProviderObject.transform.SetParent(providerObject.transform);
                consumerObject.transform.SetParent(providerObject.transform);

                var changedValues = new List<int>();
                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: _ => { }
                );

                consumerObject.transform.SetParent(nestedProviderObject.transform);
                provider.Value = 11;
                nestedProvider.Value = 21;

                Assert.That(consumerObject.GetValueOrThrow<int>(), Is.EqualTo(21));
                Assert.That(changedValues, Is.EqualTo(new[] { 20, 21 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenConsumerIsInactive_ConnectsWithLatestValueOnActivation()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;
                consumerObject.SetActive(false);
                consumerObject.transform.SetParent(providerObject.transform);

                var connectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add
                );

                Assert.That(connectedValues, Is.Empty);
                Assert.That(changedValues, Is.Empty);

                provider.Value = 11;

                Assert.That(connectedValues, Is.Empty);
                Assert.That(changedValues, Is.Empty);

                consumerObject.SetActive(true);

                Assert.That(connectedValues, Is.EqualTo(new[] { 11 }));
                Assert.That(changedValues, Is.Empty);
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenInactiveConsumerChangesParent_ConnectsToNewProviderOnActivation()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 20;

                consumerObject.SetActive(false);
                consumerObject.transform.SetParent(firstProviderObject.transform);

                var connectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add
                );

                consumerObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(connectedValues, Is.Empty);
                Assert.That(changedValues, Is.Empty);
                Assert.That(consumerObject.GetValueOrThrow<int>(), Is.EqualTo(20));

                consumerObject.SetActive(true);

                Assert.That(connectedValues, Is.EqualTo(new[] { 20 }));
                Assert.That(changedValues, Is.Empty);
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenConnectedConsumerChangesParentWhileInactive_ReconnectsToNewProvider()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 20;

                consumerObject.transform.SetParent(firstProviderObject.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                consumerObject.SetActive(false);
                consumerObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(disconnectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                consumerObject.SetActive(true);
                firstProvider.Value = 11;
                secondProvider.Value = 21;

                Assert.That(connectedValues, Is.EqualTo(new[] { 10, 20 }));
                Assert.That(disconnectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(changedValues, Is.EqualTo(new[] { 21 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenAncestorChangesParentWithSameComparer_NotifiesValueChanged()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var ancestorObject = new GameObject("Ancestor");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 20;

                ancestorObject.transform.SetParent(firstProviderObject.transform);
                consumerObject.transform.SetParent(ancestorObject.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                ancestorObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(disconnectedValues, Is.Empty);
                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(changedValues, Is.EqualTo(new[] { 20 }));

                firstProvider.Value = 11;
                secondProvider.Value = 21;

                Assert.That(changedValues, Is.EqualTo(new[] { 20, 21 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(ancestorObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenInactiveAncestorChangesParent_RefreshesProviderBeforeActivation()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var ancestorObject = new GameObject("Ancestor");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 20;

                ancestorObject.transform.SetParent(firstProviderObject.transform);
                consumerObject.transform.SetParent(ancestorObject.transform);
                var probe = consumerObject.AddComponent<TransformParentChangedProbe>();

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: _ => { },
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                ancestorObject.SetActive(false);
                var changeCountBeforeReparenting = probe.ChangeCount;
                ancestorObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(probe.ChangeCount, Is.EqualTo(changeCountBeforeReparenting + 1));
                Assert.That(consumerObject.GetValueOrThrow<int>(), Is.EqualTo(20));
                Assert.That(disconnectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                ancestorObject.SetActive(true);

                Assert.That(connectedValues, Is.EqualTo(new[] { 10, 20 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(ancestorObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenProviderChangesWithSameComparerAndEqualValue_KeepsConsumerConnected()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 10;

                Assert.That(secondProvider.Comparer, Is.SameAs(firstProvider.Comparer));

                consumerObject.transform.SetParent(firstProviderObject.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                consumerObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(disconnectedValues, Is.Empty);
                Assert.That(changedValues, Is.Empty);

                firstProvider.Value = 11;
                secondProvider.Value = 11;

                Assert.That(changedValues, Is.EqualTo(new[] { 11 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenProviderChangesWithSameComparerAndDifferentValue_NotifiesValueChanged()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<IntContextProviderComponent>();
                secondProvider.Value = 20;

                Assert.That(secondProvider.Comparer, Is.SameAs(firstProvider.Comparer));

                consumerObject.transform.SetParent(firstProviderObject.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();
                var resolvedValuesDuringChange = new List<int?>();

                subscription = consumerObject.Use<int>(
                    onNext: value =>
                    {
                        changedValues.Add(value);
                        resolvedValuesDuringChange.Add(consumerObject.GetValueOrThrow<int>());
                    },
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                consumerObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(disconnectedValues, Is.Empty);
                Assert.That(changedValues, Is.EqualTo(new[] { 20 }));

                firstProvider.Value = 11;
                secondProvider.Value = 21;

                Assert.That(changedValues, Is.EqualTo(new[] { 20, 21 }));
                Assert.That(resolvedValuesDuringChange, Is.EqualTo(new int?[] { 20, 21 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenProviderChangesWithSameCustomComparerAndEqualValue_KeepsConsumerConnected()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<ModuloTenIntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<ModuloTenIntContextProviderComponent>();
                secondProvider.Value = 20;

                Assert.That(secondProvider.Comparer, Is.SameAs(firstProvider.Comparer));

                consumerObject.transform.SetParent(firstProviderObject.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                consumerObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(disconnectedValues, Is.Empty);
                Assert.That(changedValues, Is.Empty);

                firstProvider.Value = 11;
                secondProvider.Value = 21;

                Assert.That(changedValues, Is.EqualTo(new[] { 21 }));
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenProviderChangesWithDifferentComparer_ResetsConnection()
        {
            var firstProviderObject = new GameObject("First Provider");
            var secondProviderObject = new GameObject("Second Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? subscription = null;

            try
            {
                var firstProvider = firstProviderObject.AddComponent<IntContextProviderComponent>();
                firstProvider.Value = 10;

                var secondProvider = secondProviderObject.AddComponent<ModuloTenIntContextProviderComponent>();
                secondProvider.Value = 20;

                Assert.That(secondProvider.Comparer, Is.Not.SameAs(firstProvider.Comparer));

                consumerObject.transform.SetParent(firstProviderObject.transform);

                var connectedValues = new List<int>();
                var disconnectedValues = new List<int>();
                var changedValues = new List<int>();

                subscription = consumerObject.Use<int>(
                    onNext: changedValues.Add,
                    onConnected: connectedValues.Add,
                    onDisconnected: disconnectedValues.Add
                );

                Assert.That(connectedValues, Is.EqualTo(new[] { 10 }));

                consumerObject.transform.SetParent(secondProviderObject.transform);

                Assert.That(connectedValues, Is.EqualTo(new[] { 10, 20 }));
                Assert.That(disconnectedValues, Is.EqualTo(new[] { 10 }));
                Assert.That(changedValues, Is.Empty);
            }
            finally
            {
                subscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(firstProviderObject);
                DestroyImmediate(secondProviderObject);
            }
        }

        [Test]
        public void Use_WhenOnConnectedAddsOtherBindings_ConnectsAllExistingBindings()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            var addedSubscriptions = new List<IDisposable>();
            IDisposable? intSubscription = null;
            IDisposable? stringSubscription = null;

            try
            {
                var intProvider = providerObject.AddComponent<IntContextProviderComponent>();
                intProvider.Value = 10;
                providerObject.AddComponent<StringContextProviderComponent>();

                consumerObject.SetActive(false);
                consumerObject.transform.SetParent(providerObject.transform);

                var connectedTypes = new List<Type>();

                intSubscription = consumerObject.Use<int>(
                    onNext: _ => { },
                    onConnected: _ =>
                    {
                        connectedTypes.Add(typeof(int));
                        addedSubscriptions.Add(consumerObject.Use<bool>(_ => { }));
                    }
                );
                stringSubscription = consumerObject.Use<string>(
                    onNext: _ => { },
                    onConnected: _ =>
                    {
                        connectedTypes.Add(typeof(string));
                        addedSubscriptions.Add(consumerObject.Use<float>(_ => { }));
                    }
                );

                Assert.That(connectedTypes, Is.Empty);

                consumerObject.SetActive(true);

                Assert.That(connectedTypes, Is.EquivalentTo(new[] { typeof(int), typeof(string) }));
                Assert.That(addedSubscriptions, Has.Count.EqualTo(2));
            }
            finally
            {
                foreach (var subscription in addedSubscriptions)
                {
                    subscription.Dispose();
                }

                intSubscription?.Dispose();
                stringSubscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenOnDisableAddsAnotherBinding_DestroyCompletes()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? intSubscription = null;
            IDisposable? stringSubscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;
                providerObject.AddComponent<StringContextProviderComponent>();
                consumerObject.transform.SetParent(providerObject.transform);

                var disconnectCount = 0;
                var stringConnectionCount = 0;

                intSubscription = consumerObject.Use<int>(
                    onNext: _ => { },
                    onDisconnected: _ =>
                    {
                        disconnectCount++;
                        stringSubscription = consumerObject.Use<string>(
                            onNext: _ => { },
                            onConnected: _ => stringConnectionCount++
                        );
                    }
                );

                DestroyImmediate(consumerObject);

                Assert.That(disconnectCount, Is.EqualTo(1));
                Assert.That(stringSubscription, Is.Not.Null);
                Assert.That(stringConnectionCount, Is.Zero);
            }
            finally
            {
                intSubscription?.Dispose();
                stringSubscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenOnConnectedAddsBindingForAnotherType_ConnectsItOnceWithCurrentValue()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? intSubscription = null;
            IDisposable? stringSubscription = null;

            try
            {
                var intProvider = providerObject.AddComponent<IntContextProviderComponent>();
                intProvider.Value = 10;
                providerObject.AddComponent<StringContextProviderComponent>();
                consumerObject.SetActive(false);
                consumerObject.transform.SetParent(providerObject.transform);

                var connectedInts = new List<int>();
                var connectedStrings = new List<string>();

                intSubscription = consumerObject.Use<int>(
                    onNext: _ => { },
                    onConnected: value =>
                    {
                        connectedInts.Add(value);
                        stringSubscription = consumerObject.Use<string>(
                            onNext: _ => { },
                            onConnected: connectedStrings.Add
                        );
                    }
                );

                Assert.That(connectedInts, Is.Empty);
                Assert.That(connectedStrings, Is.Empty);

                consumerObject.SetActive(true);

                Assert.That(connectedInts, Is.EqualTo(new[] { 10 }));
                Assert.That(connectedStrings, Is.EqualTo(new[] { "ready" }));
            }
            finally
            {
                intSubscription?.Dispose();
                stringSubscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenValueChangedCallbackAddsSubscriber_NewSubscriberReceivesOnlyInitialValue()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? firstSubscription = null;
            IDisposable? addedSubscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;
                consumerObject.transform.SetParent(providerObject.transform);

                var connectedValues = new List<int>();
                var changedValues = new List<int>();

                firstSubscription = consumerObject.Use<int>(
                    onNext: _ =>
                    {
                        addedSubscription ??= consumerObject.Use<int>(
                            onNext: changedValues.Add,
                            onConnected: connectedValues.Add
                        );
                    },
                    onConnected: _ => { }
                );

                provider.Value = 11;

                Assert.That(connectedValues, Is.EqualTo(new[] { 11 }));
                Assert.That(changedValues, Is.Empty);

                provider.Value = 12;

                Assert.That(changedValues, Is.EqualTo(new[] { 12 }));
            }
            finally
            {
                firstSubscription?.Dispose();
                addedSubscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }

        [Test]
        public void Use_WhenValueChangedCallbackUnsubscribesPendingConsumer_SkipsIt()
        {
            var providerObject = new GameObject("Provider");
            var consumerObject = new GameObject("Consumer");
            IDisposable? firstSubscription = null;
            IDisposable? pendingSubscription = null;

            try
            {
                var provider = providerObject.AddComponent<IntContextProviderComponent>();
                provider.Value = 10;
                consumerObject.transform.SetParent(providerObject.transform);

                var firstValues = new List<int>();
                var pendingValues = new List<int>();

                firstSubscription = consumerObject.Use<int>(
                    onNext: value =>
                    {
                        firstValues.Add(value);
                        pendingSubscription?.Dispose();
                        firstSubscription?.Dispose();
                    },
                    onConnected: _ => { }
                );
                pendingSubscription = consumerObject.Use<int>(
                    onNext: pendingValues.Add,
                    onConnected: _ => { }
                );

                provider.Value = 11;
                provider.Value = 12;

                Assert.That(firstValues, Is.EqualTo(new[] { 11 }));
                Assert.That(pendingValues, Is.Empty);
            }
            finally
            {
                firstSubscription?.Dispose();
                pendingSubscription?.Dispose();
                DestroyImmediate(consumerObject);
                DestroyImmediate(providerObject);
            }
        }
    }
}
