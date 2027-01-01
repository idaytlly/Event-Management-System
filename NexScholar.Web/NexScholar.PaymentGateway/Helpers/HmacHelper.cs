using System.Security.Cryptography;
using System.Text;

namespace NexScholar.PaymentGateway.Helpers
{
    public static class HmacHelper
    {
        //generate signature 
        public static string ComputeSignature(string payload, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
