using System.Text.Json;

namespace Shared.Domain.DTOs.Responses;

public record LookupItemLiteDto(Guid Id, string Value);
