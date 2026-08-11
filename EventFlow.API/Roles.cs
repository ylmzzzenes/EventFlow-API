namespace EventFlow.API;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Organizer = "Organizer";
    public const string User = "User";

    public static readonly string[] All = [Admin, Organizer, User];
}
