namespace Shared.Domain.DTOs.Responses;

public record LookupItemsResponse(LookupTypeDto Type, string LanguageCode,
   LookupParentDto? Parent, IReadOnlyList<LookupItemDto> Items);

public record LookupParentDto(Guid Id, string Code, string Value, string Type);

public record LookupItemDto(Guid Id, string Code, string Value, bool IsActive);
