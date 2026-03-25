using Microsoft.AspNetCore.Mvc;
using SerilogSEQ.API.Data;
using SerilogSEQ.API.Model;
using Microsoft.EntityFrameworkCore;

namespace SerilogSEQ.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ProductController> _logger;

        public ProductController(AppDbContext context, ILogger<ProductController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            _logger.LogInformation("Attempting to fetch all products from database.");
            var products = await _context.Products.ToListAsync();
            _logger.LogInformation("Successfully fetched {Count} products.", products.Count);
            return Ok(products);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            _logger.LogInformation("Fetching product with Id: {ProductId}", id);
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Product with Id: {ProductId} was not found.", id);
                return NotFound();
            }
            return Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name) || product.Price <= 0)
            {
                _logger.LogWarning("Validation failed for Create Product: {@Product}. Required fields are missing or invalid.", product);
                return BadRequest("Product Name is required and Price must be greater than zero.");
            }

            _logger.LogInformation("Creating a new product: {@Product}", product);
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Successfully created product with Id: {ProductId}", product.Id);
            return Ok(product);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Product product)
        {
            _logger.LogInformation("Updating product with Id: {ProductId}", id);

            if (string.IsNullOrWhiteSpace(product.Name) || product.Price <= 0)
            {
                _logger.LogWarning("Validation failed for Update Product (Id: {ProductId}): {@Product}. Required fields are missing or invalid.", id, product);
                return BadRequest("Product Name is required and Price must be greater than zero.");
            }

            var existing = await _context.Products.FindAsync(id);
            if (existing == null)
            {
                _logger.LogWarning("Update failed. Product with Id: {ProductId} not found.", id);
                return NotFound();
            }

            existing.Name = product.Name;
            existing.Price = product.Price;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Successfully updated product with Id: {ProductId}.", id);
            return Ok(existing);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            _logger.LogInformation("Deleting product with Id: {ProductId}", id);
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Delete failed. Product with Id: {ProductId} not found.", id);
                return NotFound();
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Successfully deleted product with Id: {ProductId}.", id);
            return Ok();
        }
    }
}
