using System.Text.Json;
using Shared.Domain.Enums;

namespace Shared.Domain.DTOs.Responses;

public record LookupTypeDto(
   string Type,
   string? ParentType,
   bool AllowTenantEdit,
   LookupCodeFormat CodeFormat,
   int CodeMaxLength,
   int? CodePaddingWidth,
   bool PadCodeWithZeros,
   LookupCodeGenerationMode CodeGenerationMode,
   JsonDocument? MetadataSchema = null,
   LookupSortBy SortedBy = LookupSortBy.Code,
   bool ShowCode = false);
