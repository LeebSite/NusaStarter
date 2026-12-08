using NusaStarter.Application.Common.Interfaces;
using NusaStarter.Application.Common.Models;
using NusaStarter.Domain.Identity;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace NusaStarter.Application.Features.Auth;

public record LoginCommand(string Email, string Password) : IRequest<Result<AuthResponse>>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<AuthResponse>>
{
    private readonly UserManager<AppUser> _users;
    private readonly ITokenService _tokens;
    private readonly IAppDbContext _db;
    private readonly IDateTimeService _clock;

    public LoginCommandHandler(UserManager<AppUser> users, ITokenService tokens, IAppDbContext db, IDateTimeService clock)
    {
        _users = users;
        _tokens = tokens;
        _db = db;
        _clock = clock;
    }

    public async Task<Result<AuthResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Result<AuthResponse>.Failure(Error.Unauthorized("Email atau password salah."));
        }

        var valid = await _users.CheckPasswordAsync(user, request.Password);
        if (!valid)
        {
            return Result<AuthResponse>.Failure(Error.Unauthorized("Email atau password salah."));
        }

        var roles = await _users.GetRolesAsync(user);
        var permissions = await _db.RolePermissions
            .Include(rp => rp.Role)
            .Include(rp => rp.Permission)
            .Where(rp => roles.Contains(rp.Role.Name!))
            .Select(rp => rp.Permission.Key)
            .Distinct()
            .ToListAsync(cancellationToken);

        var accessToken = _tokens.GenerateAccessToken(user, roles, permissions);
        var refreshToken = _tokens.GenerateRefreshToken(user.Id);
        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<AuthResponse>.Success(new AuthResponse(
            accessToken, refreshToken.Token, _clock.UtcNow.AddMinutes(15),
            user.Id, user.FullName, user.Email!, roles.ToList()));
    }
}
