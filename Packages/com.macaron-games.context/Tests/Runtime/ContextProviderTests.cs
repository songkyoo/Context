#nullable enable

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Macaron.Context.Tests
{
    public sealed class ContextProviderTests
    {
        [Test]
        public void Constructor_ExposesTheComparerUsedForValueEquality()
        {
            var comparer = EqualityComparer<int>.Default;
            var provider = new ContextProvider<int>(0, comparer);

            Assert.That(provider.Comparer, Is.SameAs(comparer));
        }

        [Test]
        public void Value_SetDuringNotification_ThrowsBeforeChangingValue()
        {
            var provider = new ContextProvider<int>(0);

            provider.ValueChanged += ChangeValueAgain;

            Assert.Throws<InvalidOperationException>(() => provider.Value = 1);
            Assert.That(provider.Value, Is.EqualTo(1));

            provider.ValueChanged -= ChangeValueAgain;
            provider.Value = 3;

            Assert.That(provider.Value, Is.EqualTo(3));

            #region Local Functions
            void ChangeValueAgain(int _)
            {
                provider.Value = 2;
            }
            #endregion
        }

        [Test]
        public void Value_SetToSameValueDuringNotification_Throws()
        {
            var provider = new ContextProvider<int>(0);

            provider.ValueChanged += SetSameValue;

            Assert.Throws<InvalidOperationException>(() => provider.Value = 1);
            Assert.That(provider.Value, Is.EqualTo(1));

            #region Local Functions
            void SetSameValue(int value)
            {
                provider.Value = value;
            }
            #endregion
        }
    }
}
