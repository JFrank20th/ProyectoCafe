namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Estados logísticos de entrega de una venta.
/// Se conserva el valor 2 como hueco histórico: no debe reutilizarse ni
/// renumerarse para no alterar ventas existentes ni integraciones.
/// </summary>
public enum EstadoEntregaVenta
{
    PendientePreparacion = 1,
    ListaParaEntregar = 3,
    Entregada = 4,
}