using System.Net;
using System.Net.Mail;

namespace Kantoo.Services
{
    public class EmailService
    {
        private readonly string fromEmail = "kantoo.noreply@gmail.com";
        private readonly string appPassword = "uako srgc jqcc xrgj";

        public void EnviarCorreo(string destinatario, string asunto, string cuerpoHtml)
        {
            using (var client = new SmtpClient("smtp.gmail.com", 587))
            {
                client.Credentials = new NetworkCredential(fromEmail, appPassword);
                client.EnableSsl = true;

                var mail = new MailMessage();
                mail.From = new MailAddress(fromEmail, "Soporte - Kantoo");
                mail.To.Add(destinatario);
                mail.Subject = asunto;
                mail.Body = cuerpoHtml;
                mail.IsBodyHtml = true;

                client.Send(mail);
            }
        }
    }
}
