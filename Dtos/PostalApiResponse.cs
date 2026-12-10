public sealed class PostalApiResponse
{
    public string? Status { get; set; }
    public List<PostOfficeItem>? PostOffice { get; set; }
}

public sealed class PostOfficeItem
{
    public string? District { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
}