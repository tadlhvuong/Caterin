using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Requests.Product.Brand
{
    public class EditBrandRequest
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Brand name is required.")]
        [StringLength(100, ErrorMessage = "Brand name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Brand slug is required.")]
        [StringLength(100, ErrorMessage = "Brand slug cannot exceed 100 characters.")]
        public string Slug { get; set; } = string.Empty;
        public IFormFile? LogoFile { get; set; }
        public string? Description { get; set; }

        [StringLength(500)]
        public string? LogoUrl { get; set; }

        public bool NoIndex { get; set; }

        public string? SeoTitle { get; set; }

        public string? SeoDescription { get; set; }

        public string? SeoKeywords { get; set; }

        public bool IsActive { get; set; }
    }
}
