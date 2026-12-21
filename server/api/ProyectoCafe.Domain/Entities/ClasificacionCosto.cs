namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Etapa del proceso productivo a la que pertenece un costo del lote.
/// </summary>
public enum EtapaCosto
{
    Produccion = 1,
    Comercializacion = 2,
}

/// <summary>
/// Categoría funcional de un costo del lote. Se conserva como clasificación
/// histórica y para los reportes de rentabilidad.
/// </summary>
public enum CategoriaCosto
{
    MateriaPrima = 1,
    Maquila = 2,
    Empaque = 3,
    Etiqueta = 4,
    Transporte = 5,
    Seleccion = 6,
    ManoObra = 7,
    Servicio = 8,
    Administrativo = 9,
    Financiero = 10,
    Otro = 99,
}

/// <summary>
/// Base de cálculo heredada del catálogo de costos retirado. Se mantiene para
/// compatibilidad de las reglas históricas de costeo.
/// </summary>
public enum BaseCalculoConcepto
{
    FijoPorLote = 1,
    PorKgMateriaPrima = 2,
    PorKgProducido = 3,
    PorUnidadEmpacada = 4,
    PorcentajeCostoMateriaPrima = 5,
    PorcentajeVenta = 6,
    Manual = 7,
}

/// <summary>
/// Método de distribución heredado del catálogo de costos retirado. El modelo
/// simplificado distribuye los costos compartidos por kg neto producido.
/// </summary>
public enum MetodoDistribucionCosto
{
    PorKgNeto = 1,
    PorUnidades = 2,
    PorValorVenta = 3,
    PartesIguales = 4,
    DirectoPresentacion = 5,
    NoDistribuir = 6,
}
