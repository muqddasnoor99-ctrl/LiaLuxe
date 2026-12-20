
using System;
using System.ComponentModel.DataAnnotations;

namespace LiaLuxe.Models
{
    public class Review
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [Required]
        public string CustomerEmail { get; set; } = "";

        [Required]
        public string CustomerName { get; set; } = "";

        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        public string Comment { get; set; } = "";

        public DateTime ReviewDate { get; set; } = DateTime.Now;

        public Product? Product { get; set; }
    }
}
