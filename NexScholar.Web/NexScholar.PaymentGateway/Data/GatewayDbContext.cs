using Microsoft.EntityFrameworkCore;
using NexScholar.PaymentGateway.Models;

namespace NexScholar.PaymentGateway.Data
{
    public class GatewayDbContext : DbContext
    {
        public GatewayDbContext(DbContextOptions<GatewayDbContext> options) : base(options) { }

        public DbSet<GatewayTransaction> GatewayTransactions { get; set; }
    }
}
