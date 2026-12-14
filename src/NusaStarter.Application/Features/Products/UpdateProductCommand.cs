using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NusaStarter.Application.Common.Interfaces;
using NusaStarter.Application.Common.Models;

namespace NusaStarter.Application.Features.Products;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    bool IsAvailable) : IRequest<Result<ProductDto>>;

public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
    }
}

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, Result<ProductDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICacheService _cache;

    public UpdateProductCommandHandler(IAppDbContext db, ICacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<Result<ProductDto>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product is null)
        {
            return Result<ProductDto>.Failure(Error.NotFound("Produk tidak ditemukan."));
        }

        product.Name = request.Name;
        product.Description = request.Description;
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.IsAvailable = request.IsAvailable;

        await _db.SaveChangesAsync(cancellationToken);
        await _cache.RemoveByPrefixAsync("products:list:", cancellationToken);
        return Result<ProductDto>.Success(ProductDto.From(product));
    }
}
