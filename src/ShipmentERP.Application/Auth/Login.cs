using FluentValidation;
using MediatR;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;

namespace ShipmentERP.Application.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResult>;

internal sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

internal sealed class LoginHandler : IRequestHandler<LoginCommand, AuthResult>
{
    private readonly IIdentityService _identity;

    public LoginHandler(IIdentityService identity) => _identity = identity;

    public async Task<AuthResult> Handle(LoginCommand request, CancellationToken cancellationToken) =>
        await _identity.LoginAsync(request.Email, request.Password, cancellationToken)
        ?? throw new AuthenticationFailedException();
}
