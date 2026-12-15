using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NusaStarter.Application.Common.Interfaces;
using NusaStarter.Application.Common.Models;
using NusaStarter.Domain.Identity;

namespace NusaStarter.Application.Features.Auth;

public record ResendConfirmationEmailCommand(string Email) : IRequest<Result>;

public class ResendConfirmationEmailCommandValidator : AbstractValidator<ResendConfirmationEmailCommand>
{
    public ResendConfirmationEmailCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

public record ConfirmEmailCommand(string Email, string Token) : IRequest<Result>;

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Token).NotEmpty();
    }
}

public record ForgotPasswordCommand(string Email) : IRequest<Result>;

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

public record ResetPasswordCommand(string Email, string Token, string NewPassword) : IRequest<Result>;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(100);
    }
}

// Helper kecil supaya handler di file ini tidak mengulang
// pembuatan isi email dan penanganan error pengiriman.
internal static class AuthEmailHelper
{
    public static string BuildBody(IConfiguration config, string path, string email, string token, string intro)
    {
        var baseUrl = config["App:BaseUrl"]?.TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            var link = $"{baseUrl}/{path}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
            return $"<p>{intro}</p><p><a href=\"{link}\">Klik tautan ini untuk melanjutkan</a></p>";
        }

        return $"<p>{intro}</p><p>Token: {token}</p>";
    }

    public static async Task TrySendAsync(
        IEmailService email, ILogger logger, string to, string subject, string body, CancellationToken ct)
    {
        try
        {
            await email.SendAsync(to, subject, body, ct);
        }
        catch (Exception ex)
        {
            // Respons ke client tetap generik. Error email cukup di log.
            logger.LogWarning(ex, "Gagal mengirim email auth ke {Email}.", to);
        }
    }
}

public class ResendConfirmationEmailCommandHandler : IRequestHandler<ResendConfirmationEmailCommand, Result>
{
    private readonly UserManager<AppUser> _users;
    private readonly IEmailService _email;
    private readonly IConfiguration _config;
    private readonly ILogger<ResendConfirmationEmailCommandHandler> _logger;

    public ResendConfirmationEmailCommandHandler(
        UserManager<AppUser> users, IEmailService email, IConfiguration config,
        ILogger<ResendConfirmationEmailCommandHandler> logger)
    {
        _users = users;
        _email = email;
        _config = config;
        _logger = logger;
    }

    public async Task<Result> Handle(ResendConfirmationEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is not null && !user.EmailConfirmed)
        {
            var token = await _users.GenerateEmailConfirmationTokenAsync(user);
            var body = AuthEmailHelper.BuildBody(
                _config, "confirm-email", request.Email, token, "Konfirmasi email akun NusaStarter kamu.");
            await AuthEmailHelper.TrySendAsync(
                _email, _logger, request.Email, "Konfirmasi email NusaStarter", body, cancellationToken);
        }

        // Selalu sukses supaya tidak membocorkan email terdaftar atau tidak.
        return Result.Success();
    }
}

public class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand, Result>
{
    private readonly UserManager<AppUser> _users;

    public ConfirmEmailCommandHandler(UserManager<AppUser> users)
    {
        _users = users;
    }

    public async Task<Result> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Result.Failure(Error.Validation("Token konfirmasi tidak valid."));
        }

        var result = await _users.ConfirmEmailAsync(user, request.Token);
        return result.Succeeded
            ? Result.Success()
            : Result.Failure(Error.Validation("Token konfirmasi tidak valid."));
    }
}

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, Result>
{
    private readonly UserManager<AppUser> _users;
    private readonly IEmailService _email;
    private readonly IConfiguration _config;
    private readonly ILogger<ForgotPasswordCommandHandler> _logger;

    public ForgotPasswordCommandHandler(
        UserManager<AppUser> users, IEmailService email, IConfiguration config,
        ILogger<ForgotPasswordCommandHandler> logger)
    {
        _users = users;
        _email = email;
        _config = config;
        _logger = logger;
    }

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is not null)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var body = AuthEmailHelper.BuildBody(
                _config, "reset-password", request.Email, token, "Atur ulang password akun NusaStarter kamu.");
            await AuthEmailHelper.TrySendAsync(
                _email, _logger, request.Email, "Reset password NusaStarter", body, cancellationToken);
        }

        return Result.Success();
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, Result>
{
    private readonly UserManager<AppUser> _users;

    public ResetPasswordCommandHandler(UserManager<AppUser> users)
    {
        _users = users;
    }

    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Result.Failure(Error.Validation("Token reset password tidak valid."));
        }

        var result = await _users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        return result.Succeeded
            ? Result.Success()
            : Result.Failure(Error.Validation("Token reset password tidak valid atau password baru tidak memenuhi syarat."));
    }
}
