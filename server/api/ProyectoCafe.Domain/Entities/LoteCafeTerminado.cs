namespace ProyectoCafe.Domain.Entities;

public enum EstadoLoteCafe
{
    Activo = 1,
    Agotado = 2,
    Bloqueado = 3,
    Eliminado = 4,
}

public sealed class LoteCafeTerminado
{
    public int LoteCafeId { get; set; }

    public required string CodigoLote { get; set; }

    public DateTime FechaProduccion { get; set; }

    public DateTime? FechaEnvasado { get; set; }

    public DateTime? FechaVencimiento { get; set; }

    public EstadoLoteCafe Estado { get; set; } = EstadoLoteCafe.Activo;

    public string? Observacion { get; set; }

    public int? VariedadCafeId { get; set; }

    public int? TipoTuesteCafeId { get; set; }

    public int? TipoCompraCafeId { get; set; }

    /// <summary>
    /// Indica que el lote consumi� m�s de una variedad o m�s de un tipo de
    /// compra/proceso. En ese caso los atributos �nicos quedan nulos y la
    /// composici�n se deriva de los consumos de materia prima.
    /// </summary>
    public bool EsMezcla { get; set; }

    /// <summary>Suma de kilogramos de materia prima consumida por el lote.</summary>
    public decimal? PesoMateriaPrimaKg { get; set; }

    /// <summary>Suma de kilogramos de producto terminado del ingreso inicial.</summary>
    public decimal? PesoProducidoKg { get; set; }

    /// <summary>
    /// Fecha en que se regularizó la trazabilidad de materia prima de un lote
    /// histórico. Es nula para lotes nuevos, que nacen trazables.
    /// </summary>
    public DateTime? TrazabilidadRegularizadaEn { get; set; }

    /// <summary>Usuario que ejecutó la regularización de trazabilidad.</summary>
    public int? RegularizadoPorUsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<LoteCafeExistencia> Existencias { get; set; } = new List<LoteCafeExistencia>();
}
