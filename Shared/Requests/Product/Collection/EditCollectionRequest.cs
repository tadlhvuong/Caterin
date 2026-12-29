using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Product.Collection
{
    public class EditCollectionRequest
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Collection name is required.")]
        [StringLength(100, ErrorMessage = "Collection name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Collection slug is required.")]
        [StringLength(100, ErrorMessage = "Collection slug cannot exceed 100 characters.")]
        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }
        public IFormFile? ImageUrl { get; set; }

        public bool NoIndex { get; set; }

        [StringLength(200)]
        public string? SeoTitle { get; set; }

        [StringLength(500)]
        public string? SeoDescription { get; set; }

        [StringLength(500)]
        public string? SeoKeywords { get; set; }

        public bool IsActive { get; set; }
    }
}
