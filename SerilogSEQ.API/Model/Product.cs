using System.ComponentModel.DataAnnotations;

namespace SerilogSEQ.API.Model
{
    public class Product
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
