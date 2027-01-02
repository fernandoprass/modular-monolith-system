using Shared.Domain.Enums;
using System.Text.Json;

namespace Shared.Domain.ValueObjects;

internal sealed record LookupTypeDefinition(
   string Type,
   string? ParentType,
   bool AllowTenantEdit,
   LookupCodeFormat CodeFormat,
   int CodeMaxLength,
   int? CodePaddingWidth = null,
   bool PadCodeWithZeros = false,
   LookupCodeGenerationMode CodeGenerationMode = LookupCodeGenerationMode.Manual,
   JsonElement? MetadataSchema = null,
   LookupSortBy SortedBy = LookupSortBy.Value,
   bool ShowCode = false);
