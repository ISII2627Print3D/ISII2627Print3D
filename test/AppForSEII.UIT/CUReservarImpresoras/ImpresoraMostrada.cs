namespace AppForSEII.UIT.CUReservarImpresoras;

// Los valores que lee Selenium de una fila de la tabla.
// El record permite comparar todos los campos mediante Equals.
public sealed record ImpresoraMostrada(
    string Nombre,
    string Modelo,
    string Tipo,
    string Descripcion,
    decimal PrecioKilovatioHora,
    decimal PrecioReserva);
