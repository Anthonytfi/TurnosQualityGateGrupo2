using Microsoft.EntityFrameworkCore;
using Turnos.Application.Interfaces;
using Turnos.Domain.Entities;
using Turnos.Infrastructure.Persistence;

namespace Turnos.Infrastructure.Repositories;

public class TurnoRepository : ITurnoRepository
{
    private readonly TurnosDbContext _db;

    public TurnoRepository(TurnosDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsAsync(string cedula, DateOnly fecha, TimeOnly hora)
    {
        return _db.Turnos.AnyAsync(t =>
            t.ClienteCedula == cedula &&
            t.Fecha == fecha &&
            t.Hora == hora);
    }

    public async Task AddAsync(Turno turno)
    {
        _db.Turnos.Add(turno);
        await _db.SaveChangesAsync();
    }

    public async Task<Turno?> GetByIdAsync(int id)
    {
        return await _db.Turnos.FindAsync(id);
    }

    public async Task UpdateAsync(Turno turno)
    {
        _db.Turnos.Update(turno);
        await _db.SaveChangesAsync();
    }
}