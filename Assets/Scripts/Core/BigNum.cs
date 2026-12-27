using System;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Core
{
    /// <summary>
    /// Formats large incremental numbers cleanly (0..999, 1.25K, 45.8K, 1.40M, 2.50B, 1.10T).
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class BigNum
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx" };

        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return "0";

            bool neg = value < 0;
            double abs = Math.Abs(value);
            string prefix = neg ? "-" : "";

            if (abs < 1000.0)
                return prefix + Math.Round(abs).ToString("0");

            int tier = 0;
            while (abs >= 1000.0 && tier < Suffixes.Length - 1)
            {
                abs /= 1000.0;
                tier++;
            }

            if (abs >= 100.0)
                return $"{prefix}{abs:0.#}{Suffixes[tier]}";
            if (abs >= 10.0)
                return $"{prefix}{abs:0.##}{Suffixes[tier]}";
            return $"{prefix}{abs:0.##}{Suffixes[tier]}";
        }
    }
}
