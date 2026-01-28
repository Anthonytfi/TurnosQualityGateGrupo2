using Turnos.Application.Interfaces;
using Turnos.Domain.Entities;
using Turnos.Domain.Exceptions;

namespace Turnos.Application.Services;

public class TurnoService
{
    private readonly ITurnoRepository _repo;
    private readonly IClock _clock;

    public TurnoService(ITurnoRepository repo, IClock clock)
    {
        _repo = repo;
        _clock = clock;
    }

    public async Task<Turno> CrearTurnoAsync(string cedula, DateOnly fecha, TimeOnly hora)
    {
        if (fecha < _clock.Today)
            throw new DomainException("No se puede reservar un turno en el pasado.");

        if (await _repo.ExistsAsync(cedula, fecha, hora))
            throw new DomainException("Ya existe un turno reservado para este cliente en esa fecha y hora.");

        var turno = new Turno(cedula, fecha, hora);
        await _repo.AddAsync(turno);
        return turno;
    }

    public async Task<Turno> ConfirmarAsync(int id)
    {
        var turno = await _repo.GetByIdAsync(id);
        if (turno == null) throw new DomainException("El turno no existe.");

        turno.Confirmar();
        await _repo.UpdateAsync(turno);
        return turno;
    }

    public async Task<Turno> CancelarAsync(int id)
    {
        var turno = await _repo.GetByIdAsync(id);
        if (turno == null) throw new DomainException("El turno no existe.");

        turno.Cancelar();
        await _repo.UpdateAsync(turno);
        return turno;
    }
}