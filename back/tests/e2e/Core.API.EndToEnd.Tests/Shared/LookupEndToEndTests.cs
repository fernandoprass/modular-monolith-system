using Core.API.EndToEnd.Tests.Iam;
using Core.API.EndToEnd.Tests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;
using Shared.Application.Contracts;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Interfaces;
using System.Net;
using System.Security.Claims;

namespace Core.API.EndToEnd.Tests.Lookups;

[Collection<IamCollection>]
public class LookupEndToEndTests(IamFixture fixture)
{
   private const string Route = "/api/v1/shared/lookups";
   private const string Type = "e2e-colour";

   // Scenario: Validate active lookup choices in the caller's organization
   // Given global, local, inactive and foreign lookups created by a system administrator
   // When an ordinary caller and a system administrator validate choices for the same organization
   // Then both may use active global and local choices only
   // And only the system administrator may read the other organization's record individually or in a batch
   // And each batch returns visible choices in code order
   [Fact]
   public async Task Lookup_ShouldSeparateManagementAccessFromValidationScope()
   {
      var ct = TestContext.Current.CancellationToken;
      var admin = await fixture.LoginSystemAdministratorAsync(ct);
      var local = (await fixture.GetPrimaryAsync(ct)).Organization.Id;
      var other = (await fixture.GetSecondaryAsync(ct)).Organization.Id;
      using var scope = fixture.Core.Services.CreateScope();
      const string type = "e2e-scope";

      async Task<Guid> CreateAsync(string code, Guid? owner, bool active)
      {
         var label = new LookupTranslationRequest(LanguageOptions.English, code, code, null, true);
         using var response = await admin.SendAsync(HttpMethod.Post, Route,
            new LookupCreateRequest(type, null, owner, active, [label]), ct);
         await response.EnsureSuccessStatusCodeAsync(ct);
         return (await response.ReadResultDataAsync<LookupDto>(ct)).Id;
      }

      var global = await CreateAsync("GLOBAL", null, true);
      var own = await CreateAsync("LOCAL", local, true);
      var foreign = await CreateAsync("OTHER", other, true);
      var inactive = await CreateAsync("INACTIVE", local, false);
      var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
      var previous = accessor.HttpContext;
      try
      {
         foreach (var systemAdmin in new[] { false, true })
         {
            accessor.HttpContext = new DefaultHttpContext
            {
               User = new ClaimsPrincipal(new ClaimsIdentity([
                  new Claim(SharedConst.Security.Claim.OrganizationId, local.ToString()),
                  new Claim(SharedConst.Security.Claim.IsSystemAdmin, systemAdmin.ToString())
               ], "Bearer"))
            };
            using var requestScope = fixture.Core.Services.CreateScope();
            var service = requestScope.ServiceProvider.GetRequiredService<ILookupService>();
            Assert.True(await service.ExistsAsync(global, ct));
            Assert.True(await service.ExistsAsync(own, ct));
            Assert.False(await service.ExistsAsync(foreign, ct));
            Assert.False(await service.ExistsAsync(inactive, ct));
            Assert.True((await service.GetByIdAsync(global, ct)).IsSuccess);
            Assert.Equal(systemAdmin, (await service.GetByIdAsync(foreign, ct)).IsSuccess);

            var queries = requestScope.ServiceProvider.GetRequiredService<ILookupQueryRepository>();
            var batch = await queries.GetByIdsAsync(LanguageOptions.English, false, [inactive, foreign, own, global], ct);
            Guid[] expected = systemAdmin ? [global, own, foreign] : [global, own];
            Assert.Equal(expected, batch.Select(item => item.Id));
         }
      }
      finally
      {
         accessor.HttpContext = previous;
      }
   }

