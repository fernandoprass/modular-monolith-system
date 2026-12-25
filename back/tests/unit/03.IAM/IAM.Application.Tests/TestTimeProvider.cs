namespace IAM.Application.Tests;

internal sealed class TestTimeProvider : TimeProvider
{
   public DateTime UtcNow { get; set; } = new(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

   public override DateTimeOffset GetUtcNow() => new(UtcNow);
}
