namespace SkladControl.Core.Data;
/// <summary>Единая строка подключения к локальной базе склада.</summary>
public static class WarehouseConnection
{
    public const string Value = @"Server=(localdb)\MSSQLLocalDB;Database=SkladControlDB;Integrated Security=True;TrustServerCertificate=True;";
}
