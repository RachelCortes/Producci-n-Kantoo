namespace Kantoo.Models
{
    public class SlackConfig
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string WebhookUrl { get; set; }
        public string BotToken { get; set; }
        public string Channel { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}