namespace Communication.Api.Models;

public class EmailRequest
{
    public string? RequestId { get; set; }
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? LetterId { get; set; }
}