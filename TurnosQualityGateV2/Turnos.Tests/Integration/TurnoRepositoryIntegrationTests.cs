using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Turnos.Domain.Entities;
using Turnos.Domain.Enums;
using Turnos.Infrastructure.Persistence;
using Turnos.Infrastructure.Repositories;
using Turnos.Tests.TestHelpers;

namespace Turnos.Tests.Integration;

[TestClass]
public class TurnoRepositoryIntegrationTests
{
    private TurnosDbContext _db = null!;
    private SqliteConnection _conn = null!;
    private TurnoRepository _repo = null!;

    [TestInitialize]
    public void Setup()
    {
        // Crea una DB nueva y limpia antes de CADA prueba
        (_db, _conn) = DbContextFactory.CreateInMemory();
        _repo = new TurnoRepository(_db);
    }

    [TestCleanup]
    public void Teardown()
    {
        _conn.Close();
        _db.Dispose();
    }

    [TestMethod] // 1. Guardar y Recuperar
    public async Task Add_And_GetById_ShouldWork()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        await _repo.AddAsync(turno);
        
        // Limpiamos la memoria de EF para obligarlo a leer de la "BD"
        _db.ChangeTracker.Clear();

        var guardado = await _repo.GetByIdAsync(turno.Id);
        guardado.Should().NotBeNull();
        guardado!.ClienteCedula.Should().Be("1234567890");
    }

    [TestMethod] // 2. Exists false si está vacía
    public async Task ExistsAsync_WhenEmpty_ShouldReturnFalse()
    {
        var exists = await _repo.ExistsAsync("9999999999", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        exists.Should().BeFalse();
    }

    [TestMethod] // 3. Exists true si ya existe
    public async Task ExistsAsync_WhenAdded_ShouldReturnTrue()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        await _repo.AddAsync(turno);

        var exists = await _repo.ExistsAsync("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        exists.Should().BeTrue();
    }

    [TestMethod] // 4. Update guarda cambios de estado
    public async Task UpdateAsync_ShouldPersistChanges()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        await _repo.AddAsync(turno);

        turno.Confirmar();
        await _repo.UpdateAsync(turno);
        _db.ChangeTracker.Clear();

        var actualizado = await _repo.GetByIdAsync(turno.Id);
        actualizado!.Estado.Should().Be(EstadoTurno.Confirmado);
    }

    [TestMethod] // 5. Restricción Unique (No duplicados)
    public async Task Add_Duplicate_ShouldThrowException()
    {
        var turno1 = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        var turno2 = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));

        await _repo.AddAsync(turno1);

        // Intentar guardar el segundo idéntico debe fallar por el Index
        Func<Task> act = async () => await _repo.AddAsync(turno2);
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [TestMethod] // 6. Contar registros
    public async Task Add_Multiple_ShouldCountCorrectly()
    {
        await _repo.AddAsync(new Turno("1111111111", new DateOnly(2025, 1, 1), new TimeOnly(10, 0)));
        await _repo.AddAsync(new Turno("2222222222", new DateOnly(2025, 1, 1), new TimeOnly(11, 0)));

        var count = await _db.Turnos.CountAsync();
        count.Should().Be(2);
    }

    [TestMethod] // 7. GetById inexistente devuelve null
    public async Task GetById_NonExistent_ShouldReturnNull()
    {
        var result = await _repo.GetByIdAsync(999);
        result.Should().BeNull();
    }

    [TestMethod] // 8. Enum se guarda como string ("Pendiente")
    public async Task Estado_ShouldPersistAsString()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        await _repo.AddAsync(turno);

        // Consulta SQL pura para verificar la columna texto
        var estadoString = await _db.Database
            .SqlQueryRaw<string>("SELECT Estado AS Value FROM Turnos WHERE Id = {0}", turno.Id)
            .FirstOrDefaultAsync();

        estadoString.Should().Be("Pendiente");
    }

    [TestMethod] // 9. Fecha y Hora se guardan bien
    public async Task FechaHora_ShouldStoreCorrectly()
    {
        var fecha = new DateOnly(2025, 12, 31);
        var hora = new TimeOnly(23, 59);
        var turno = new Turno("1234567890", fecha, hora);

        await _repo.AddAsync(turno);
        _db.ChangeTracker.Clear();

        var guardado = await _repo.GetByIdAsync(turno.Id);
        guardado!.Fecha.Should().Be(fecha);
        guardado!.Hora.Should().Be(hora);
    }

    [TestMethod] // 10. Aislamiento (DB empieza vacía)
    public async Task Isolation_Check()
    {
        var count = await _db.Turnos.CountAsync();
        count.Should().Be(0);
    }
}