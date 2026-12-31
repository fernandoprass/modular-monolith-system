namespace Contacts.Domain.Validators.Documents;

internal static class BrazilDocumentTypeValidator
{
   private static readonly int[] CpfWeights1 = [10, 9, 8, 7, 6, 5, 4, 3, 2];
   private static readonly int[] CpfWeights2 = [11, 10, 9, 8, 7, 6, 5, 4, 3, 2];

   private static readonly int[] CnpjWeights1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
   private static readonly int[] CnpjWeights2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

   public static bool IsCpf(string? rawValue)
   {
      if (string.IsNullOrWhiteSpace(rawValue))
         return false;

      Span<char> digits = stackalloc char[11];
      if (!TryNormalize(rawValue, digits))
         return false;

      if (AllEqual(digits))
         return false;

      int d1 = ComputeCheckDigit(digits[..9], CpfWeights1);
      if (digits[9] - '0' != d1)
         return false;

      int d2 = ComputeCheckDigit(digits[..10], CpfWeights2);
      return digits[10] - '0' == d2;
   }

   public static bool IsCnpj(string? rawValue)
   {
      if (string.IsNullOrWhiteSpace(rawValue))
         return false;

      Span<char> digits = stackalloc char[14];
      if (!TryNormalize(rawValue, digits, allowLetters: true))
         return false;

      if (AllEqual(digits))
         return false;

      int d1 = ComputeCheckDigit(digits[..12], CnpjWeights1);
      if (digits[12] - '0' != d1)
         return false;

      int d2 = ComputeCheckDigit(digits[..13], CnpjWeights2);
      return digits[13] - '0' == d2;
   }

   private static bool TryNormalize(string input, Span<char> destination, bool allowLetters = false)
   {
      int count = 0;
      foreach (char c in input)
      {
         if (char.IsAsciiDigit(c) || (allowLetters && count < 12 && char.IsAsciiLetter(c)))
         {
            if (count >= destination.Length)
               return false;

            destination[count++] = char.ToUpperInvariant(c);
         }
         else if (c is not ('.' or '-' or '/' or ' '))
         {
            return false;
         }
      }

      return count == destination.Length;
   }

   private static bool AllEqual(ReadOnlySpan<char> values)
   {
      char first = values[0];
      for (int i = 1; i < values.Length; i++)
      {
         if (values[i] != first)
            return false;
      }
      return true;
   }

   private static int ComputeCheckDigit(ReadOnlySpan<char> values, ReadOnlySpan<int> weights)
   {
      // CNPJ assigns each uppercase character its ASCII value minus 48.
      int sum = 0;
      for (int i = 0; i < weights.Length; i++)
         sum += (values[i] - '0') * weights[i];

      int remainder = sum % 11;
      return remainder < 2 ? 0 : 11 - remainder;
   }
}
