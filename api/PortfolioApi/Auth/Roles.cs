namespace PortfolioApi.Auth;

// Rolnamen op één plek.
public static class Roles
{
    public const string Gast = "Gast";
    public const string Editor = "Editor";
    public const string Admin = "Admin";

    public static readonly string[] Alle = [Gast, Editor, Admin];
}

public static class Policies
{
    // Editor en Admin
    public const string Schrijven = "Schrijven";

    // Alleen Admin
    public const string Beheer = "Beheer";
}
