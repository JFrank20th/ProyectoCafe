using ProyectoCafe.Application.Security;

namespace ProyectoCafe.API.Auth;

public static class Permissions
{
    public const string PolicyPrefix = PermissionKey.PolicyPrefix;
    public const string PolicyAnyPrefix = "perm-any:";

    public static class Actions
    {
        public const string Ver = "Ver";
        public const string Crear = "Crear";
        public const string Editar = "Editar";
        public const string Eliminar = "Eliminar";
        public const string Cancelar = "Cancelar";
        public const string Anular = "Anular";
        public const string Obsequio = "Obsequio";

        public static readonly string[] Crud = [Ver, Crear, Editar, Eliminar];
    }

    public static class Modulos
    {
        public const string AdministracionUsuarios = "Administracion.Usuarios";
        public const string AdministracionRoles = "Administracion.Roles";
        public const string AdministracionPermisos = "Administracion.Permisos";
        public const string ComprasCaficultores = "Compras.Caficultores";
        public const string ComprasCompras = "Compras.Compras";
        public const string ComprasInventario = "Compras.Inventario";
        public const string ComprasSecado = "Compras.Secado";
        public const string ComprasTipos = "Compras.Tipos";
        public const string ComprasVariedades = "Compras.Variedades";
        public const string CostosLotes = "Costos.Lotes";
        public const string CostosRentabilidad = "Costos.Rentabilidad";
        public const string InventarioLotes = "Inventario.Lotes";
        public const string InventarioExistencias = "Inventario.Existencias";
        public const string InventarioMovimientos = "Inventario.Movimientos";
        public const string InventarioPresentaciones = "Inventario.Presentaciones";
        public const string InventarioTiposCafe = "Inventario.TiposCafe";
        public const string InventarioTiposTueste = "Inventario.TiposTueste";
        public const string VentasVentas = "Ventas.Ventas";
        public const string VentasPrecios = "Ventas.Precios";
        public const string VentasClientes = "Ventas.Clientes";
        public const string VentasVendedores = "Ventas.Vendedores";
        public const string VentasComisiones = "Ventas.Comisiones";
        public const string WebProductos = "Web.Productos";
        public const string WebHistorias = "Web.Historias";
        public const string WebPedidos = "Web.Pedidos";
        public const string WebMedios = "Web.Medios";
        public const string WebAjustes = "Web.Ajustes";

        public static readonly string[] All = [
            AdministracionUsuarios,
            AdministracionRoles,
            AdministracionPermisos,
            ComprasCaficultores,
            ComprasCompras,
            ComprasInventario,
            ComprasSecado,
            ComprasTipos,
            ComprasVariedades,
            CostosLotes,
            CostosRentabilidad,
            InventarioLotes,
            InventarioExistencias,
            InventarioMovimientos,
            InventarioPresentaciones,
            InventarioTiposCafe,
            InventarioTiposTueste,
            VentasVentas,
            VentasPrecios,
            VentasClientes,
            VentasVendedores,
            VentasComisiones,
            WebProductos,
            WebHistorias,
            WebPedidos,
            WebMedios,
            WebAjustes,
        ];
    }

    public static string Policy(string modulo, string accion)
    {
        return $"{PolicyPrefix}{modulo}:{accion}";
    }

    /// <summary>
    /// Permisos que deben estar disponibles en el catálogo aunque todavía no tengan un endpoint
    /// propio, para poder asignarlos a roles antes de habilitar la funcionalidad.
    /// </summary>
    public static readonly (string Modulo, string Accion)[] Declared =
    [
        (Modulos.VentasVentas, Actions.Obsequio),
    ];

    public static string PolicyAny(params (string Modulo, string Accion)[] permissions)
    {
        return $"{PolicyAnyPrefix}{string.Join('|', permissions.Select(p => $"{p.Modulo}:{p.Accion}"))}";
    }

    public static IEnumerable<(string Modulo, string Accion)> AllCrudPermissions()
    {
        foreach (var modulo in Modulos.All)
        {
            foreach (var accion in Actions.Crud)
            {
                yield return (modulo, accion);
            }
        }
    }
}
