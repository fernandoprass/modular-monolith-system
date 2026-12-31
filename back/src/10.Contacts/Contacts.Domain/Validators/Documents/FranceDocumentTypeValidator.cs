namespace Contacts.Domain.Validators.Documents;

internal static class FranceDocumentTypeValidator
{
   public static bool IsNir(string? rawValue)
   {
      var value = Normalize(rawValue, allowCorsicaLetters: true);
      if (value.Length != 15)
         return false;

      // First character must be 1 (male) or 2 (female)
      if (value[0] is not ('1' or '2'))
         return false;

      // Last 2 characters must be the numeric check key
      if (!char.IsAsciiDigit(value[13]) || !char.IsAsciiDigit(value[14]))
         return false;

      // Replace Corsica department codes (2A -> 19, 2B -> 18) for modulo 97 calculation
      var basePart = value.Substring(0, 13);
      if (basePart[5] == '2' && basePart[6] is 'A' or 'B')
      {
         var replacement = basePart[6] == 'A' ? "19" : "18";
         basePart = string.Concat(basePart.AsSpan(0, 5), replacement, basePart.AsSpan(7));
      }

      if (!long.TryParse(basePart, out long number))
         return false;

      int expectedKey = (int)(97 - (number % 97));
      int actualKey = int.Parse(value.AsSpan(13, 2));

      return actualKey == expectedKey;
   }

   public static bool IsSiren(string? rawValue)
   {
      var value = Normalize(rawValue, allowCorsicaLetters: false);
      if (value.Length != 9)
         return false;

      return PassesLuhn(value);
   }

   public static bool IsSiret(string? rawValue)
   {
      var value = Normalize(rawValue, allowCorsicaLetters: false);
      if (value.Length != 14)
         return false;

      return PassesLuhn(value.AsSpan(0, 9)) && PassesLuhn(value);
   }

   private static bool PassesLuhn(ReadOnlySpan<char> digits)
   {
      if (!digits.ContainsAnyExcept('0'))
         return false;

      int sum = 0;
      bool doubleDigit = false;

      for (int i = digits.Length - 1; i >= 0; i--)
      {
         if (!char.IsAsciiDigit(digits[i]))
            return false;

         int digit = digits[i] - '0';
         if (doubleDigit)
         {
            digit *= 2;
            if (digit > 9)
               digit -= 9;
         }

         sum += digit;
         doubleDigit = !doubleDigit;
      }

      return sum % 10 == 0;
   }

   private static string Normalize(string? rawValue, bool allowCorsicaLetters)
   {
      if (string.IsNullOrWhiteSpace(rawValue))
         return string.Empty;

      Span<char> buffer = stackalloc char[20];
      int count = 0;

      foreach (char c in rawValue)
      {
         if (c is ' ' or '-' or '.')
            continue;

         bool isValidChar = char.IsAsciiDigit(c)
             || (allowCorsicaLetters && char.ToUpperInvariant(c) is 'A' or 'B');

         if (!isValidChar || count >= buffer.Length)
            return string.Empty;

         buffer[count++] = char.ToUpperInvariant(c);
      }

      return new string(buffer[..count]);
   }
}
