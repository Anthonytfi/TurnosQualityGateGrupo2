using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Turnos.Infrastructure.Persistence;

namespace Turnos.Tests.TestHelpers;

public static class DbContextFactory
{
    public static (TurnosDbContext db, SqliteConnection conn) CreateInMemory()
    {
        // 1. Crear conexión a memoria
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();

        // 2. Configurar EF para usar esa conexión
        var options = new DbContextOptionsBuilder<TurnosDbContext>()
            .UseSqlite(conn)
            .Options;

        // 3. Crear la base de datos (tablas)
        var db = new TurnosDbContext(options);
        db.Database.EnsureCreated();

        return (db, conn);
    }
}