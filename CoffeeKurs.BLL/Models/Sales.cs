public class ProductSalesDto
{
    public string ProductName { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal TotalSum { get; set; }
}

public class SalesReportDto
{
    public decimal TotalRevenue { get; set; }
    public int OrdersCount { get; set; }
    public List<ProductSalesDto> Products { get; set; } = new();
}