// Stand-ins for package attributes that are not part of the reference assemblies.
namespace Unity.Burst
{
    [System.AttributeUsage(System.AttributeTargets.All)]
    public sealed class BurstCompileAttribute : System.Attribute { }
}

#if !UNITY_EDITOR
// Platform-only API present in real Unity players but missing from the reference assemblies used here.
// Only device-define passes need it, e.g.
//   dotnet build "-p:DefineConstants=\"UNITY_2021_3_OR_NEWER;UNITY_ANDROID;PLANETRESORT_COMPILECHECK\""
namespace UnityEngine
{
    public static class Handheld { public static void Vibrate() { } }
}
#endif
