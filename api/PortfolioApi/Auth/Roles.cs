namespace PortfolioApi.Auth;

// De drie rollen van de API op één plek, zodat er nergens een typfout in een rolnaam kan sluipen.
public static class Roles
{
    public const string Gast = "Gast";
    public const string Editor = "Editor";
    public const string Admin = "Admin";

    public static readonly string[] Alle = [Gast, Editor, Admin];
}

// Autorisatieregels (policies) die de controllers gebruiken.
public static class Policies
{
    // Aanmaken, wijzigen en verwijderen van projecten en blogposts.
    // Editor én Admin staan hier expliciet in: Admin krijgt deze rechten dus niet "vanzelf".
    public const string Schrijven = "Schrijven";

    // Beheerroutes (rollen toekennen): alleen Admin.
    public const string Beheer = "Beheer";
}
