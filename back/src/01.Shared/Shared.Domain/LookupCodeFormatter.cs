using Shared.Domain.Enums;

namespace Shared.Domain;

internal static class LookupCodeFormatter
{
   public static string Format(string code, LookupCodeFormat codeFormat, bool padCodeWithZeros, int? paddingWidth)
   {
      var trimmed = code.Trim();
      if (codeFormat != LookupCodeFormat.Numeric || !padCodeWithZeros || paddingWidth is not > 0
         || trimmed.Length == 0 || !trimmed.All(char.IsAsciiDigit))
         return trimmed;

      return trimmed.PadLeft(paddingWidth.Value, '0');
   }
}
