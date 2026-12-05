
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shopera.Application.DTOs.Product;
using Shopera.Application.Features.Catalog.Products;

namespace Shopera.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductController(IProductService productService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("AuthenticatedWrite")]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductDto dto,
        CancellationToken cancellationToken)
    {
        var product = await productService.CreateAsync(dto, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            product);
    }

    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting("CatalogRead")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        if (page < 1)
            errors["page"] = ["Page must be greater than zero."];

        if (pageSize is < 1 or > 100)
            errors["pageSize"] = ["Page size must be between 1 and 100."];
        else if (page > int.MaxValue / pageSize)
            errors["page"] = ["Page number is outside the supported range."];

        if (errors.Count > 0)
        {
            return BadRequest(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest
            });
        }

        var products = await productService.GetPagedAsync(
            page,
            pageSize,
            cancellationToken);

        return Ok(products);
    }

    [HttpGet("search")]
    [AllowAnonymous]
    [EnableRateLimiting("CatalogRead")]
    public async Task<IActionResult> Search(
        [FromQuery] string query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(query))
            errors["query"] = ["Search query is required."];
        else if (query.Length > 200)
            errors["query"] = ["Search query cannot exceed 200 characters."];

        if (page < 1)
            errors["page"] = ["Page must be greater than zero."];

        if (pageSize is < 1 or > 100)
            errors["pageSize"] = ["Page size must be between 1 and 100."];
        else if (page > 0 && page > int.MaxValue / pageSize)
            errors["page"] = ["Page number is outside the supported range."];

        if (errors.Count > 0)
        {
            return BadRequest(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest
            });
        }

        var products = await productService.SearchAsync(
            query,
            page,
            pageSize,
            cancellationToken);

        return Ok(products);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [EnableRateLimiting("CatalogRead")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);

        return product is null ? NotFound() : Ok(product);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("AuthenticatedWrite")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateProductDto dto,
        CancellationToken cancellationToken)
    {
        if (id != dto.Id)
        {
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["id"] = ["Route id must match the product id in the request body."]
                })
            {
                Status = StatusCodes.Status400BadRequest
            });
        }

        var result = await productService.UpdateAsync(dto, cancellationToken);

        return result ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("AuthenticatedWrite")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await productService.DeleteAsync(id, cancellationToken);

        return result ? NoContent() : NotFound();
    }
}
