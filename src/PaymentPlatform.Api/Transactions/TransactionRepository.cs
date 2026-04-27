using Microsoft.EntityFrameworkCore;

namespace PaymentPlatform.Api.Transactions;

public class TransactionRepository(AppDbContext context)
{
    private readonly AppDbContext _context = context;

    public async Task CreateAsync(Transaction transaction, CancellationToken ct = default)
    {
        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Transactions.FirstOrDefaultAsync(t => t.Id == id, ct);
    }
}

