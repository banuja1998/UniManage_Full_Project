using System.ComponentModel.DataAnnotations;

namespace UniManage.ViewModels
{
    public class CreateMessageViewModel
    {
        [Required]
        public int ReceiverId { get; set; }

        [Required]
        [StringLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Body { get; set; } = string.Empty;
    }
}