using Shared.Domain.Enums;
using Myce.Response;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Entities;
using Shared.Domain.Interfaces;
using Shared.Domain.Mappers;
using Shared.Domain.Messages;

namespace Shared.Application.Services;

internal class LookupService(
   ISharedUnitOfWork unitOfWork, ILookupRepository repository, ILookupQueryRepository queryRepository,
   ILookupValidator validator, IUserContext userContext, IEventLogger eventLogger) : BaseService(userContext, eventLogger), ILookupService
{
   private Guid? ReadScope => _userContext.IsSystemAdmin ? null : _userContext.OrganizationId;

   private bool CanReadScope(Guid? organizationId) => !organizationId.HasValue ||
   _userContext.IsSystemAdmin || organizationId == _userContext.OrganizationId;

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      queryRepository.ExistsAsync(id, _userContext.OrganizationId, cancellationToken);

   public async Task<Result<IReadOnlyList<LookupTypeDto>>> GetTypesAsync(CancellationToken cancellationToken = default) =>
      Result<IReadOnlyList<LookupTypeDto>>.Success(await queryRepository.GetTypesAsync(cancellationToken));

   public async Task<Result<LookupDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var lookup = await queryRepository.GetByIdAsync(id, ReadScope, cancellationToken);
      return lookup == null
         ? Result<LookupDto>.Failure(new NotFoundError(SharedConst.Entity.Lookup))
         : Result<LookupDto>.Success(lookup);
   }

   public async Task<Result<LookupItemsResponse>> GetItemsAsync(LookupItemsRequest request, CancellationToken cancellationToken = default)
   {
      if (!CanReadScope(request.OrganizationId)) 
         return Result<LookupItemsResponse>.Failure(new UnauthorizedAccessError());

      var validation = validator.ValidateItems(request);

      if (validation.HasError) 
         return Result<LookupItemsResponse>.Failure(validation.Messages);

      var normalized = request with
      {
         Type = request.Type.Trim().ToLowerInvariant(),
         LanguageCode = LanguageOptions.Normalize(request.LanguageCode ?? _userContext.Language),
         Search = request.Search?.Trim(),
         Take = Math.Min(request.Take, SharedConst.Pagination.MaxPageSize)
      };

      var type = await queryRepository.GetTypeAsync(normalized.Type, cancellationToken);

      if (type == null)
         return Result<LookupItemsResponse>.Failure(new NotFoundError(nameof(LookupType)));

      LookupParentDto? parent = null;
      if (normalized.ParentId.HasValue)
      {
         parent = await queryRepository.GetParentAsync(normalized.ParentId.Value, normalized.LanguageCode, ReadScope, cancellationToken);

         if (parent == null || parent.Type != type.ParentType)
            return Result<LookupItemsResponse>.Failure(new LookupInvalidParentError());
      }

      var items = await queryRepository.GetItemsAsync(normalized, ReadScope, type.SortedBy, cancellationToken);
      return Result<LookupItemsResponse>.Success(new(type, normalized.LanguageCode, parent, items));
   }

   public async Task<Result<PagedResultDto<LookupLiteDto>>> GetAsync(LookupSearchRequest request, CancellationToken cancellationToken = default)
   {
      if (!CanReadScope(request.OrganizationId))
         return Result<PagedResultDto<LookupLiteDto>>.Failure(new UnauthorizedAccessError());

      var validation = validator.ValidateSearch(request);

      if (validation.HasError)
         return Result<PagedResultDto<LookupLiteDto>>.Failure(validation.Messages);

      var normalized = request with { LanguageCode = request.LanguageCode ?? _userContext.Language };

      return Result<PagedResultDto<LookupLiteDto>>.Success(await queryRepository.GetAsync(normalized, ReadScope, cancellationToken));
   }

   public Task<Result<LookupDto>> CreateAsync(LookupCreateRequest request, CancellationToken cancellationToken = default) =>
      ExecuteIfUserOwnsAsync<Result<LookupDto>>(request.OrganizationId, async ct =>
      {
         var validation = validator.ValidateCreate(request);

         if (validation.HasError) 
            return Result<LookupDto>.Failure(validation.Messages);

         var definition = await queryRepository.GetTypeAsync(request.Type, ct);
         validation = ValidateTypeAccess(definition);

         if (validation.HasError) 
            return Result<LookupDto>.Failure(validation.Messages);

         await using var transaction = await repository.BeginWriteAsync(ct);
         request = request with { Translations = await FormatCodesAsync(request.Type, request.Translations, ct) };
         validation = validator.ValidateCreate(request);

         if (validation.HasError) 
            return Result<LookupDto>.Failure(validation.Messages);

         validation = await ValidateRelationsAsync(null, definition!, request.Translations[0].Code, request.ParentId, request.OrganizationId, request.Translations, ct);
         if (validation.HasError) 
         {
            return Result<LookupDto>.Failure(validation.Messages);
         }
         var lookup = Lookup.Create(request);
         await unitOfWork.Lookups.AddAsync(lookup, ct);
         await unitOfWork.SaveChangesAsync(ct);
         await transaction.CommitAsync(ct);
         await LogLookupAsync(lookup, SharedConst.Logger.Action.Create, ct);
         return Result<LookupDto>.Success(lookup.ToLookupDto());
      }, cancellationToken);

   public async Task<Result> UpdateAsync(Guid id, LookupUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var validation = validator.ValidateUpdate(request);
      if (validation.HasError) 
         return Result.Failure(validation.Messages);

      await using var transaction = await repository.BeginWriteAsync(cancellationToken);
      var lookup = await repository.GetByIdAsync(id, cancellationToken);

      if (lookup == null) 
         return Result.Failure(new NotFoundError(SharedConst.Entity.Lookup));

      return await ExecuteIfUserOwnsAsync(lookup.OrganizationId, async ct =>
      {
         var definition = await queryRepository.GetTypeAsync(lookup.Type, ct);
         var access = ValidateTypeAccess(definition);

         if (access.HasError) 
            return access;
         if (request.Revision != lookup.Revision) 
            return Result.Failure(new LookupConcurrencyError());

         request = request with { Translations = await FormatCodesAsync(lookup.Type, request.Translations, ct) };
         var formattedValidation = validator.ValidateUpdate(request);

         if (formattedValidation.HasError) 
            return Result.Failure(formattedValidation.Messages);

         var relations = await ValidateRelationsAsync(id, definition!, lookup.Code, request.ParentId, lookup.OrganizationId, request.Translations, ct);
         if (relations.HasError) 
         {
            return Result.Failure(relations.Messages);
         }
         lookup.Update(request);
         repository.Update(lookup);
         await unitOfWork.SaveChangesAsync(ct);
         await transaction.CommitAsync(ct);
         await LogLookupAsync(lookup, SharedConst.Logger.Action.Update, ct);
         return Result.Success();
      }, cancellationToken);
   }

   public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      await using var transaction = await repository.BeginWriteAsync(cancellationToken);
      var lookup = await repository.GetByIdAsync(id, cancellationToken);
      if (lookup == null)
      {
         return Result.Failure(new NotFoundError(SharedConst.Entity.Lookup));
      }
      return await ExecuteIfUserOwnsAsync(lookup.OrganizationId, async ct =>
      {
         var access = ValidateTypeAccess(await queryRepository.GetTypeAsync(lookup.Type, ct));
         if (access.HasError) 
            return access;
         // Cascades must not let an editable ancestor delete a protected descendant.
         if (await repository.HasProtectedDescendantsAsync(id, ct))
            return Result.Failure(new UnauthorizedAccessError());
         await repository.DeleteAsync(id, ct);
         await unitOfWork.SaveChangesAsync(ct);
         await transaction.CommitAsync(ct);
         await LogLookupAsync(lookup, SharedConst.Logger.Action.Delete, ct);
         return Result.Success();
      }, cancellationToken);
   }

   private Task LogLookupAsync(Lookup lookup, string action, CancellationToken cancellationToken = default) =>
      _eventLogger.LogAuditAsync(
         SharedConst.System.ModuleName, SharedConst.Logger.Feature.Lookups, action,
         AuditPrivacyLevel.Medium, RetentionPolicy.Standard, $"Lookup {action}.", lookup.Id,
         new { lookup.Type, lookup.Code, lookup.ParentId, lookup.OrganizationId },
         organizationId: lookup.OrganizationId ?? Guid.Empty, cancellationToken: cancellationToken);

   private async Task<IReadOnlyList<LookupTranslationRequest>> FormatCodesAsync(
      string type, IReadOnlyList<LookupTranslationRequest> translations, CancellationToken cancellationToken = default)
   {
      var definition = await queryRepository.GetTypeAsync(type, cancellationToken);
      if (definition == null) return translations;

      return translations.Select(t => t with
      {
         Code = LookupCodeFormatter.Format(t.Code, definition.CodeFormat, definition.PadCodeWithZeros, definition.CodePaddingWidth)
      }).ToList();
   }

   private Result ValidateTypeAccess(LookupTypeDto? definition)
   {
      if (definition == null) 
         return Result.Failure(new NotFoundError(nameof(LookupType)));

      if (!definition.AllowTenantEdit)
         return Result.Failure(new UnauthorizedAccessError());

      return Result.Success();
   }

   private async Task<Result> ValidateRelationsAsync(Guid? id, LookupTypeDto definition, string code, Guid? parentId, Guid? organizationId,
      IReadOnlyList<LookupTranslationRequest> translations, CancellationToken cancellationToken = default)
   {
      var parent = parentId.HasValue ? await repository.GetByIdAsync(parentId.Value, cancellationToken) : null;
      var parentExists = definition.ParentType == null ? !parentId.HasValue : parent != null && parent.Type == definition.ParentType;
      if (translations.Any(t => t.Code.Length > definition.CodeMaxLength ||
            (definition.CodeFormat == Shared.Domain.Enums.LookupCodeFormat.Numeric && !t.Code.All(char.IsAsciiDigit))))
         return Result.Failure(new LookupInvalidCodeError());

      var sameScope = !parentId.HasValue || parent?.OrganizationId == organizationId;
      var cycle = id.HasValue && await repository.WouldCreateCycleAsync(id.Value, parentId, cancellationToken);

      var duplicate = await repository.HasDuplicateCodeAsync(definition.Type, parentId, organizationId, code, id, cancellationToken) ||
         await repository.HasDuplicateTranslationAsync(definition.Type, parentId, organizationId, translations, id, cancellationToken);

      return validator.ValidateRelations(parentExists, sameScope, cycle, duplicate);
   }
}
