#nullable enable

namespace Macaron.Context
{
    interface IContextConsumer<T>
        where T : notnull
    {
        void OnNext(T value);

        void OnConnected(T value);

        void OnDisconnected(T value);
    }
}
