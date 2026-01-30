using GoogleReportBuy.Models;
using MailKit.Net.Smtp;
using MimeKit;
//using System.Net.Mail;

namespace GoogleReportBuy.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendOrderNotificationAsync(OrderViewModel order)
        {
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings");
                var adminEmail = emailSettings["AdminEmail"];
                var senderEmail = emailSettings["SenderEmail"];
                var senderPassword = emailSettings["SenderPassword"];
                var smtpServer = emailSettings["SmtpServer"];
                var smtpPort = int.Parse(emailSettings["SmtpPort"] ?? "587");

                // 驗證設定是否完整
                if (string.IsNullOrEmpty(senderEmail) || string.IsNullOrEmpty(senderPassword))
                {
                    _logger.LogError("EmailSettings 設定不完整：SenderEmail 或 SenderPassword 為空");
                    return false;
                }

                _logger.LogInformation("準備發送郵件到 {AdminEmail}，使用 {SenderEmail}", adminEmail, senderEmail);

                // 建立郵件內容
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("代購系統", senderEmail));
                message.To.Add(new MailboxAddress("管理員", adminEmail));
                message.Subject = $"【新訂單通知】{order.CustomerName} - {DateTime.Now:yyyy/MM/dd HH:mm}";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = GenerateOrderEmailHtml(order);
                message.Body = bodyBuilder.ToMessageBody();

                // 發送郵件
                using var client = new SmtpClient();

                // 設定超時時間
                client.Timeout = 30000; // 30秒

                _logger.LogInformation("正在連接 SMTP 伺服器 {Server}:{Port}", smtpServer, smtpPort);
                await client.ConnectAsync(smtpServer, smtpPort, MailKit.Security.SecureSocketOptions.StartTls);

                _logger.LogInformation("正在進行 SMTP 認證...");
                await client.AuthenticateAsync(senderEmail, senderPassword);

                _logger.LogInformation("正在發送郵件...");
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("訂單通知郵件已成功發送給管理員");

                // 發送確認信給顧客
                await SendCustomerConfirmationAsync(order, senderEmail, senderPassword, smtpServer, smtpPort);

                return true;
            }
            catch (MailKit.Security.AuthenticationException authEx)
            {
                _logger.LogError(authEx, "SMTP 認證失敗，請檢查 SenderEmail 和 SenderPassword 是否正確");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "發送郵件時發生錯誤: {Message}", ex.Message);
                return false;
            }
        }

        private async Task SendCustomerConfirmationAsync(OrderViewModel order, string senderEmail, string senderPassword, string smtpServer, int smtpPort)
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("代購系統", senderEmail));
                message.To.Add(new MailboxAddress(order.CustomerName, order.Email));
                message.Subject = $"【訂單確認】感謝您的訂購！";

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = GenerateCustomerEmailHtml(order);

                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                await client.ConnectAsync(smtpServer, smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(senderEmail, senderPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("訂單確認郵件已發送給顧客: {Email}", order.Email);
            }

            private string GenerateOrderEmailHtml(OrderViewModel order)
            {
                var itemsHtml = string.Join("", order.CartItems.Select(item => $@"
                <tr>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd;'>{item.ProductName}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: center;'>{item.Quantity}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: right;'>NT$ {item.Price:N0}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: right;'>NT$ {item.Subtotal:N0}</td>
                </tr>"));

                return $@"
            <html>
            <body style='font-family: Arial, sans-serif; padding: 20px;'>
                <h2 style='color: #333;'>📦 新訂單通知</h2>
                <div style='background: #f5f5f5; padding: 20px; border-radius: 10px; margin: 20px 0;'>
                    <h3>👤 顧客資訊</h3>
                    <p><strong>姓名：</strong>{order.CustomerName}</p>
                    <p><strong>電子郵件：</strong>{order.Email}</p>
                    <p><strong>電話：</strong>{order.Phone}</p>
                    <p><strong>地址：</strong>{order.Address}</p>
                    <p><strong>備註：</strong>{order.Notes ?? "無"}</p>
                </div>
                
                <h3>🛒 訂購商品</h3>
                <table style='width: 100%; border-collapse: collapse;'>
                    <thead>
                        <tr style='background: #007bff; color: white;'>
                            <th style='padding: 10px; text-align: left;'>商品名稱</th>
                            <th style='padding: 10px; text-align: center;'>數量</th>
                            <th style='padding: 10px; text-align: right;'>單價</th>
                            <th style='padding: 10px; text-align: right;'>小計</th>
                        </tr>
                    </thead>
                    <tbody>
                        {itemsHtml}
                    </tbody>
                    <tfoot>
                        <tr style='background: #f8f9fa;'>
                            <td colspan='3' style='padding: 15px; text-align: right; font-weight: bold;'>總計：</td>
                            <td style='padding: 15px; text-align: right; font-weight: bold; color: #dc3545;'>NT$ {order.TotalAmount:N0}</td>
                        </tr>
                    </tfoot>
                </table>
                
                <p style='margin-top: 20px; color: #666;'>訂單時間：{DateTime.Now:yyyy/MM/dd HH:mm:ss}</p>
            </body>
            </html>";
            }

            private string GenerateCustomerEmailHtml(OrderViewModel order)
            {
                var itemsHtml = string.Join("", order.CartItems.Select(item => $@"
                <tr>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd;'>{item.ProductName}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: center;'>{item.Quantity}</td>
                    <td style='padding: 10px; border-bottom: 1px solid #ddd; text-align: right;'>NT$ {item.Subtotal:N0}</td>
                </tr>"));

                return $@"
            <html>
            <body style='font-family: Arial, sans-serif; padding: 20px;'>
                <h2 style='color: #28a745;'>✅ 感謝您的訂購！</h2>
                <p>親愛的 {order.CustomerName} 您好：</p>
                <p>我們已收到您的訂單，以下是您的訂購明細：</p>
                
                <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
                    <thead>
                        <tr style='background: #28a745; color: white;'>
                            <th style='padding: 10px; text-align: left;'>商品名稱</th>
                            <th style='padding: 10px; text-align: center;'>數量</th>
                            <th style='padding: 10px; text-align: right;'>小計</th>
                        </tr>
                    </thead>
                    <tbody>
                        {itemsHtml}
                    </tbody>
                    <tfoot>
                        <tr style='background: #f8f9fa;'>
                            <td colspan='2' style='padding: 15px; text-align: right; font-weight: bold;'>總計：</td>
                            <td style='padding: 15px; text-align: right; font-weight: bold; color: #dc3545;'>NT$ {order.TotalAmount:N0}</td>
                        </tr>
                    </tfoot>
                </table>
                
                <div style='background: #fff3cd; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                    <p style='margin: 0;'><strong>📍 收件地址：</strong>{order.Address}</p>
                </div>
                
                <p>我們會盡快為您處理訂單，如有任何問題請回覆此郵件。</p>
                <p>感謝您的支持！</p>
                
                <hr style='margin: 20px 0;'>
                <p style='color: #666; font-size: 12px;'>此為系統自動發送的郵件，請勿直接回覆。</p>
            </body>
            </html>";
        }
    }
}


