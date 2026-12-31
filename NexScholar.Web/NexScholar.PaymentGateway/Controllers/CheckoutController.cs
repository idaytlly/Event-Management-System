using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexScholar.PaymentGateway.Data;
using NexScholar.PaymentGateway.Helpers;
using NexScholar.PaymentGateway.Models;
using System.Text;
using System.Text.Json;

namespace NexScholar.PaymentGateway.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly GatewayDbContext _db;
        private readonly IConfiguration _config;
        private readonly HttpClient _http;

        public CheckoutController(GatewayDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
            _http = new HttpClient();
        }

        //GET: /checkout?bookingRef=BK-001&amountSen=5000&currency=MYR
        [HttpGet("/checkout")]
        public IActionResult Index(string bookingRef = "BK-TEST", int amountSen = 5000, string currency = "MYR", string? returnUrl = null)
        {
            var tx = new GatewayTransaction
            {
                BookingRef = bookingRef ?? "BK-TEST",
                AmountSen = amountSen,
                Currency = currency,
                Status = "Pending"
            };
            ViewBag.ReturnUrl = returnUrl;
            return View(tx);
        }

        //POST: /checkout/pay
        [HttpPost("/checkout/pay")]
        public async Task<IActionResult> Pay(string bookingRef, int amountSen, string currency, string outcome, string? returnUrl = null)
        {
            var tx = new GatewayTransaction
            {
                TransactionID = Guid.NewGuid().ToString("N"),
                BookingRef = bookingRef,
                AmountSen = amountSen,
                Currency = currency,
                Status = outcome, // success, declined, failed 
                CreatedAt = DateTime.UtcNow
            };
            ViewBag.ReturnUrl = returnUrl;
            _db.GatewayTransactions.Add(tx);
            await _db.SaveChangesAsync();

            //send signed webhook to NexScholar.Web
            var webhookUrl = _config["GatewaySettings:MainAppWebhookUrl"];
            var secret = _config["GatewaySettings:WebhookSecret"] ?? string.Empty;

            var payloadObj = new
            {
                gatewayEventId = Guid.NewGuid().ToString("N"),
                gatewayPaymentId = tx.TransactionID,
                bookingRef = tx.BookingRef,
                amountSen = tx.AmountSen,
                currency = tx.Currency,
                status = tx.Status,
                timestamp = tx.CreatedAt,
            };

            var json = JsonSerializer.Serialize(payloadObj);
            var signature = HmacHelper.ComputeSignature(json, secret);

            bool webhookSent = false;
            string webhookMessage = "";

            if (!string.IsNullOrWhiteSpace(webhookUrl))
            {
                try
                {
                    var req = new HttpRequestMessage(HttpMethod.Post, webhookUrl)
                    {
                        Content = new StringContent(json, Encoding.UTF8, "application/json")
                    };
                    req.Headers.Add("X-Gateway-Signature", signature);

                    var resp = await _http.SendAsync(req);
                    webhookSent = resp.IsSuccessStatusCode;
                    webhookMessage = $"HTTP {(int)resp.StatusCode}";
                }
                catch (Exception ex)
                {
                    webhookMessage = $"Webhook not reached yet (expected if main app isn't running): {ex.Message}";
                }
            }

            ViewBag.WebhookSent = webhookSent;
            ViewBag.WebhookMessage = webhookMessage;
            ViewBag.Signature = signature;
            return View("Result", tx);
        }

        //POST: /api/refunds 
        [HttpPost("/api/refunds")]
        public async Task<IActionResult> Refund([FromBody] RefundRequest? request)
        {
            if(request == null || string.IsNullOrWhiteSpace(request.TransactionID))
            {
                return BadRequest(new { error = "TransactionID is required." });
            }

            var tx = await _db.GatewayTransactions.FirstOrDefaultAsync(t => t.TransactionID == request.TransactionID);

            if (tx == null)
                return NotFound(new { error = "Transaction not found" });

            if (tx.Status == "Refunded")
            {
                return Conflict(new { error = "Transaction has already been refunded." });
            }

            tx.Status = "Refunded";
            await _db.SaveChangesAsync();

            var gatewayRefundId = Guid.NewGuid().ToString("N");

            return Ok(new
            {
                gatewayRefundId = Guid.NewGuid().ToString("N"),
                gatewayPaymentId = tx.TransactionID,
                bookingRef = tx.BookingRef, 
                amountSen = tx.AmountSen,
                currency = tx.Currency,
                status = tx.Status,
                refundedAt = DateTime.UtcNow
            });
        }
    }

    public class RefundRequest
    {
        public string TransactionID { get; set; } = string.Empty;
    }
}
