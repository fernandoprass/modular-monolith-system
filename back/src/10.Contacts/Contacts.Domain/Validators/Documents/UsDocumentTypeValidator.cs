namespace Contacts.Domain.Validators.Documents;

internal static class UsDocumentTypeValidator
{
   public static bool IsSsn(string? rawValue)
   {
      if (!TryExtractDigits(rawValue, 9, out var digits))
         return false;

      int area = int.Parse(digits[..3]);
      int group = int.Parse(digits[3..5]);
      int serial = int.Parse(digits[5..9]);

      if (area is 0 or 666 || area >= 900)
         return false;

      if (group == 0 || serial == 0)
         return false;

      return true;
   }

   public static bool IsEin(string? rawValue)
   {
      if (!TryExtractDigits(rawValue, 9, out var digits))
         return false;

      return !AllZeros(digits);
   }

   public static bool IsItin(string? rawValue)
   {
      if (!TryExtractDigits(rawValue, 9, out var digits))
         return false;

      if (digits[0] != '9')
         return false;

      int middlePair = int.Parse(digits[3..5]);
      return middlePair is (>= 50 and <= 65)
          or (>= 70 and <= 88)
          or (>= 90 and <= 92)
          or (>= 94 and <= 99);
   }

   private static bool TryExtractDigits(string? rawValue, int expectedLength, out string digits)
   {
      digits = string.Empty;
      if (string.IsNullOrWhiteSpace(rawValue))
         return false;

      Span<char> buffer = stackalloc char[16];
      if (expectedLength > buffer.Length)
         return false;

      int count = 0;
      foreach (char c in rawValue)
      {
         if (char.IsAsciiDigit(c))
         {
            if (count >= expectedLength)
               return false;

            buffer[count++] = c;
         }
         else if (c is not ('-' or ' '))
         {
            return false;
         }
      }

      if (count != expectedLength)
         return false;

      digits = new string(buffer[..count]);
      return true;
   }

   private static bool AllZeros(string digits) =>
       digits.All(c => c == '0');
}
