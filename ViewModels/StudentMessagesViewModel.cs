using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace UniManage.ViewModels
{
    public class StudentMessagesViewModel
    {
        public string StudentName { get; set; } = "";
        public List<StudentMessageItemViewModel> Messages { get; set; } = new();
        public StudentMessageItemViewModel? SelectedMessage { get; set; }
        public string Search { get; set; } = "";

        public bool ShowCompose { get; set; }

        [Required(ErrorMessage = "Please select a recipient.")]
        public int? ReceiverId { get; set; }

        [Required]
        [StringLength(200)]
        public string Subject { get; set; } = "";

        [Required]
        [StringLength(2000)]
        public string Body { get; set; } = "";

        public List<SelectListItem> Recipients { get; set; } = new();
    }

    public class StudentMessageItemViewModel
    {
        public int MessageId { get; set; }
        public string SenderName { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";
        public DateTime SentAt { get; set; }
        public bool IsRead { get; set; }

        public string Preview =>
            string.IsNullOrWhiteSpace(Body)
                ? ""
                : (Body.Length > 70 ? Body.Substring(0, 70) + "..." : Body);
    }
}