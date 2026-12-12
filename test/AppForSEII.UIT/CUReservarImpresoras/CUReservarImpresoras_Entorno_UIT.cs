using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.CUReservarImpresoras;

[CollectionDefinition("Reservas con entorno propio", DisableParallelization = true)]
public class ColeccionReservasEntorno { }

[Collection("Reservas con entorno propio")]
public class CUReservarImpresoras_Entorno_UIT : UC_UIT,
    IClassFixture<EntornoReservasFixture>
{
    private readonly EntornoReservasFixture entorno;

    public CUReservarImpresoras_Entorno_UIT(ITestOutputHelper output,
        EntornoReservasFixture entorno) : base(output, entorno.DireccionWeb)
    {
        this.entorno = entorno;
        entorno.RestablecerCatalogo();
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC04")]
    public void UCReserva_42_TC04_CatalogoVacio()
    {
        // Arrange
        entorno.VaciarCatalogo();
        var seleccion = PrepararSeleccion();

        // Act
        var impresoras = seleccion.ObtenerImpresoras();
        string mensaje = seleccion.ObtenerMensaje();

        // Assert
        Assert.Empty(impresoras);
        Assert.Equal("No hay impresoras disponibles.", mensaje);
        Assert.Empty(seleccion.ObtenerNombresSeleccionados());
        Assert.Equal(0m, seleccion.ObtenerTotal());
        Assert.False(seleccion.PuedeReservar());
        Assert.Equal(0, entorno.ContarReservas());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC28")]
    public void UCReserva_42_TC28_ImpresoraEliminadaConservaSeleccionValida()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.AnadirImpresora("Impresora Resina 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.RellenarDatos("Cliente", "Prueba", "Calle de prueba 1", "TarjetaCredito");
        entorno.EliminarImpresora("Impresora Filamento 01");
        var esperado = new DatosReservaMostrados(
            "Cliente", "Prueba", "Calle de prueba 1", "TarjetaCredito", 5.18m);
        var lineaEsperada = new LineaReservaMostrada(
            "Impresora Resina 01", "Modelo R1", "Resina",
            "Impresora de resina para modelos de detalle.", "UnaHora", 0.18m, 5m, 5.18m);

        // Act
        crear.Confirmar();
        string aviso = seleccion.ObtenerAviso();
        var disponibles = seleccion.ObtenerImpresoras();
        var nombres = seleccion.ObtenerNombresSeleccionados();
        decimal total = seleccion.ObtenerTotal();
        int reservasTrasRechazo = entorno.ContarReservas();
        seleccion.Reservar();
        var formularioConservado = crear.ObtenerDatosFormulario();
        crear.Confirmar();
        var detalle = new DetailReserva_PO(_driver, _output);
        detalle.EsperarPagina();

        // Assert
        Assert.Contains("ya no está disponible", aviso);
        Assert.DoesNotContain(disponibles, i => i.Nombre == "Impresora Filamento 01");
        Assert.Equal("Impresora Resina 01", Assert.Single(nombres));
        Assert.Equal(5.18m, total);
        Assert.Equal(0, reservasTrasRechazo);
        Assert.True(esperado.Equals(formularioConservado));
        Assert.True(esperado.Equals(detalle.ObtenerDatos()));
        Assert.True(lineaEsperada.Equals(Assert.Single(detalle.ObtenerLineas())));
        Assert.Equal(1, entorno.ContarReservas());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC31")]
    public async Task UCReserva_42_TC31_CaidaApiPermiteReintentarSinDuplicar()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.CambiarTiempo("Impresora Filamento 01", "DosHoras");
        crear.EsperarSubtotal("Impresora Filamento 01", 3.30m);
        crear.RellenarDatos("Cliente", "Prueba", "Calle de prueba 1", "TarjetaCredito");
        var esperado = new DatosReservaMostrados(
            "Cliente", "Prueba", "Calle de prueba 1", "TarjetaCredito", 3.30m);
        var lineaEsperada = new LineaReservaMostrada(
            "Impresora Filamento 01", "Modelo F1", "Filamento",
            "Impresora de filamento para piezas y prototipos.",
            "DosHoras", 0.15m, 3m, 3.30m);

        // Act
        string error;
        DatosReservaMostrados formulario;
        List<LineaReservaMostrada> lineas;
        int reservasTrasFallo;
        entorno.DetenerApi();
        try
        {
            crear.Confirmar();
            error = crear.ObtenerErrorConexion();
            formulario = crear.ObtenerDatosFormulario();
            lineas = crear.ObtenerLineas();
            reservasTrasFallo = entorno.ContarReservas();
        }
        finally
        {
            await entorno.ArrancarApiAsync();
        }
        crear.Confirmar();
        var detalle = new DetailReserva_PO(_driver, _output);
        detalle.EsperarPagina();

        // Assert
        Assert.Equal("No se ha podido conectar con la API.", error);
        Assert.True(esperado.Equals(formulario));
        Assert.True(lineaEsperada.Equals(Assert.Single(lineas)));
        Assert.Equal(0, reservasTrasFallo);
        Assert.True(esperado.Equals(detalle.ObtenerDatos()));
        Assert.True(lineaEsperada.Equals(Assert.Single(detalle.ObtenerLineas())));
        Assert.Equal(1, entorno.ContarReservas());
    }

    private SelectImpresoras_PO PrepararSeleccion()
    {
        string correo = Environment.GetEnvironmentVariable("UIT_EMAIL")
            ?? "cliente.reserva@example.com";
        string? clave = Environment.GetEnvironmentVariable("UIT_PASSWORD");
        Assert.False(string.IsNullOrWhiteSpace(clave),
            "Configura UIT_PASSWORD con la contraseña de la cuenta de prueba.");
        Perform_login(correo, clave!);
        var seleccion = new SelectImpresoras_PO(_driver, _output);
        seleccion.AbrirDesdeMenu();
        return seleccion;
    }
}
