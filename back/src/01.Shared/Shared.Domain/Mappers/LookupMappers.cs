using Shared.Domain.ValueObjects;
using System.Text.Json;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Entities;

namespace Shared.Domain.Mappers;

internal static class LookupMappers
{
   public static LookupTypeDto ToLookupTypeDto(this LookupTypeDefinition lookupType) => new(
      lookupType.Type, 
      lookupType.ParentType, 
      lookupType.AllowTenantEdit, 
      lookupType.CodeFormat,
      lookupType.CodeMaxLength, 
      lookupType.CodePaddingWidth, 
      lookupType.PadCodeWithZeros,
      lookupType.CodeGenerationMode, 
      lookupType.MetadataSchema is { } schema ? JsonDocument.Parse(schema.GetRawText()) : null, 
      lookupType.SortedBy, 
      lookupType.ShowCode
   );

   public static LookupDto ToLookupDto(this Lookup lookup) => new(
      lookup.Id, 
      lookup.Type, 
      lookup.Code, 
      lookup.IsActive, 
      lookup.ParentId, 
      lookup.OrganizationId,
      lookup.Translations
            .OrderBy(t => t.LanguageCode)
            .Select(t => new LookupTranslationDto(t.Id, t.LanguageCode, t.Code, t.Value, 
                                                  t.Description, t.IsActive, t.LookupId))
            .ToArray(), 
      lookup.Metadata, 
      lookup.Revision
   );

   public static LookupItemLiteDto ToLookupItemLiteDto(this Lookup lookup) => new(
      lookup.Id,
      lookup.Translations.First().Value
   );
}
