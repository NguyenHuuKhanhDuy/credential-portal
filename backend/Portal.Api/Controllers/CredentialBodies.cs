namespace Portal.Api.Controllers;

public class ExtendBody
{
    public DateTime ExpiresAt { get; set; }
}

public class ReasonBody
{
    public string? Reason { get; set; }
}

public class RevealBody
{
    public string? Code { get; set; }
    public bool Copy { get; set; }
}
