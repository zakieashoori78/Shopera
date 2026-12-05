
namespace Shopera.Application.DTOs.Product;

public class CreateProductDetailDto
{
    public int ProductId { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
