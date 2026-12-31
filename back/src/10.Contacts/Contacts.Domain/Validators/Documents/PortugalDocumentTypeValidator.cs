namespace Contacts.Domain.Validators.Documents;

internal static class PortugalDocumentTypeValidator
{
   private static readonly int[] NifWeights = [9, 8, 7, 6, 5, 4, 3, 2];

   public static bool IsNif(string? rawValue)
   {
      if (string.IsNullOrWhiteSpace(rawValue))
         return false;

      Span<char> digits = stackalloc char[9];
      int count = 0;

      foreach (char c in rawValue)
      {
         if (char.IsAsciiDigit(c))
         {
            if (count >= 9)
               return false;

            digits[count++] = c;
         }
         else if (c is not (' ' or '-' or '.'))
         {
            return false;
         }
      }

      if (count != 9 || digits.SequenceEqual("123456789"))
         return false;

      // Prefixos usuais em Portugal (1, 2, 3 = singulares; 5 = coletivas; 6 = públicas; 7/8/9 = regimes especiais)
      if (digits[0] is '0' or '4')
         return false;

      int sum = 0;
      for (int i = 0; i < 8; i++)
         sum += (digits[i] - '0') * NifWeights[i];

      int remainder = sum % 11;
      int expectedCheck = 11 - remainder;
      if (expectedCheck >= 10)
         expectedCheck = 0;

      return (digits[8] - '0') == expectedCheck;
   }
}
