using UniManage.Models;

namespace UniManage.ViewModels
{
    public class LecturerMessagesViewModel
    {
        public List<Message> Messages { get; set; } = new();
        public Message? SelectedMessage { get; set; }
        public bool ComposeMode { get; set; }

        public CreateMessageViewModel NewMessage { get; set; } = new();
        public List<User> Users { get; set; } = new();
    }
}