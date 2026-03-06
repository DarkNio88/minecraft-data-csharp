using System;

namespace MinecraftData
{
    internal static class Utils
    {
        public static string SafeJoin(params string[] parts)
        {
            return System.IO.Path.Combine(parts);
        }
    }
}
