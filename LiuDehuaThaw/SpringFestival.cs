using System;
using System.Globalization;

namespace LiuDehuaThaw
{
    /// <summary>
    /// 春节（农历正月初一）日期与解冻进度计算。
    /// 使用 .NET 内置的 ChineseLunisolarCalendar，无需外部农历库或日期表。
    /// </summary>
    internal static class SpringFestival
    {
        private static readonly ChineseLunisolarCalendar Cal = new ChineseLunisolarCalendar();

        private static readonly string[] Gan =
            { "甲", "乙", "丙", "丁", "戊", "己", "庚", "辛", "壬", "癸" };

        private static readonly string[] Zhi =
            { "子", "丑", "寅", "卯", "辰", "巳", "午", "未", "申", "酉", "戌", "亥" };

        /// <summary>取指定农历年的正月初一。</summary>
        public static DateTime Of(int lunarYear)
        {
            return Cal.ToDateTime(lunarYear, 1, 1, 0, 0, 0, 0);
        }

        /// <summary>
        /// 找到夹住 now 的两个春节：上一个已过、下一个未到。
        /// </summary>
        public static void GetBounds(DateTime now,
                                     out DateTime last,
                                     out DateTime next,
                                     out int lastYear,
                                     out int nextYear)
        {
            int y;
            try
            {
                y = Cal.GetYear(now);
            }
            catch
            {
                // 超出农历支持范围时退回公历年近似
                y = now.Year;
                last = new DateTime(y, 2, 1);
                next = new DateTime(y + 1, 2, 1);
                lastYear = y;
                nextYear = y + 1;
                return;
            }

            DateTime sf;
            try
            {
                sf = Of(y);
            }
            catch
            {
                sf = new DateTime(y, 2, 1);
            }

            if (now < sf)
            {
                // 还没到本年春节，仍处在上一轮周期里
                last = SafeOf(y - 1, new DateTime(y - 1, 2, 1));
                next = sf;
                lastYear = y - 1;
                nextYear = y;
            }
            else
            {
                last = sf;
                next = SafeOf(y + 1, new DateTime(y + 1, 2, 1));
                lastYear = y;
                nextYear = y + 1;
            }
        }

        private static DateTime SafeOf(int lunarYear, DateTime fallback)
        {
            try { return Of(lunarYear); }
            catch { return fallback; }
        }

        /// <summary>
        /// 线性解冻进度 0..1：从上一个春节到下一个春节之间已走过的比例。
        /// </summary>
        public static double Progress(DateTime now,
                                      out DateTime last,
                                      out DateTime next,
                                      out int nextYear)
        {
            int lastYear;
            GetBounds(now, out last, out next, out lastYear, out nextYear);

            double total = (next - last).TotalSeconds;
            if (total <= 0) return 0.0;

            double done = (now - last).TotalSeconds;
            double p = done / total;
            if (p < 0) return 0;
            if (p > 1) return 1;
            return p;
        }

        /// <summary>最近一个已经到来的春节（可能就在今天）。</summary>
        public static DateTime RecentOnOrBefore(DateTime now)
        {
            DateTime last, next;
            int lastYear, nextYear;
            GetBounds(now, out last, out next, out lastYear, out nextYear);
            return last;
        }

        /// <summary>农历年的干支纪年，例如 2026 → 丙午。</summary>
        public static string GanZhi(int lunarYear)
        {
            int g = ((lunarYear - 4) % 10 + 10) % 10;
            int z = ((lunarYear - 4) % 12 + 12) % 12;
            return Gan[g] + Zhi[z];
        }
    }
}
