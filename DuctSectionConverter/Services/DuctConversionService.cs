using System;
using System.Collections.Generic;
using System.Linq;
using DuctSectionConverter.Models;

namespace DuctSectionConverter.Services
{
    public static class DuctConversionService
    {
        public static readonly int[] DefaultSizes =
            { 120, 160, 200, 250, 320, 400, 500, 630, 800, 1000, 1200, 1250, 1600, 2000, 2250, 2500 };

        /// <summary>一边从标准尺寸池取，另一边 = 面积/已知边，50mm 取整，排除宽高比 > 7，面积偏差 ≤ 10%</summary>
        public static List<ConversionResult> FindConversions(int originalWidth, int originalHeight, int[] sizePool)
        {
            double originalArea = (double)originalWidth * originalHeight;
            var seen = new HashSet<(int w, int h)>();
            var results = new List<ConversionResult>();

            foreach (int std in sizePool)
            {
                TryAdd(std, originalArea, originalWidth, originalHeight, seen, results, asWidth: true, sizePool);
                TryAdd(std, originalArea, originalWidth, originalHeight, seen, results, asWidth: false, sizePool);
            }

            results.Sort((a, b) =>
            {
                int wc = b.Width.CompareTo(a.Width);
                return wc != 0 ? wc : b.Height.CompareTo(a.Height);
            });

            return results;
        }

        private static void TryAdd(int std, double area, int origW, int origH,
            HashSet<(int w, int h)> seen, List<ConversionResult> results, bool asWidth, int[] sizePool)
        {
            double ideal = area / std;
            int other = SnapToSize(ideal, sizePool);
            if (other <= 0) return;

            int w = asWidth ? std : other;
            int h = asWidth ? other : std;

            if (w == origW && h == origH) return;
            if (seen.Contains((w, h))) return;

            double ratio = w > h ? (double)w / h : (double)h / w;
            if (ratio > 7) return;

            double newArea = (double)w * h;
            double diff = newArea - area;
            double diffPercent = Math.Abs(diff / area) * 100;
            if (diffPercent > 10) return;

            seen.Add((w, h));
            results.Add(new ConversionResult
            {
                Width = w,
                Height = h,
                Area = newArea,
                Diff = diff,
                DiffPercent = (diff / area) * 100
            });
        }

        /// <summary>取整：优先吸附到标准尺寸（25mm 范围内），否则 50mm 取整</summary>
        private static int SnapToSize(double ideal, int[] pool)
        {
            int nearestStd = FindNearest(pool, ideal);
            if (Math.Abs(nearestStd - ideal) <= 25)
                return nearestStd;

            return (int)(Math.Round(ideal / 50.0, MidpointRounding.AwayFromZero) * 50);
        }

        private static int FindNearest(int[] pool, double target)
        {
            int best = pool[0];
            double bestDiff = Math.Abs(best - target);
            for (int i = 1; i < pool.Length; i++)
            {
                double diff = Math.Abs(pool[i] - target);
                if (diff < bestDiff) { bestDiff = diff; best = pool[i]; }
            }
            return best;
        }

        /// <summary>给定一边，按面积反算另一边（整数取整），用于二次编辑</summary>
        public static int CalcOtherSide(double originalArea, int knownSide)
        {
            if (knownSide <= 0) return 0;
            return (int)Math.Round(originalArea / knownSide, MidpointRounding.AwayFromZero);
        }
    }
}
