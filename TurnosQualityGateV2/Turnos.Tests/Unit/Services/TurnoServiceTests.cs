using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Turnos.Application.Interfaces;
using Turnos.Application.Services;
using Turnos.Domain.Entities;
using Turnos.Domain.Enums;
using Turnos.Domain.Exceptions;

namespace Turnos.Tests.Unit.Services;

[TestClass]
public class TurnoServiceTests
{
    private Mock<ITurnoRepository> _repoMock = null!;
    private Mock<IClock> _clockMock = null!;
    private TurnoService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _repoMock = new Mock<ITurnoRepository>();
        _clockMock = new Mock<IClock>();
        _service = new TurnoService(_repoMock.Object, _clockMock.Object);
    }

    // ==========================================
    // 7.1 CrearTurnoAsync (8 pruebas ahora)
    // ==========================================

    [TestMethod] // 1. Cédula vacía
    public async Task CrearTurno_CedulaVacia_DebeLanzarExcepcion()
    {
        Func<Task> act = async () => await _service.CrearTurnoAsync("", new DateOnly(2025, 10, 20), new TimeOnly(10, 0));
        await act.Should().ThrowAsync<DomainException>().WithMessage("La cédula del cliente no puede estar vacía.");
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Turno>()), Times.Never);
    }

    [TestMethod] // 2. Cédula con solo espacios (NUEVA PARA COMPLETAR 15+)
    public async Task CrearTurno_CedulaEspacios_DebeLanzarExcepcion()
    {
        Func<Task> act = async () => await _service.CrearTurnoAsync("   ", new DateOnly(2025, 10, 20), new TimeOnly(10, 0));
        await act.Should().ThrowAsync<DomainException>().WithMessage("La cédula del cliente no puede estar vacía.");
    }

    [TestMethod] // 3. Cédula corta
    public async Task CrearTurno_CedulaCorta_DebeLanzarExcepcion()
    {
        Func<Task> act = async () => await _service.CrearTurnoAsync("123", new DateOnly(2025, 10, 20), new TimeOnly(10, 0));
        await act.Should().ThrowAsync<DomainException>().WithMessage("La cédula del cliente debe tener al menos 10 caracteres.");
    }

    [TestMethod] // 4. Fecha pasada
    public async Task CrearTurno_FechaPasada_DebeLanzarExcepcion()
    {
        var today = new DateOnly(2026, 1, 20);
        _clockMock.Setup(c => c.Today).Returns(today);
        var fechaPasada = today.AddDays(-1);

        Func<Task> act = async () => await _service.CrearTurnoAsync("1234567890", fechaPasada, new TimeOnly(10, 0));
        await act.Should().ThrowAsync<DomainException>().WithMessage("No se puede reservar un turno en el pasado.");
    }

    [TestMethod] // 5. Fecha es HOY (NUEVA PARA COMPLETAR 15+) -> Debe pasar (Borde)
    public async Task CrearTurno_FechaEsHoy_DebeGuardarse()
    {
        var today = new DateOnly(2025, 1, 1);
        _clockMock.Setup(c => c.Today).Returns(today);
        _repoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), today, It.IsAny<TimeOnly>())).ReturnsAsync(false);

        var result = await _service.CrearTurnoAsync("1234567890", today, new TimeOnly(10, 0));

        result.Fecha.Should().Be(today);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Turno>()), Times.Once);
    }

    [TestMethod] // 6. Turno duplicado
    public async Task CrearTurno_Duplicado_DebeLanzarExcepcion()
    {
        var today = new DateOnly(2025, 1, 1);
        _clockMock.Setup(c => c.Today).Returns(today);
        var fecha = today.AddDays(1);

        _repoMock.Setup(r => r.ExistsAsync("1234567890", fecha, It.IsAny<TimeOnly>())).ReturnsAsync(true);

        Func<Task> act = async () => await _service.CrearTurnoAsync("1234567890", fecha, new TimeOnly(10, 0));
        await act.Should().ThrowAsync<DomainException>();
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Turno>()), Times.Never);
    }

    [TestMethod] // 7. Turno válido -> Se agrega
    public async Task CrearTurno_Valido_DebeGuardarse()
    {
        var today = new DateOnly(2025, 1, 1);
        _clockMock.Setup(c => c.Today).Returns(today);
        _repoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<DateOnly>(), It.IsAny<TimeOnly>())).ReturnsAsync(false);

        var result = await _service.CrearTurnoAsync("1234567890", new DateOnly(2025, 2, 1), new TimeOnly(15, 0));

        result.Estado.Should().Be(EstadoTurno.Pendiente);
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Turno>()), Times.Once);
    }

    [TestMethod] // 8. Turno válido -> Datos coinciden
    public async Task CrearTurno_Valido_DatosDebenCoincidir()
    {
        _clockMock.Setup(c => c.Today).Returns(new DateOnly(2025, 1, 1));
        var fecha = new DateOnly(2025, 2, 1);
        var hora = new TimeOnly(14, 30);
        var cedula = "0987654321";

        var result = await _service.CrearTurnoAsync(cedula, fecha, hora);

        result.ClienteCedula.Should().Be(cedula);
        result.Fecha.Should().Be(fecha);
        result.Hora.Should().Be(hora);
    }

    // ==========================================
    // 7.2 ConfirmarAsync (4 pruebas)
    // ==========================================

    [TestMethod] // 9. Id no existe
    public async Task Confirmar_IdNoExiste_DebeLanzarExcepcion()
    {
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((Turno?)null);
        Func<Task> act = async () => await _service.ConfirmarAsync(1);
        await act.Should().ThrowAsync<DomainException>().WithMessage("El turno no existe.");
    }

    [TestMethod] // 10. Pendiente -> Confirmado
    public async Task Confirmar_EstadoPendiente_DebePasarAConfirmado()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(turno);

        var result = await _service.ConfirmarAsync(1);

        result.Estado.Should().Be(EstadoTurno.Confirmado);
        _repoMock.Verify(r => r.UpdateAsync(turno), Times.Once);
    }

    [TestMethod] // 11. Cancelado -> Excepción
    public async Task Confirmar_EstadoCancelado_DebeLanzarExcepcion()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        turno.Cancelar(); 
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(turno);

        Func<Task> act = async () => await _service.ConfirmarAsync(1);
        await act.Should().ThrowAsync<DomainException>().WithMessage("Solo se puede confirmar un turno en estado Pendiente.");
        _repoMock.Verify(r => r.UpdateAsync(It.IsAny<Turno>()), Times.Never);
    }

    [TestMethod] // 12. Confirmar dos veces
    public async Task Confirmar_YaConfirmado_DebeLanzarExcepcion()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        turno.Confirmar();
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(turno);

        Func<Task> act = async () => await _service.ConfirmarAsync(1);
        await act.Should().ThrowAsync<DomainException>();
    }

    // ==========================================
    // 7.3 CancelarAsync (4 pruebas)
    // ==========================================

    [TestMethod] // 13. Id no existe
    public async Task Cancelar_IdNoExiste_DebeLanzarExcepcion()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Turno?)null);
        Func<Task> act = async () => await _service.CancelarAsync(99);
        await act.Should().ThrowAsync<DomainException>();
    }

    [TestMethod] // 14. Pendiente -> Cancelado
    public async Task Cancelar_EstadoPendiente_DebeCancelar()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(turno);

        await _service.CancelarAsync(1);
        turno.Estado.Should().Be(EstadoTurno.Cancelado);
        _repoMock.Verify(r => r.UpdateAsync(turno), Times.Once);
    }

    [TestMethod] // 15. Confirmado -> Cancelado
    public async Task Cancelar_EstadoConfirmado_DebeCancelar()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        turno.Confirmar();
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(turno);

        await _service.CancelarAsync(1);
        turno.Estado.Should().Be(EstadoTurno.Cancelado);
    }

    [TestMethod] // 16. Cancelado -> Excepción
    public async Task Cancelar_YaCancelado_DebeLanzarExcepcion()
    {
        var turno = new Turno("1234567890", new DateOnly(2025, 1, 1), new TimeOnly(10, 0));
        turno.Cancelar();
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(turno);

        Func<Task> act = async () => await _service.CancelarAsync(1);
        await act.Should().ThrowAsync<DomainException>().WithMessage("El turno ya se encuentra cancelado.");
    }
}