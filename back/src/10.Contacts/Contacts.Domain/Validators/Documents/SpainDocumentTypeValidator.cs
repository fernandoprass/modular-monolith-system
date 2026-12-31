namespace Contacts.Domain.Validators.Documents;

internal static class SpainDocumentTypeValidator
{
   private const string DniLetters = "TRWAGMYFPDXBNJZSQVHLCKE";
   private const string CifLetters = "JABCDEFGHI";
   private const string CifPrefixes = "ABCDEFGHJKLMNPQRSUVW";

   public static bool IsDni(string? rawValue)
   {
      var value = Normalize(rawValue);
      if (value.Length != 9)
         return false;

      for (int i = 0; i < 8; i++)
      {
         if (!char.IsAsciiDigit(value[i]))
            return false;
      }

      if (!char.IsAsciiLetterUpper(value[8]))
         return false;

      int number = int.Parse(value.AsSpan(0, 8));
      char expectedLetter = DniLetters[number % 23];

      return value[8] == expectedLetter;
   }

   public static bool IsNie(string? rawValue)
   {
      var value = Normalize(rawValue);
      if (value.Length != 9)
         return false;

      char prefixDigit = value[0] switch
      {
         'X' => '0',
         'Y' => '1',
         'Z' => '2',
         _ => '\0'
      };

      if (prefixDigit == '\0')
         return false;

      for (int i = 1; i < 8; i++)
      {
         if (!char.IsAsciiDigit(value[i]))
            return false;
      }

      if (!char.IsAsciiLetterUpper(value[8]))
         return false;

      int number = int.Parse($"{prefixDigit}{value.AsSpan(1, 7)}");
      char expectedLetter = DniLetters[number % 23];

      return value[8] == expectedLetter;
   }

   public static bool IsCif(string? rawValue)
   {
      var value = Normalize(rawValue);
      if (value.Length != 9)
         return false;

      char prefix = value[0];
      if (!CifPrefixes.Contains(prefix))
         return false;

      for (int i = 1; i < 8; i++)
      {
         if (!char.IsAsciiDigit(value[i]))
            return false;
      }

      int evenSum = 0;
      int oddSum = 0;

      for (int i = 1; i <= 7; i++)
      {
         int digit = value[i] - '0';
         if (i % 2 == 0)
         {
            evenSum += digit;
         }
         else
         {
            int doubled = digit * 2;
            oddSum += (doubled / 10) + (doubled % 10);
         }
      }

      int total = evenSum + oddSum;
      int unitDigit = total % 10;
      int controlDigit = unitDigit == 0 ? 0 : 10 - unitDigit;
      char expectedDigitChar = (char)('0' + controlDigit);
      char expectedLetter = CifLetters[controlDigit];
      char actualControl = value[8];

      // Prefixes that strictly require a letter control character
      if (prefix is 'K' or 'P' or 'Q' or 'S' or 'N' or 'W')
         return actualControl == expectedLetter;

      // Prefixes that strictly require a numeric control character
      if (prefix is 'A' or 'B' or 'E' or 'H')
         return actualControl == expectedDigitChar;

      // Remaining valid prefixes accept either the digit or the corresponding letter
      return actualControl == expectedDigitChar || actualControl == expectedLetter;
   }

   private static string Normalize(string? rawValue)
   {
      if (string.IsNullOrWhiteSpace(rawValue))
         return string.Empty;

      Span<char> buffer = stackalloc char[16];
      int count = 0;

      foreach (char c in rawValue)
      {
         if (c is '-' or ' ' or '.')
            continue;

         if (!char.IsAsciiLetterOrDigit(c) || count >= buffer.Length)
            return string.Empty;

         buffer[count++] = char.ToUpperInvariant(c);
      }

      return new string(buffer[..count]);
   }
}
