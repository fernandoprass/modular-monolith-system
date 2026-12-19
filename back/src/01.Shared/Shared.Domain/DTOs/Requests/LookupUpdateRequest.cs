using System.Text.Json;

namespace Shared.Domain.DTOs.Requests;

// Type, organization ownership, and the original lookup code cannot be changed.
public record LookupUpdateRequest(
   Guid? ParentId,
   bool IsActive,
   IReadOnlyList<LookupTranslationRequest> Translations,
   JsonDocument? Metadata = null,
   long Revision = 0,
   bool UpdateMetadata = false);
