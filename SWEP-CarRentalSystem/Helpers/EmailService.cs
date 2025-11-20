using MailKit.Net.Smtp;
using MimeKit;
using System.Threading.Tasks;

namespace SWEP_CarRentalSystem.Helpers
{
    public class EmailService
    {
        private const string SmtpServer = "smtp.gmail.com";
        private const int SmtpPort = 587;
        private const string SenderEmail = "nguyenminhquan4605@gmail.com"; 
        private const string SenderPassword = "bxno kuuu fmts mlsg"; 

        public EmailService(){}
        public async Task SendContractEmailAsync(string toEmail, string customerName, string contractNumber, byte[] pdfData)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("SWEP - Car Rental", SenderEmail));
            message.To.Add(new MailboxAddress(customerName, toEmail));
            message.Subject = $"[SWEP] Hợp đồng thuê xe điện tử - {contractNumber}";

            var builder = new BodyBuilder();
            builder.HtmlBody = $@"
                <div style='font-family: Arial, sans-serif; color: #333;'>
                    <h2 style='color: #4318FF;'>Xin chào {customerName},</h2>
                    <p>Cảm ơn bạn đã tin tưởng sử dụng dịch vụ thuê xe của <strong>SWEP Car Rental</strong>.</p>
                    <p>Hợp đồng thuê xe số <strong>{contractNumber}</strong> của bạn đã được khởi tạo thành công.</p>
                    <p>Chúng tôi xin gửi kèm bản hợp đồng điện tử (PDF) trong email này. Vui lòng kiểm tra kỹ thông tin chi tiết.</p>
                    <hr style='border: 1px solid #eee;' />
                    <p style='font-size: 12px; color: #666;'>Đây là email tự động, vui lòng không trả lời email này.</p>
                </div>
            ";
            if (pdfData != null && pdfData.Length > 0)
            {
                builder.Attachments.Add($"HopDong_{contractNumber}.pdf", pdfData, ContentType.Parse("application/pdf"));
            }

            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                try
                {
                    await client.ConnectAsync(SmtpServer, SmtpPort, false);
                    await client.AuthenticateAsync(SenderEmail, SenderPassword);
                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }
                catch
                {
                    throw;
                }
            }
        }
        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("SWEP - Car Rental", SenderEmail));
            message.To.Add(new MailboxAddress("", toEmail));
            message.Subject = subject;

            var builder = new BodyBuilder();
            builder.HtmlBody = htmlBody;
            message.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                try
                {
                    await client.ConnectAsync(SmtpServer, SmtpPort, false);
                    await client.AuthenticateAsync(SenderEmail, SenderPassword);
                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }
                catch
                {
                    throw;
                }
            }
        }

        public async Task SendContractCreatedNotificationAsync(string toEmail, string customerName, string contractNumber, decimal depositAmount, decimal totalAmount)
        {
            var subject = $"Thông báo: Hợp đồng {contractNumber} đã được tạo - Vui lòng thanh toán";

            var body = $@"
        <div style='font-family: Arial, sans-serif; padding: 20px; background-color: #f4f7fe;'>
            <div style='max-width: 600px; margin: 0 auto; background: white; border-radius: 12px; padding: 30px;'>
                <h2 style='color: #4318FF;'>Xin chào {customerName},</h2>
                <p>Hợp đồng thuê xe <strong>{contractNumber}</strong> đã được tạo thành công.</p>
                
                <div style='background: #f4f7fe; padding: 20px; border-radius: 8px; margin: 20px 0;'>
                    <h3 style='color: #1B2559; margin-top: 0;'>Thông tin thanh toán:</h3>
                    <p><strong>Tổng giá trị hợp đồng:</strong> {totalAmount:N0} VNĐ</p>
                    <p><strong>Số tiền cần đặt cọc (50%):</strong> <span style='color: #05CD99; font-size: 18px; font-weight: bold;'>{depositAmount:N0} VNĐ</span></p>
                </div>

                <p style='color: #E03137; font-weight: bold;'>⚠️ Vui lòng thanh toán trong vòng 24 giờ để kích hoạt hợp đồng.</p>
                
                <p>Bạn có thể thanh toán qua VNPay tại trang <a href='https://yourwebsite.com/user/my-contracts' style='color: #4318FF;'>Hợp đồng của tôi</a>.</p>
                
                <hr style='border: none; border-top: 1px solid #E9EDF7; margin: 30px 0;'>
                
                <p style='color: #A3AED0; font-size: 12px;'>
                    Đây là email tự động. Vui lòng không trả lời email này.<br>
                    Nếu có thắc mắc, vui lòng liên hệ: support@swep.vn
                </p>
            </div>
        </div>
    ";

            await SendEmailAsync(toEmail, subject, body);
        }
    }
}