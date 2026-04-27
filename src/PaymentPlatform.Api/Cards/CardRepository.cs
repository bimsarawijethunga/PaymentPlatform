using Microsoft.EntityFrameworkCore;

namespace PaymentPlatform.Api.Cards;

public class CardRepository(AppDbContext context)
{
    private readonly AppDbContext _context = context;

    public async Task CreateAsync(Card card, CancellationToken ct = default)
    {
        _context.Cards.Add(card);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<Card?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Cards
            .Include(c => c.Transactions)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }
}

