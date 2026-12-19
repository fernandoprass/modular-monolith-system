using System.Text.Json;

namespace Shared.Domain.DTOs.Responses;

public record LookupDto(Guid Id, string Type, string Code, bool IsActive,
   Guid? ParentId, Guid? OrganizationId, IReadOnlyCollection<LookupTranslationDto> Translations,
   JsonDocument? Metadata = null, long Revision = 0);

public record LookupTranslationDto(Guid Id, string LanguageCode, string Code,
   string Value, string? Description, bool IsActive, Guid LookupId);

public record LookupLiteDto(Guid Id, string Type, string Code, string Value, string? LanguageCode, 
   bool IsActive, Guid? ParentId, Guid? OrganizationId, long Revision = 0);
