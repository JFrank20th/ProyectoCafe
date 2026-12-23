namespace ProyectoCafe.Domain.Entities.Web;

public enum MoliendaPublica
{
    GranoEntero = 1,
    V60 = 2,
    PrensaFrancesa = 3,
    Espresso = 4,
    Moka = 5,
    Aeropress = 6,
    Greca = 7,
}

public sealed class ProductoPublicoVariante
{
    public static readonly int[] PresentacionesPermitidas = [250, 340, 500, 1000];

    public int ProductoPublicoVarianteId { get; set; }

    public int ProductoPublicoId { get; set; }

    public ProductoPublico? ProductoPublico { get; set; }

    /// <summary>Gramaje en gramos: 250, 340, 500 o 1000.</summary>
    public int PresentacionGramos { get; set; }

    public MoliendaPublica Molienda { get; set; } = MoliendaPublica.GranoEntero;

    public decimal Precio { get; set; }

    public string SKU { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public int StockPublico { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
