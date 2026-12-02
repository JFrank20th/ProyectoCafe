namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Vendedor que puede asociarse a una venta. La regla asignada debe existir y
/// estar vigente en la fecha de la venta; la venta guarda un snapshot de ambas.
/// </summary>
public sealed class Vendedor
{
    public int VendedorId { get; set; }

    public required string Nombre { get; set; }

    public string? Documento { get; set; }

    /// <summary>Vínculo opcional con un usuario del sistema.</summary>
    public int? UsuarioId { get; set; }

    public Usuario? Usuario { get; set; }

    public int? ReglaComisionId { get; set; }

    public ReglaComision? ReglaComision { get; set; }

    public EstadoCatalogoCafe Estado { get; set; } = EstadoCatalogoCafe.Activo;

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
