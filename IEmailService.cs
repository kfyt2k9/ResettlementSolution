using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ResettlementSolution.Models;
using System.Net;
using System.Net.Mail;

namespace ResettlementSolution.Services
{
    public interface IEmailService
    {
        Task<bool> SendContactNotificationAsync(ContactMessage message);
        Task<bool> SendAutoResponseAsync(ContactMessage message);
        Task<bool> SendAdminResponseAsync(ContactMessage message, string adminResponse);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendContactNotificationAsync(ContactMessage message)
        {
            try
            {
                var subject = $"🚀 New Contact: {message.Subject} - {message.FullName}";
                var body = $@"
<div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
    <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; color: white; border-radius: 10px 10px 0 0;'>
        <h1 style='margin: 0; font-size: 24px;'>📬 New Contact Message</h1>
        <p style='margin: 10px 0 0 0; opacity: 0.9;'>Resettlement Solutions Portal</p>
    </div>
    
    <div style='padding: 30px; background: #f8fafc; border-radius: 0 0 10px 10px; border: 1px solid #e2e8f0;'>
        <div style='background: white; padding: 25px; border-radius: 8px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); margin-bottom: 20px;'>
            <h2 style='color: #2d3748; margin-top: 0;'>Message Details</h2>
            
            <div style='display: grid; grid-template-columns: 1fr 1fr; gap: 15px; margin-bottom: 20px;'>
                <div>
                    <strong>👤 Name:</strong><br>
                    {message.FullName}
                </div>
                <div>
                    <strong>📧 Email:</strong><br>
                    <a href='mailto:{message.Email}' style='color: #3182ce; text-decoration: none;'>{message.Email}</a>
                </div>
            </div>
            
            <div style='margin-bottom: 20px;'>
                <strong>🎯 Subject:</strong><br>
                {message.Subject}
            </div>
            
            <div style='margin-bottom: 20px;'>
                <strong>💬 Message:</strong><br>
                <div style='background: #f7fafc; padding: 15px; border-radius: 6px; border-left: 4px solid #4299e1; margin-top: 8px;'>
                    {message.Message.Replace("\n", "<br>")}
                </div>
            </div>
            
            <div style='font-size: 14px; color: #718096;'>
                <strong>🕒 Submitted:</strong> {message.SubmittedAt:MMMM dd, yyyy 'at' h:mm tt}
            </div>
        </div>
        
        <div style='text-align: center; padding: 20px; background: #ebf8ff; border-radius: 8px;'>
            <a href='{GetAppBaseUrl()}/Admin/ContactMessages' 
               style='background: linear-gradient(135deg, #48bb78, #38a169); color: white; padding: 12px 30px; text-decoration: none; border-radius: 6px; font-weight: bold; display: inline-block;'>
               📋 View in Admin Panel
            </a>
        </div>
    </div>
    
    <div style='text-align: center; padding: 20px; color: #718096; font-size: 12px;'>
        <p>This email was sent from your Resettlement Solutions contact form.</p>
    </div>
</div>";

                var adminEmail = _configuration["Email:AdminEmail"] ?? "kfyt2k9@gmail.com";
                return await SendEmailAsync(adminEmail, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending contact notification email");
                return false;
            }
        }

        public async Task<bool> SendAutoResponseAsync(ContactMessage message)
        {
            try
            {
                var subject = "Thank You for Contacting Resettlement Solutions";
                var body = $@"
<div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
    <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; color: white; border-radius: 10px 10px 0 0;'>
        <h1 style='margin: 0; font-size: 24px;'>✨ Thank You for Reaching Out!</h1>
    </div>
    
    <div style='padding: 30px; background: #f8fafc; border-radius: 0 0 10px 10px; border: 1px solid #e2e8f0;'>
        <div style='background: white; padding: 25px; border-radius: 8px; box-shadow: 0 2px 10px rgba(0,0,0,0.1);'>
            <p>Dear <strong>{message.FirstName}</strong>,</p>
            
            <p>Thank you for contacting <strong>Resettlement Solutions</strong>. We have received your message and our team will get back to you within <strong>24 hours</strong>.</p>
            
            <div style='background: #f0fff4; padding: 15px; border-radius: 6px; border-left: 4px solid #48bb78; margin: 20px 0;'>
                <strong>📋 Message Summary:</strong><br>
                <strong>Subject:</strong> {message.Subject}<br>
                <strong>Submitted:</strong> {message.SubmittedAt:MMMM dd, yyyy 'at' h:mm tt}
            </div>
            
            <p>In the meantime, you can:</p>
            <ul style='color: #4a5568;'>
                <li>📖 Browse our <a href='{GetAppBaseUrl()}/Help' style='color: #3182ce;'>Help Center</a></li>
                <li>📞 Contact us directly at +92-300-2107937</li>
                <li>💬 Chat with us on <a href='https://wa.me/923002107937' style='color: #3182ce;'>WhatsApp</a></li>
            </ul>
            
            <p>We look forward to assisting you!</p>
            
            <p>Best regards,<br>
            <strong>Resettlement Solutions Team</strong></p>
        </div>
    </div>
</div>";

                return await SendEmailAsync(message.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending auto-response email");
                return false;
            }
        }

        public async Task<bool> SendAdminResponseAsync(ContactMessage message, string adminResponse)
        {
            try
            {
                var subject = $"Re: {message.Subject} - Resettlement Solutions Response";
                var body = $@"
<div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
    <div style='background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); padding: 30px; text-align: center; color: white; border-radius: 10px 10px 0 0;'>
        <h1 style='margin: 0; font-size: 24px;'>📨 Response to Your Inquiry</h1>
    </div>
    
    <div style='padding: 30px; background: #f8fafc; border-radius: 0 0 10px 10px; border: 1px solid #e2e8f0;'>
        <div style='background: white; padding: 25px; border-radius: 8px; box-shadow: 0 2px 10px rgba(0,0,0,0.1);'>
            <p>Dear <strong>{message.FirstName}</strong>,</p>
            
            <p>Thank you for contacting Resettlement Solutions. Here is our response to your inquiry:</p>
            
            <div style='background: #f7fafc; padding: 20px; border-radius: 8px; border-left: 4px solid #4299e1; margin: 20px 0;'>
                {adminResponse.Replace("\n", "<br>")}
            </div>
            
            <p>If you have any further questions, please don't hesitate to reply to this email.</p>
            
            <p>Best regards,<br>
            <strong>Resettlement Solutions Team</strong></p>
        </div>
    </div>
</div>";

                return await SendEmailAsync(message.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending admin response email");
                return false;
            }
        }

        private async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var smtpServer = _configuration["Email:SmtpServer"] ?? "smtp.gmail.com";
                var port = int.Parse(_configuration["Email:Port"] ?? "587");
                var username = _configuration["Email:Username"] ?? throw new ArgumentException("Email username is required");
                var password = _configuration["Email:Password"] ?? throw new ArgumentException("Email password is required");

                if (string.IsNullOrEmpty(toEmail))
                {
                    _logger.LogWarning("No recipient email address provided");
                    return false;
                }

                using var client = new SmtpClient(smtpServer, port)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(username, password),
                    Timeout = 10000 // 10 seconds timeout
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(username),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(toEmail);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation("Email sent successfully to {Email}", toEmail);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email to {Email}", toEmail);
                return false;
            }
        }

        private string GetAppBaseUrl()
        {
            return _configuration["AppBaseUrl"] ?? "https://localhost:7081";
        }
    }
}