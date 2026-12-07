namespace VetKlinik.Models;

// Sistemdeki rol adları tek bir yerde tutulur; böylece her yerde aynı yazım kullanılır.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    // [Authorize(Roles = ...)] içinde birden fazla rol virgülle yazılır.
    public const string AdminVeyaVeteriner = Admin + "," + Veteriner;
}
