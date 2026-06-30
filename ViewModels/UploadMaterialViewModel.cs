using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace UniManage.ViewModels
{
    public class UploadMaterialViewModel
    {
        [Required(ErrorMessage = "Please select a course.")]
        public int CourseId { get; set; }

        [Required(ErrorMessage = "Material title is required.")]
        [StringLength(200)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Please choose a file.")]
        public IFormFile? File { get; set; }
    }
}