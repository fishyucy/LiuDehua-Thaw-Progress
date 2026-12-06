using System;
using System.Globalization;
using Microsoft.Win32;

namespace LiuDehuaThaw
{
    /// <summary>
    /// 记录用户已经确认开启的春节，存 HKCU，不产生任何外部文件。
    /// </summary>
    internal static class AppState
    {
        private const string KeyPath = @"Software\LiuDehuaThaw";
        private const string ValueName = "ConfirmedFestival";
        private const string DecimalsName = "Decimals";
        private const string Format = "yyyy-MM-dd";

        public static DateTime? LoadConfirmedFestival()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    if (key == null) return null;

                    string raw = key.GetValue(ValueName) as string;
                    if (string.IsNullOrEmpty(raw)) return null;

                    DateTime value;
                    if (DateTime.TryParseExact(raw, Format, CultureInfo.InvariantCulture,
                                               DateTimeStyles.None, out value))
                    {
                        return value.Date;
                    }
                }
            }
            catch
            {
                // 注册表不可用时退回"未记录"，不影响程序运行
            }
            return null;
        }

        public static void SaveConfirmedFestival(DateTime date)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key != null)
                    {
                        key.SetValue(ValueName, date.ToString(Format, CultureInfo.InvariantCulture),
                                     RegistryValueKind.String);
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>进度显示的小数位数，0–4。</summary>
        public static int LoadDecimals()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    object raw = key == null ? null : key.GetValue(DecimalsName);
                    if (raw is int)
                    {
                        int value = (int)raw;
                        if (value < 0) return 0;
                        if (value > 4) return 4;
                        return value;
                    }
                }
            }
            catch
            {
            }
            return 1;
        }

        public static void SaveDecimals(int value)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key != null)
                    {
                        key.SetValue(DecimalsName, Math.Max(0, Math.Min(4, value)),
                                     RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
            }
        }
    }
}
