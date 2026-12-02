namespace ShipmentERP.Application.Common.Exceptions;

public sealed class AuthenticationFailedException : Exception
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    public AuthenticationFailedException() : base(InvalidCredentialsMessage)
    {
    }
}
