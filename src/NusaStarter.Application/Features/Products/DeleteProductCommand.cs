using MediatR;
using Microsoft.EntityFrameworkCore;
using NusaStarter.Application.Common.Interfaces;
using NusaStarter.Application.Common.Models;

namespace NusaStarter.Application.Features.Products;

public record DeleteProductCommand(Guid Id) : IRequest<Result>;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, Result>
{
    private readonly IAppDbContext _db;
    private readonly ICacheService _cache;
    private readonly IDateTimeService _clock;

    public DeleteProductCommandHandler(IAppDbContext db, IDateTimeService clock, ICacheService cache)
    {
        _db = db;
        _clock = clock;
        _cache = cache;
    }

    public async Task<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product is null)
        {
            return Result.Failure(Error.NotFound("Produk tidak ditemukan."));
        }

        // Soft delete: query filter di DbContext menyembunyikan data ini.
        product.IsDeleted = true;
        product.DeletedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByPrefixAsync("products:list:", cancellationToken);
        return Result.Success();
    }
}
