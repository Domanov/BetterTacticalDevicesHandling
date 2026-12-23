using Il2CppInterop.Runtime.InteropTypes;

namespace BetterTacticalDevicesHandling.Client;

// Two wrappers can stand for one game object, and == on interop interfaces compares the wrappers.
internal static class Il2CppIdentity
{
    public static bool Same(IIl2CppObjectBase a, IIl2CppObjectBase b) =>
        a is null || b is null ? a is null && b is null : a.Pointer == b.Pointer;
}
