namespace GoldenShop.Common.Extensions
{
    public static class StringExtensions
    {
        public static bool HasValue(this string s) => !string.IsNullOrEmpty(s);
    }
}
