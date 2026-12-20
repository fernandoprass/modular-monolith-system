namespace Shared.Domain.DTOs.Responses;

public class ExceptionResponseDto
{
   public int StatusCode { get; set; }
   public string Message { get; set; } = string.Empty;
   // Preserve the wire contract without accepting diagnostic text.
   public string Details => string.Empty;
}
