namespace AppForSEII.UIT.CUReservarImpresoras;

public sealed record LineaReservaMostrada(
    string Nombre,
    string Modelo,
    string Tipo,
    string Descripcion,
    string TiempoReserva,
    decimal PrecioKilovatioHora,
    decimal PrecioReserva,
    decimal PrecioSubtotal);

public sealed record DatosReservaMostrados(
    string Nombre,
    string Apellidos,
    string DireccionFacturacion,
    string MetodoPago,
    decimal PrecioTotal);
