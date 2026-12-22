namespace BuildingBlocks.Validation;

public class ValidationError
{
    public string Field { get; set; } = string.Empty;
    public string? ErrorMessageCode { get; set; }
    public string? ErrorMessage { get; set; }
}