   // Scenario: Find a lookup using its only active translation
   // Given a lookup with only a Portuguese name
   // When an English user searches for the name in the list and selector
   // Then both return Porto
   // And the list reports Portuguese as the language used
   [Fact]
   public async Task EnglishSearchFindsPortugueseOnlyName()
   {
      var ct = TestContext.Current.CancellationToken;
      var admin = await fixture.LoginSystemAdministratorAsync(ct);
      var label = new LookupTranslationRequest(LanguageOptions.PortugueseBrazil, "OPO", "Porto", null, true);
      using var create = await admin.SendAsync(HttpMethod.Post, Route,
         new LookupCreateRequest("e2e-scope", null, null, true, [label]), ct);
      await create.EnsureSuccessStatusCodeAsync(ct);

      const string query = "?type=e2e-scope&languageCode=en-US";
      using var list = await admin.SendAsync(HttpMethod.Get, Route + query + "&value=porto", cancellationToken: ct);
      await list.EnsureSuccessStatusCodeAsync(ct);
      var page = await list.ReadResultDataAsync<PagedResultDto<LookupLiteDto>>(ct);
      var row = Assert.Single(page.Items);
      Assert.Equal(label.Value, row.Value);
      Assert.Equal(label.LanguageCode, row.LanguageCode);

      using var selector = await admin.SendAsync(HttpMethod.Get, Route + "/items" + query + "&search=porto", cancellationToken: ct);
      await selector.EnsureSuccessStatusCodeAsync(ct);
      var result = await selector.ReadResultDataAsync<LookupItemsResponse>(ct);
      Assert.Equal(label.Value, Assert.Single(result.Items).Value);
   }

