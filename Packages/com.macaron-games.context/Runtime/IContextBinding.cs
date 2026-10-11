#nullable enable

using System;

namespace Macaron.Context
{
    interface IContextBinding : IDisposable
    {
        void RefreshConnection(ContextBinder binder);

        void Connect();

        void Disconnect();
    }
}
