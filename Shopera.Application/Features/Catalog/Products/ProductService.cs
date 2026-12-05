using Shopera.Application.DTOs.Product;
using Shopera.Application.DTOs.Common;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;

namespace Shopera.Application.Features.Catalog.Products;

public sealed class ProductService(IProductRepository products, IUnitOfWork unitOfWork) : IProductService
{
    public async Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        var product = Shopera.Domain.Entities.Product.Create(dto.Title, dto.Description, dto.Price, dto.Stock, dto.CategoryId);
        await products.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var created = await products.GetByIdAsync(product.Id, cancellationToken)
            ?? throw new InvalidOperationException("Created product could not be reloaded.");
        return Map(created);
    }

    public async Task<PagedResponse<ProductDto>> GetPagedAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        (page, pageSize) = NormalizePaging(page, pageSize);
        var result = await products.GetPagedAsync(page, pageSize, cancellationToken);
        return CreatePage(result.Items.Select(Map).ToArray(), page, pageSize, result.TotalCount);
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken);
        return product is null ? null : Map(product);
    }

    public async Task<bool> UpdateAsync(UpdateProductDto dto, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(dto.Id, cancellationToken);
        if (product is null) return false;
        product.UpdateInformation(dto.Title, dto.Description, dto.CategoryId);
        product.ChangePrice(dto.Price);
        product.ChangeStock(dto.Stock);
        products.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken);
        if (product is null) return false;
        products.Delete(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<PagedResponse<ProductDto>> SearchAsync(
        string query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new Shopera.Domain.Common.DomainException("عبارت جست‌وجو الزامی است.");

        (page, pageSize) = NormalizePaging(page, pageSize);
        var result = await products.SearchPagedAsync(query.Trim(), page, pageSize, cancellationToken);
        return CreatePage(result.Items.Select(Map).ToArray(), page, pageSize, result.TotalCount);
    }

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
    {
        if (page < 1)
            throw new Shopera.Domain.Common.DomainException("شماره صفحه باید حداقل ۱ باشد.");
        if (pageSize < 1 || pageSize > 100)
            throw new Shopera.Domain.Common.DomainException("اندازه صفحه باید بین ۱ تا ۱۰۰ باشد.");
        if (page > int.MaxValue / pageSize)
            throw new Shopera.Domain.Common.DomainException("شماره صفحه بیش از محدوده مجاز است.");
        return (page, pageSize);
    }

    private static PagedResponse<ProductDto> CreatePage(
        IReadOnlyList<ProductDto> items, int page, int pageSize, int totalCount)
    {
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResponse<ProductDto>(items, page, pageSize, totalCount, totalPages);
    }

    private static ProductDto Map(Shopera.Domain.Entities.Product product) => new()
    {
        Id = product.Id, Title = product.Title, Description = product.Description,
        Price = product.Price, Stock = product.Stock, CategoryId = product.CategoryId,
        CategoryName = product.Category?.Name, CreateDate = product.CreateDate,
        Images = product.Images.Select(i => new ProductImageDto
        {
            Id = i.Id, ImageUrl = i.ImageUrl, ProductId = i.ProductId
        }).ToList()
    };
}
