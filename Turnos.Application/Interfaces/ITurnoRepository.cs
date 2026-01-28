using Turnos.Domain.Entities;

namespace Turnos.Application.Interfaces;

public interface ITurnoRepository
{
    Task<bool> ExistsAsync(string cedula, DateOnly fecha, TimeOnly hora);
    Task AddAsync(Turno turno);
    Task<Turno?> GetByIdAsync(int id);
    Task UpdateAsync(Turno turno);
}