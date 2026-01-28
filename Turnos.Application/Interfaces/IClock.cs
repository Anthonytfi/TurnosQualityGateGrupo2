namespace Turnos.Application.Interfaces;

public interface IClock
{
    DateOnly Today { get; }
}