namespace CAPNEXAAPI.Utils;

public static class SecurityIdentifierMasker
{
    public static string? MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var value = email.Trim();
        var separator = value.LastIndexOf('@');
        if (separator <= 0 || separator == value.Length - 1)
            return $"{value[0]}***";

        return $"{value[0]}***@{value[(separator + 1)..]}";
    }
}
