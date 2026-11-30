using System.Text.Json;
using Shared.Domain.Enums;

namespace Shared.Domain.Entities;

internal class LookupType
{
   public string Type { get; private set; } = string.Empty;
   public string? ParentType { get; private set; }
   public bool AllowTenantEdit { get; private set; }
   public LookupCodeFormat CodeFormat { get; private set; }
   public int CodeMaxLength { get; private set; }
   public int? CodePaddingWidth { get; private set; }
   public bool PadCodeWithZeros { get; private set; }
   public LookupCodeGenerationMode CodeGenerationMode { get; private set; }
   public JsonDocument? MetadataSchema { get; private set; }
   public LookupSortBy SortedBy { get; private set; }
   public bool ShowCode { get; private set; }

   private LookupType() { }

   public static LookupType Create(
      string type,
      string? parentType,
      bool allowTenantEdit,
      LookupCodeFormat codeFormat,
      int codeMaxLength,
      int? codePaddingWidth,
      bool padCodeWithZeros,
      LookupCodeGenerationMode codeGenerationMode,
      JsonDocument? metadataSchema = null,
      LookupSortBy sortedBy = LookupSortBy.Code,
      bool showCode = false)
   {
      return new LookupType
      {
         Type = type.Trim().ToLowerInvariant(),
         ParentType = parentType?.Trim().ToLowerInvariant(),
         AllowTenantEdit = allowTenantEdit,
         CodeFormat = codeFormat,
         CodeMaxLength = codeMaxLength,
         CodePaddingWidth = codePaddingWidth,
         PadCodeWithZeros = padCodeWithZeros,
         CodeGenerationMode = codeGenerationMode,
         MetadataSchema = metadataSchema == null ? null : JsonDocument.Parse(metadataSchema.RootElement.GetRawText()),
         SortedBy = sortedBy,
         ShowCode = showCode
      };
   }
}
