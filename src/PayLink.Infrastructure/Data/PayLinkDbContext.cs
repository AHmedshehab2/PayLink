
using Microsoft.EntityFrameworkCore;

namespace PayLink.Infrastructure.Data;

public class PayLinkDbContext : DbContext
{
    public PayLinkDbContext(
        DbContextOptions<PayLinkDbContext> options)
        : base(options)
    {
    }
}
