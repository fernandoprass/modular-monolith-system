using Microsoft.Extensions.Logging.Abstractions;
using Shared.Application.Contracts;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shared.Domain;
using Shared.Infrastructure.Authorization;
using System.Text.Json;

namespace Shared.Infrastructure.Tests.Authorization;

public class DistributedRolePermissionCacheTests
{
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task Cache_DistinguishesMissFromEmptyAndPopulatedEntries(bool empty)
   {
      var ct = TestContext.Current.CancellationToken;
      var cache = Substitute.For<IDistributedCache>();
      var service = new DistributedRolePermissionCache(cache, NullLogger<DistributedRolePermissionCache>.Instance);
      var id = Guid.NewGuid();
      var key = $"{SharedConst.Redis.CacheKeyPrefixForRole}v2:{id}";
      var expiresAt = DateTime.UtcNow.AddMinutes(15);
      var entry = new CachedRolePermissions("42", empty ? [] : ["iam.users.read"]);

      (await service.GetPermissionsAsync(id, ct)).Should().BeNull();
      await service.SetPermissionsAsync(id, entry, expiresAt, ct);
      await cache.Received().SetAsync(key, Arg.Is<byte[]>(bytes => bytes.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(entry, (JsonSerializerOptions?)null))),
         Arg.Is<DistributedCacheEntryOptions>(options => options.AbsoluteExpiration == expiresAt), ct);
      cache.GetAsync(key, ct).Returns(JsonSerializer.SerializeToUtf8Bytes(entry));
      (await service.GetPermissionsAsync(id, ct)).Should().BeEquivalentTo(entry);
      await service.RemoveAsync(id, ct);
      await cache.Received().RemoveAsync(key, ct);
   }

   [Fact]
   public void AddSharedAuthorization_ShouldRequireRedisConnectionString()
   {
      var services = new ServiceCollection();
      var configuration = new ConfigurationBuilder().Build();

      Action act = () => services.AddSharedAuthorization(configuration);

      act.Should().Throw<InvalidOperationException>()
         .WithMessage("*Redis connection string*");
   }

   [Fact]
   public void AddSharedAuthorization_ShouldRegisterRedisDistributedCache_WhenRedisConnectionStringExists()
   {
      var services = new ServiceCollection();
      var configuration = new ConfigurationBuilder()
         .AddInMemoryCollection(new Dictionary<string, string?>
         {
            ["ConnectionStrings:Redis"] = "localhost:6379,abortConnect=false"
         })
         .Build();

      services.AddSharedAuthorization(configuration);

      using var provider = services.BuildServiceProvider();
      var cache = provider.GetRequiredService<IDistributedCache>();

      cache.GetType().FullName.Should().Contain("StackExchangeRedis");
   }
}
