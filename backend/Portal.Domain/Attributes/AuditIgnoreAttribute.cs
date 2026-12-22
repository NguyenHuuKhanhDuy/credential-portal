namespace Portal.Domain.Attributes;

/// <summary>Properties never written to the audit log (password hash, security stamp, tokens, 2FA secrets).</summary>
[AttributeUsage(AttributeTargets.Property)]
public class AuditIgnoreAttribute : Attribute;