   // Scenario: Search for literal PostgreSQL pattern characters
   // Given a label containing percent, underscore and backslash
   // And a similar label without these characters
   // When the selector searches for each character
   // Then only the literal match is returned
   [Fact]
   public async Task SelectorTreatsPatternCharactersAsLiteralText()
   {
      var ct = TestContext.Current.CancellationToken;
      var admin = await fixture.LoginSystemAdministratorAsync(ct);
      const string literal = @"A%_B\C";
      foreach (var (code, value) in new[] { ("LITERAL", literal), ("PLAIN", "A12BC") })
      {
         var label = new LookupTranslationRequest(LanguageOptions.English, code, value, null, true);
         using var create = await admin.SendAsync(HttpMethod.Post, Route,
            new LookupCreateRequest("e2e-scope", null, null, true, [label]), ct);
         await create.EnsureSuccessStatusCodeAsync(ct);
      }

      foreach (var term in new[] { "%", "_", @"\", @"a%_b\c" })
      {
         using var search = await admin.SendAsync(HttpMethod.Get,
            $"{Route}/items?type=e2e-scope&languageCode=en-US&search={Uri.EscapeDataString(term)}", cancellationToken: ct);
         await search.EnsureSuccessStatusCodeAsync(ct);
         var result = await search.ReadResultDataAsync<LookupItemsResponse>(ct);
         Assert.Equal(literal, Assert.Single(result.Items).Value);
      }
   }

   // Scenario: Rank the displayed Portuguese names before limiting the selector
   // Given prefix, substring and hidden code matches
   // When the user searches for ro
   // Then the prefix comes first and the other names are alphabetical
   // And a match on the hidden code alone is excluded
   [Fact]
   public async Task SelectorRanksDisplayedNamesBeforeTake()
   {
      var ct = TestContext.Current.CancellationToken;
      var admin = await fixture.LoginSystemAdministratorAsync(ct);
      foreach (var (code, value) in new[] { ("ROX", "Brasil"), ("MAR", "Marrocos"), ("HRV", "Cro?cia"), ("ROU", "Rom?nia") })
      {
         var label = new LookupTranslationRequest(LanguageOptions.PortugueseBrazil, code, value, null, true);
         using var response = await admin.SendAsync(HttpMethod.Post, Route,
            new LookupCreateRequest("e2e-scope", null, null, true, [label]), ct);
         await response.EnsureSuccessStatusCodeAsync(ct);
      }

      async Task<string[]> SearchAsync(int take)
      {
         using var response = await admin.SendAsync(HttpMethod.Get,
            $"{Route}/items?type=e2e-scope&languageCode=pt-Br&search=ro&take={take}", cancellationToken: ct);
         await response.EnsureSuccessStatusCodeAsync(ct);
         var result = await response.ReadResultDataAsync<LookupItemsResponse>(ct);
         return result.Items.Select(x => x.Value).ToArray();
      }

      Assert.Equal(new[] { "Rom?nia", "Cro?cia", "Marrocos" }, await SearchAsync(25));
      Assert.Equal(new[] { "Rom?nia" }, await SearchAsync(1));
   }

   // Scenario: Load the first page of a code-sorted selector
   // Given a Portuguese-only name and a later code
   // When the English selector requests one item without a search term
   // Then the lowest code is returned with its Portuguese label
   // And a saved selection outside the page remains available
   [Fact]
   public async Task CodeSortedSelectorKeepsSelectionOutsideThePage()
   {
      var ct = TestContext.Current.CancellationToken;
      var admin = await fixture.LoginSystemAdministratorAsync(ct);
      async Task<Guid> CreateAsync(string code, string value)
      {
         var label = new LookupTranslationRequest(LanguageOptions.PortugueseBrazil, code, value, null, true);
         using var response = await admin.SendAsync(HttpMethod.Post, Route,
            new LookupCreateRequest(Type, null, null, true, [label]), ct);
         await response.EnsureSuccessStatusCodeAsync(ct);
         return (await response.ReadResultDataAsync<LookupDto>(ct)).Id;
      }

      var selected = await CreateAsync("ZZ", "Azul");
      var first = await CreateAsync("AA", "Verde");
      using var response = await admin.SendAsync(HttpMethod.Get,
         $"{Route}/items?type={Type}&languageCode=en-US&take=1&selectedId={selected}", cancellationToken: ct);
      await response.EnsureSuccessStatusCodeAsync(ct);
      var result = await response.ReadResultDataAsync<LookupItemsResponse>(ct);
      Assert.Equal(new[] { first, selected }, result.Items.Select(x => x.Id));
      Assert.Equal("Verde", result.Items[0].Value);

      using var search = await admin.SendAsync(HttpMethod.Get,
         $"{Route}/items?type={Type}&languageCode=en-US&search=zz", cancellationToken: ct);
      await search.EnsureSuccessStatusCodeAsync(ct);
      var matches = await search.ReadResultDataAsync<LookupItemsResponse>(ct);
      Assert.Equal(selected, Assert.Single(matches.Items).Id);
   }

   // Scenario: Manage an editable lookup through the Core host
   // Given an editable lookup type and a system administrator
   // When the administrator creates a lookup and changes its English label
   // Then the stored label changes and the revision advances
   // And deleting the lookup makes it unavailable by ID
   [Fact]
   public async Task Lookup_ShouldCreateUpdateReadAndDelete()
   {
      var ct = TestContext.Current.CancellationToken;
      var admin = await fixture.LoginSystemAdministratorAsync(ct);
      var label = new LookupTranslationRequest(LanguageOptions.English, "BLUE", "Blue", null, true);
      using var create = await admin.SendAsync(HttpMethod.Post, Route,
         new LookupCreateRequest(Type, null, null, true, [label]), ct);
      await create.EnsureSuccessStatusCodeAsync(ct);
      Assert.Equal(HttpStatusCode.Created, create.StatusCode);
      var created = await create.ReadResultDataAsync<LookupDto>(ct);
      Assert.Equal(label.Value, Assert.Single(created.Translations).Value);
      var path = $"{Route}/{created.Id}";
      var changed = label with { Value = "Deep blue" };
      using var update = await admin.SendAsync(HttpMethod.Put, path,
         new LookupUpdateRequest(null, true, [changed], Revision: created.Revision), ct);
      await update.EnsureSuccessStatusCodeAsync(ct);
      using var read = await admin.SendAsync(HttpMethod.Get, path, cancellationToken: ct);
      await read.EnsureSuccessStatusCodeAsync(ct);
      var saved = await read.ReadResultDataAsync<LookupDto>(ct);
      Assert.Equal(changed.Value, Assert.Single(saved.Translations).Value);
      Assert.True(saved.Revision > created.Revision);
      using var delete = await admin.SendAsync(HttpMethod.Delete, path, cancellationToken: ct);
      await delete.EnsureSuccessStatusCodeAsync(ct);
      using var missing = await admin.SendAsync(HttpMethod.Get, path, cancellationToken: ct);
      Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
      Assert.Contains(Shared.Domain.Messages.SharedTranslatedMessagesProvider.NotFoundDetailedError,
         await missing.Content.ReadAsStringAsync(ct));
   }
}
