using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Application.DTOs.Ventas;

public sealed class UpsertVendedorRequest
{
    public string? Nombre { get; set; }

    public string? Documento { get; set; }

    public int? UsuarioId { get; set; }

    public int? ReglaComisionId { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }
}

public sealed class VendedorDto
{
    public required int VendedorId { get; set; }
    public required string Nombre { get; set; }
    public string? Documento { get; set; }
    public int? UsuarioId { get; set; }
    public int? ReglaComisionId { get; set; }
    public string? ReglaComisionNombre { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class UpsertReglaComisionRequest
{
    public string? Nombre { get; set; }

    public ModalidadComision? Modalidad { get; set; }

    public decimal? Valor { get; set; }

    public DateTime? VigenteDesde { get; set; }

    public DateTime? VigenteHasta { get; set; }

    public EstadoCatalogoCafe? Estado { get; set; }

    public string? Observacion { get; set; }
}

public sealed class ReglaComisionDto
{
    public required int ReglaComisionId { get; set; }
    public required string Nombre { get; set; }
    public required ModalidadComision Modalidad { get; set; }
    public required decimal Valor { get; set; }
    public required DateTime VigenteDesde { get; set; }
    public DateTime? VigenteHasta { get; set; }
    public required EstadoCatalogoCafe Estado { get; set; }
    public string? Observacion { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class ComisionVentaFiltro
{
    public int? VendedorId { get; set; }

    public int? EstadoComision { get; set; }

    public DateTime? FechaDesde { get; set; }

    public DateTime? FechaHasta { get; set; }
}

public sealed class ComisionVentaDto
{
    public required int ComisionVentaId { get; set; }
    public required int VentaId { get; set; }
    public int? NumeroVenta { get; set; }
    public required int VendedorId { get; set; }
    public required string VendedorNombre { get; set; }
    public int? ReglaComisionId { get; set; }
    public required string VendedorNombreAplicado { get; set; }
    public required ModalidadComision ModalidadAplicada { get; set; }
    public required decimal ValorAplicado { get; set; }
    public required decimal BaseCalculo { get; set; }
    public required decimal Monto { get; set; }
    public required EstadoComision EstadoComision { get; set; }
    public required DateTime FechaCalculo { get; set; }
    public DateTime? FechaPago { get; set; }
    public string? ReferenciaPago { get; set; }
    public DateTime? AnuladaEn { get; set; }
    public string? MotivoAnulacion { get; set; }
    public int? UsuarioId { get; set; }
    public string? Observacion { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public sealed class PagarComisionVentaRequest
{
    public DateTime? FechaPago { get; set; }

    public string? ReferenciaPago { get; set; }

    public string? Observacion { get; set; }
}

public sealed class AnularComisionVentaRequest
{
    public string? Motivo { get; set; }
}
