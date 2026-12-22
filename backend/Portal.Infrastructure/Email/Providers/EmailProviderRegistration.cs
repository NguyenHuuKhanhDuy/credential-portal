using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Email.Providers;

public static class EmailProviderRegistration
{
    /// <summary>Registers every provider; the one named by Email:Provider becomes IEmailSender.</summary>
    public static IServiceCollection AddEmailProviders(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();
        services.AddScoped<LoggingEmailSender>();
        services.AddScoped<SmtpEmailSender>();
        services.AddHttpClient<ResendEmailSender>();
        services.AddHttpClient<SendGridEmailSender>();
        services.AddHttpClient<MailgunEmailSender>();
        services.AddHttpClient<BrevoEmailSender>();
        services.AddHttpClient<PostmarkEmailSender>();
        services.AddScoped<IEmailSender>(sp =>
        {
            var provider = sp.GetRequiredService<IOptions<EmailOptions>>().Value.Provider;
            switch (provider)
            {
                case EmailProvider.Smtp:
                    return sp.GetRequiredService<SmtpEmailSender>();
                case EmailProvider.Resend:
                    return sp.GetRequiredService<ResendEmailSender>();
                case EmailProvider.SendGrid:
                    return sp.GetRequiredService<SendGridEmailSender>();
                case EmailProvider.Mailgun:
                    return sp.GetRequiredService<MailgunEmailSender>();
                case EmailProvider.Brevo:
                    return sp.GetRequiredService<BrevoEmailSender>();
                case EmailProvider.Postmark:
                    return sp.GetRequiredService<PostmarkEmailSender>();
                default:
                    return sp.GetRequiredService<LoggingEmailSender>();
            }
        });
        return services;
    }
}

/// <summary>Fails the start when a provider is chosen but its secret is missing, so a bad setup is never discovered by a lost mail.</summary>
public class EmailOptionsValidator : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        if (options.Provider == EmailProvider.Logging)
        {
            return ValidateOptionsResult.Success;
        }

        if (string.IsNullOrWhiteSpace(options.From))
        {
            return ValidateOptionsResult.Fail("Email:From must be set when a mail provider is chosen.");
        }

        var missing = MissingSetting(options);
        if (missing is not null)
        {
            return ValidateOptionsResult.Fail($"Email:Provider is {options.Provider} but {missing} is not set (use the environment variable, e.g. {missing.Replace(":", "__")}).");
        }

        return ValidateOptionsResult.Success;
    }

    private static string? MissingSetting(EmailOptions options)
    {
        switch (options.Provider)
        {
            case EmailProvider.Smtp:
                return string.IsNullOrWhiteSpace(options.Smtp.Host) ? "Email:Smtp:Host" : null;
            case EmailProvider.Resend:
                return string.IsNullOrWhiteSpace(options.Resend.ApiKey) ? "Email:Resend:ApiKey" : null;
            case EmailProvider.SendGrid:
                return string.IsNullOrWhiteSpace(options.SendGrid.ApiKey) ? "Email:SendGrid:ApiKey" : null;
            case EmailProvider.Brevo:
                return string.IsNullOrWhiteSpace(options.Brevo.ApiKey) ? "Email:Brevo:ApiKey" : null;
            case EmailProvider.Postmark:
                return string.IsNullOrWhiteSpace(options.Postmark.ApiKey) ? "Email:Postmark:ApiKey" : null;
            case EmailProvider.Mailgun:
                if (string.IsNullOrWhiteSpace(options.Mailgun.ApiKey))
                {
                    return "Email:Mailgun:ApiKey";
                }

                return string.IsNullOrWhiteSpace(options.Mailgun.Domain) ? "Email:Mailgun:Domain" : null;
            default:
                return null;
        }
    }
}
