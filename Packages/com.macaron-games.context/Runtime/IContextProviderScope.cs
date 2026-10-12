#nullable enable

namespace Macaron.Context
{
    public interface IContextProviderScope
    {
        bool RetainConnectionWithinHierarchy { get; }
    }
}
