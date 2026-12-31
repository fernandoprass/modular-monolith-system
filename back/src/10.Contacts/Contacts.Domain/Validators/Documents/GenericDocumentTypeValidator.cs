using Contacts.Domain.Catalogs;
﻿using System.Text.RegularExpressions;
using Contacts.Domain.Enums;

namespace Contacts.Domain.Validators.Documents;

internal static class GenericDocumentTypeValidator
{
   private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

   public static bool IsValid(DocumentType type, string? rawValue)
   {
      if (string.IsNullOrWhiteSpace(rawValue))
         return false;

      if (!DocumentTypeCatalog.TryGet(type, out var definition))
         return false;

      var normalized = rawValue.Trim().ToUpperInvariant();

      if (string.IsNullOrWhiteSpace(definition.InputRegex))
         return true;

      try
      {
         return Regex.IsMatch(normalized, definition.InputRegex, RegexOptions.CultureInvariant, RegexTimeout);
      }
      catch (RegexMatchTimeoutException)
      {
         return false;
      }
   }
}
