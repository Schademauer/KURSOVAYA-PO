public class OrderHistoryDto
{
    public int OrderId { get; set; }
    public DateOnly CreatedDate { get; set; }
    public TimeOnly CreatedTime { get; set; }
    public decimal FinalAmount { get; set; }
    public string StatusName { get; set; } = "Оформлен";
    public string Comment { get; set; } = string.Empty;

    public string DateText => $"{CreatedDate:dd.MM.yyyy} {CreatedTime:HH:mm}";
}