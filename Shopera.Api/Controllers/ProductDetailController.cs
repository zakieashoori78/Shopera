using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Shopera.Application.DTOs.Product;
using Shopera.Application.Features.Catalog.Products;

namespace Shopera.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductDetailController : ControllerBase
    {
        private readonly IProductDetailService _service;

        public ProductDetailController(
            IProductDetailService service)
        {
            _service = service;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [EnableRateLimiting("AuthenticatedWrite")]
        public async Task<IActionResult> Create(
            CreateProductDetailDto dto, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(dto, cancellationToken);

            return Ok(result);
        }

        [HttpGet]
        [AllowAnonymous]
        [EnableRateLimiting("CatalogRead")]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var result = await _service.GetAllAsync(cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        [EnableRateLimiting("CatalogRead")]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _service.GetByIdAsync(id, cancellationToken);

            if (result == null)
                return NotFound();

            return Ok(result);
        }

        [HttpGet("product/{productId:int}")]
        [AllowAnonymous]
        [EnableRateLimiting("CatalogRead")]
        public async Task<IActionResult> GetByProductId(
            int productId, CancellationToken cancellationToken)
        {
            var result =
                await _service.GetByProductIdAsync(productId, cancellationToken);

            return Ok(result);
        }

        [HttpPut]
        [Authorize(Roles = "Admin")]
        [EnableRateLimiting("AuthenticatedWrite")]
        public async Task<IActionResult> Update(
            UpdateProductDetailDto dto, CancellationToken cancellationToken)
        {
            var result =
                await _service.UpdateAsync(dto, cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        [EnableRateLimiting("AuthenticatedWrite")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var result =
                await _service.DeleteAsync(id, cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }
    }
}