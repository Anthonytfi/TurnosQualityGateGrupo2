using Turnos.Domain.Enums;
using Turnos.Domain.Exceptions;

namespace Turnos.Domain.Entities;

public class Turno
{
    public int Id { get; private set; }
    public string ClienteCedula { get; private set; }
    public DateOnly Fecha { get; private set; }
    public TimeOnly Hora { get; private set; }
    public EstadoTurno Estado { get; private set; }

    //Constructor protegido para EF Core
    protected Turno()
    {
        ClienteCedula = null!;
    }

    public Turno(string clienteCedula, DateOnly fecha, TimeOnly hora)
    {
        if (string.IsNullOrWhiteSpace(clienteCedula))
            throw new DomainException("La cédula del cliente no puede estar vacía.");

        if (clienteCedula.Length < 10)
            throw new DomainException("La cédula del cliente debe tener al menos 10 caracteres.");

        ClienteCedula = clienteCedula;
        Fecha = fecha;
        Hora = hora;
        Estado = EstadoTurno.Pendiente;
    }

    public void Confirmar()
    {
        if (Estado != EstadoTurno.Pendiente)
            throw new DomainException("Solo se puede confirmar un turno en estado Pendiente.");

        Estado = EstadoTurno.Confirmado;
    }

    public void Cancelar()
    {
        if (Estado == EstadoTurno.Cancelado)
            throw new DomainException("El turno ya se encuentra cancelado.");

        Estado = EstadoTurno.Cancelado;
    }
    
}
