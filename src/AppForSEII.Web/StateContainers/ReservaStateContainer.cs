using AppForSEII.Web.API;
using AppForSEII.Web.Forms;

namespace AppForSEII.Web.StateContainers;

public class ReservaStateContainer
{
    public ReservaCreateDTO Reserva { get; private set; } = new();

    public string? AvisoSeleccion { get; set; }
    

    public List<ImpresoraForReservaDTO> ImpresorasSeleccionadas { get; private set; }
        = new();

    public ReservaForm DatosCliente { get; private set; } = new();

    public void AñadirImpresora(ImpresoraForReservaDTO impresora)
{
    if (ImpresorasSeleccionadas.Any(i => i.Id == impresora.Id))
    {
        return;
    }

    ImpresorasSeleccionadas.Add(impresora);

    Reserva.LineasReserva.Add(new LineaReservaCreateDTO
    {
        Impresora3DId = impresora.Id,
        TiempoReserva = TiempoReserva.UnaHora
    });

}

public void QuitarImpresora(int impresoraId)
{
    ImpresorasSeleccionadas.RemoveAll(i => i.Id == impresoraId);

    var linea = Reserva.LineasReserva
        .FirstOrDefault(l => l.Impresora3DId == impresoraId);

    if (linea != null)
    {
        Reserva.LineasReserva.Remove(linea);
    }
}

private int ObtenerHoras(TiempoReserva tiempo)
{
    return tiempo switch
    {
        TiempoReserva.UnaHora => 1,
        TiempoReserva.DosHoras => 2,
        TiempoReserva.TresHoras => 3,
        TiempoReserva.CuatroHoras => 4,
        TiempoReserva.CincoHoras => 5,
        TiempoReserva.UnDia => 24,
        TiempoReserva.DosDias => 48,
        _ => throw new ArgumentOutOfRangeException(nameof(tiempo))
    };
}

public decimal CalcularSubtotal(int impresoraId)
{
    var impresora = ImpresorasSeleccionadas
        .Single(i => i.Id == impresoraId);

    var linea = Reserva.LineasReserva
        .Single(l => l.Impresora3DId == impresoraId);

    int horas = ObtenerHoras(linea.TiempoReserva);

    decimal subtotal = (decimal)impresora.PrecioReserva
        + horas * (decimal)impresora.PrecioKilovatioHora;

    return decimal.Round(subtotal, 2);
}

public decimal CalcularTotal()
{
    return ImpresorasSeleccionadas
        .Sum(i => CalcularSubtotal(i.Id));
}


public void CambiarTiempo(int impresoraId, TiempoReserva tiempo)
{
    var linea = Reserva.LineasReserva
        .Single(l => l.Impresora3DId == impresoraId);

    linea.TiempoReserva = tiempo;
}

public void LimpiarReserva()
{
    Reserva = new();
    DatosCliente = new();
    ImpresorasSeleccionadas.Clear();
    AvisoSeleccion = null;
}



}