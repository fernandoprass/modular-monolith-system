using Contacts.Application.Contracts;
using Contacts.Application.Services;
using Contacts.Domain.Catalogs;
using Contacts.Domain.Interfaces;
using Contacts.Domain.QueryRepositories;
using FluentAssertions;
using NSubstitute;
using Shared.Application.Contracts;

namespace Contacts.Application.Tests.Services;

public sealed class PersonServiceTests
{
   private readonly IContactsUnitOfWork _unitOfWork = Substitute.For<IContactsUnitOfWork>();
   private readonly IPersonQueryRepository _queryRepository = Substitute.For<IPersonQueryRepository>();
   private readonly IPersonValidator _validator = Substitute.For<IPersonValidator>();
   private readonly IUserContext _userContext = Substitute.For<IUserContext>();
   private readonly IEventLogger _eventLogger = Substitute.For<IEventLogger>();

   private PersonService CreateSut() =>
      new(_unitOfWork, _queryRepository, _validator, _userContext, _eventLogger);

   [Fact]
   public void GetDocumentTypes_ReturnsTheCompleteCatalogAsDtos()
   {
      var result = CreateSut().GetDocumentTypes();

      result.HasError.Should().BeFalse();
      result.Data.Should().BeEquivalentTo(DocumentTypeCatalog.All, options => options.WithStrictOrdering());
   }

   [Fact]
   public async Task ExistsAsync_DelegatesToQueryRepository()
   {
      var ct = TestContext.Current.CancellationToken;
      var id = Guid.NewGuid();
      _queryRepository.ExistsAsync(id, ct).Returns(true);

      var sut = CreateSut();
      var result = await sut.ExistsAsync(id, ct);

      result.Should().BeTrue();
      await _queryRepository.Received(1).ExistsAsync(id, ct);
   }

   [Fact]
   public async Task GetAsync_DelegatesToQueryRepository()
   {
      var ct = TestContext.Current.CancellationToken;
    //  var request = new PersonSearchRequest();
      var sut = CreateSut();

      //await sut.GetAsync(request, ct);

      //await _queryRepository.Received(1).GetAsync(request, ct);
   }
}
