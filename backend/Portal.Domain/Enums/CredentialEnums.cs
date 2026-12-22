namespace Portal.Domain.Enums;

public enum CredentialLinkKind
{
    Request = 1,
    Share = 2,
}

public enum CredentialAuthMode
{
    Otp = 1,
    Passcode = 2,
    None = 3,
}

public enum CredentialFieldType
{
    Text = 1,
    Multiline = 2,
    Secret = 3,
    Number = 4,
    Email = 5,
    Url = 6,
    PublicKey = 7,
    PrivateKey = 8,
    File = 9,
    Choice = 10,
    Json = 11,
}

public enum CredentialNumberFormat
{
    Integer = 1,
    Decimal = 2,
}

public enum CredentialTemplateUsage
{
    Both = 1,
    Request = 2,
    Share = 3,
}
