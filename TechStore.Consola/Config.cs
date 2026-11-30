namespace TechStore.Consola;

public static class Config
{
    // Cambia "." por tu instancia (ej. .\SQLEXPRESS) o define la variable TECHSTORE_SERVER.
    static string Server => Environment.GetEnvironmentVariable("TECHSTORE_SERVER") ?? ".";
    public static string CadenaAdo => $"Server={Server};Database=TechStoreDB;Trusted_Connection=True;TrustServerCertificate=True;";
    public static string CadenaEf => $"Server={Server};Database=TechStoreDB_EF;Trusted_Connection=True;TrustServerCertificate=True;";
}
