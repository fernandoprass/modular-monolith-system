using FluentAssertions;
using Contacts.Domain.DTOs.Responses;
using Contacts.Application.Validators;
using Contacts.Application.Services;
using Contacts.Domain.QueryRepositories;
using NSubstitute;

namespace Contacts.Application.Tests.Services;

public sealed class AddressServiceTests
{
   private readonly IAddressQueryRepository _queryRepository = Substitute.For<IAddressQueryRepository>();

   private AddressService CreateSut() => new(new AddressValidator(), _queryRepository);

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
   public async Task GetByIdAsync_ReturnsScopedQueryResult()
   {
      var ct = TestContext.Current.CancellationToken;
      var id = Guid.NewGuid();
      var dto = new AddressDto(id, "Main", "1", "", "D01", "", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
      _queryRepository.GetByIdAsync(id, ct).Returns(dto);
      (await CreateSut().GetByIdAsync(id, ct)).Should().Be(dto);
   }
}
