using AppForSEII.UIT.Shared;
using System.Globalization;

namespace AppForSEII.UIT.CUReservarImpresoras;

public class CUReservarImpresoras_UIT : UC_UIT
{
    public CUReservarImpresoras_UIT(ITestOutputHelper output) : base(output)
    {
    }

    [Theory]
    [InlineData("UCReserva_42_TC01", "TarjetaCredito", "Impresora Filamento 01", "Impresora Resina 01", 833)]
    [InlineData("UCReserva_42_TC02", "PayPal", "Impresora Resina 01", null, 518)]
    [InlineData("UCReserva_42_TC03", "Bizum", "Impresora Polimero 01", null, 720)]
    public void UCReserva_42_TC01_TC03_CrearReservaConPago(
        string caso, string metodoPago, string primera, string? segunda, int totalCentimos)
    {
        // Arrange
        _output.WriteLine(caso);
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora(primera);
        if (segunda != null)
            seleccion.AnadirImpresora(segunda);

        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.RellenarDatos("Cliente", "Prueba", "Calle de prueba 1", metodoPago);

        var esperado = new DatosReservaMostrados(
            "Cliente", "Prueba", "Calle de prueba 1", metodoPago, totalCentimos / 100m);
        var lineasEsperadas = new List<LineaReservaMostrada> { LineaUnaHora(primera) };
        if (segunda != null)
            lineasEsperadas.Add(LineaUnaHora(segunda));

        // Act
        DateTime inicio = DateTime.UtcNow;
        crear.Confirmar();
        var detalle = new DetailReserva_PO(_driver, _output);
        detalle.EsperarPagina();
        var obtenido = detalle.ObtenerDatos();
        var lineas = detalle.ObtenerLineas();

        // Assert
        Assert.True(esperado.Equals(obtenido),
            $"Esperado: {esperado}. Obtenido: {obtenido}.");
        Assert.Equal(lineasEsperadas.Count, lineas.Count);
        for (int i = 0; i < lineasEsperadas.Count; i++)
        {
            Assert.True(lineasEsperadas[i].Equals(lineas[i]),
                $"Esperado: {lineasEsperadas[i]}. Obtenido: {lineas[i]}.");
        }

        Assert.True(detalle.ObtenerIdMostrado() > 0);
        Assert.Equal(detalle.ObtenerIdDeDireccion(), detalle.ObtenerIdMostrado());
        Assert.True(DateTime.TryParseExact(detalle.ObtenerFecha(), "dd/MM/yyyy HH:mm",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha));
        Assert.InRange(fecha, inicio.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));

        detalle.VolverSeleccion();
        seleccion.ObtenerImpresoras();
        Assert.Empty(seleccion.ObtenerNombresSeleccionados());
        Assert.Equal(0m, seleccion.ObtenerTotal());
        Assert.False(seleccion.PuedeReservar());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC05")]
    public void UCReserva_42_TC05_FiltrarPorNombre()
    {
        // Arrange
        var seleccion = PrepararSeleccion();

        var esperado = new ImpresoraMostrada(
            "Impresora Resina 01", "Modelo R1", "Resina",
            "Impresora de resina para modelos de detalle.", 0.18m, 5m);

        // Act
        seleccion.Filtrar("Resina", "");
        var impresoras = seleccion.ObtenerImpresoras();

        // Assert
        var obtenida = Assert.Single(impresoras);
        Assert.True(esperado.Equals(obtenida),
            $"Esperado: {esperado}. Obtenido: {obtenida}.");
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC06")]
    public void UCReserva_42_TC06_FiltrarPorTipo()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        var esperado = new ImpresoraMostrada(
            "Impresora Filamento 01", "Modelo F1", "Filamento",
            "Impresora de filamento para piezas y prototipos.", 0.15m, 3m);

        // Act
        seleccion.Filtrar("", "Filamento");
        var impresoras = seleccion.ObtenerImpresoras();

        // Assert
        var obtenida = Assert.Single(impresoras);
        Assert.True(esperado.Equals(obtenida),
            $"Esperado: {esperado}. Obtenido: {obtenida}.");
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC07")]
    public void UCReserva_42_TC07_FiltrosCompatibles()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        var esperado = new ImpresoraMostrada(
            "Impresora Resina 01", "Modelo R1", "Resina",
            "Impresora de resina para modelos de detalle.", 0.18m, 5m);

        // Act
        seleccion.Filtrar("Resina", "Resina");
        var impresoras = seleccion.ObtenerImpresoras();

        // Assert
        var obtenida = Assert.Single(impresoras);
        Assert.True(esperado.Equals(obtenida),
            $"Esperado: {esperado}. Obtenido: {obtenida}.");
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC08")]
    public void UCReserva_42_TC08_FiltrosSinCoincidencias()
    {
        // Arrange
        var seleccion = PrepararSeleccion();

        // Act
        seleccion.Filtrar("Resina", "Filamento");
        var impresoras = seleccion.ObtenerImpresoras();
        string mensaje = seleccion.ObtenerMensaje();

        // Assert
        Assert.Empty(impresoras);
        Assert.Equal("No se han encontrado impresoras con los filtros indicados.",
            mensaje);
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC09")]
    public void UCReserva_42_TC09_LimpiarFiltrosConservaSeleccion()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        var esperadas = new[]
        {
            new ImpresoraMostrada("Impresora Filamento 01", "Modelo F1", "Filamento",
                "Impresora de filamento para piezas y prototipos.", 0.15m, 3m),
            new ImpresoraMostrada("Impresora Polimero 01", "Modelo P1", "Polimero",
                "Impresora de polímero para piezas personalizadas.", 0.20m, 7m),
            new ImpresoraMostrada("Impresora Resina 01", "Modelo R1", "Resina",
                "Impresora de resina para modelos de detalle.", 0.18m, 5m)
        };

        // Act
        seleccion.Filtrar("Resina", "");
        seleccion.AnadirImpresora("Impresora Resina 01");
        seleccion.Filtrar("", "");
        var obtenidas = seleccion.ObtenerImpresoras();

        // Assert
        Assert.Equal(esperadas.Length, obtenidas.Count);
        for (int i = 0; i < esperadas.Length; i++)
        {
            Assert.True(esperadas[i].Equals(obtenidas[i]),
                $"Esperado: {esperadas[i]}. Obtenido: {obtenidas[i]}.");
        }
        Assert.Equal("Impresora Resina 01",
            Assert.Single(seleccion.ObtenerNombresSeleccionados()));
        Assert.Equal(5.18m, seleccion.ObtenerTotal());
        Assert.True(seleccion.PuedeReservar());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC10")]
    public void UCReserva_42_TC10_SeleccionInicialVacia()
    {
        // Arrange
        var seleccion = PrepararSeleccion();

        // Act
        var nombres = seleccion.ObtenerNombresSeleccionados();
        decimal total = seleccion.ObtenerTotal();
        bool puedeReservar = seleccion.PuedeReservar();
        string mensaje = seleccion.ObtenerMensajeSeleccionVacia();

        // Assert
        Assert.Empty(nombres);
        Assert.Equal(0m, total);
        Assert.False(puedeReservar);
        Assert.Equal("No has seleccionado ninguna impresora.", mensaje);
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC11")]
    public void UCReserva_42_TC11_QuitarTodasLasImpresoras()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.AnadirImpresora("Impresora Resina 01");

        // Act
        seleccion.QuitarImpresora("Impresora Filamento 01");
        var restantes = seleccion.ObtenerNombresSeleccionados();
        decimal totalConResina = seleccion.ObtenerTotal();
        seleccion.QuitarImpresora("Impresora Resina 01");

        // Assert
        Assert.Equal("Impresora Resina 01", Assert.Single(restantes));
        Assert.Equal(5.18m, totalConResina);
        Assert.Empty(seleccion.ObtenerNombresSeleccionados());
        Assert.Equal(0m, seleccion.ObtenerTotal());
        Assert.False(seleccion.PuedeReservar());
        Assert.Equal("No has seleccionado ninguna impresora.",
            seleccion.ObtenerMensajeSeleccionVacia());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC32")]
    public void UCReserva_42_TC32_NoPermiteDuplicados()
    {
        // Arrange
        var seleccion = PrepararSeleccion();

        // Act
        seleccion.AnadirImpresora("Impresora Filamento 01");
        bool permiteDuplicado = seleccion.PuedeAnadir("Impresora Filamento 01");
        var nombres = seleccion.ObtenerNombresSeleccionados();
        decimal total = seleccion.ObtenerTotal();
        seleccion.QuitarImpresora("Impresora Filamento 01");
        bool permiteVolverAAnadir = seleccion.PuedeAnadir("Impresora Filamento 01");

        // Assert
        Assert.False(permiteDuplicado);
        Assert.Equal("Impresora Filamento 01", Assert.Single(nombres));
        Assert.Equal(3.15m, total);
        Assert.True(permiteVolverAAnadir);
        Assert.Empty(seleccion.ObtenerNombresSeleccionados());
    }

    [Theory]
    [InlineData("UCReserva_42_TC12", "", "Prueba", "Calle de prueba 1", "TarjetaCredito", "Introduce tu nombre.")]
    [InlineData("UCReserva_42_TC13", "Cliente", "", "Calle de prueba 1", "TarjetaCredito", "Introduce tus apellidos.")]
    [InlineData("UCReserva_42_TC14", "Cliente", "Prueba", "", "TarjetaCredito", "Introduce la dirección de facturación.")]
    [InlineData("UCReserva_42_TC15", "Cliente", "Prueba", "Calle de prueba 1", "", "Selecciona un método de pago.")]
    public void UCReserva_42_TC12_TC15_CampoObligatorioVacio(
        string caso, string nombre, string apellidos, string direccion,
        string pago, string errorEsperado)
    {
        // Arrange
        _output.WriteLine(caso);
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.RellenarDatos(nombre, apellidos, direccion, pago);
        var datosEsperados = new DatosReservaMostrados(
            nombre, apellidos, direccion, pago, 3.15m);
        var lineaEsperada = LineaUnaHora("Impresora Filamento 01");

        // Act
        crear.Confirmar();
        var errores = crear.ObtenerErroresValidacion();
        var datos = crear.ObtenerDatosFormulario();
        var lineas = crear.ObtenerLineas();

        // Assert
        Assert.Equal(errorEsperado, Assert.Single(errores));
        Assert.True(crear.SigueEnCreate());
        Assert.True(datosEsperados.Equals(datos),
            $"Esperado: {datosEsperados}. Obtenido: {datos}.");
        Assert.True(lineaEsperada.Equals(Assert.Single(lineas)));
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC33")]
    public void UCReserva_42_TC33_TextosSoloConEspacios()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.RellenarDatos("   ", "   ", "   ", "TarjetaCredito");
        var datosEsperados = new DatosReservaMostrados(
            "   ", "   ", "   ", "TarjetaCredito", 3.15m);

        // Act
        crear.Confirmar();
        var errores = crear.ObtenerErroresValidacion();
        var datos = crear.ObtenerDatosFormulario();

        // Assert
        Assert.Equal(3, errores.Count);
        Assert.Contains("Introduce tu nombre.", errores);
        Assert.Contains("Introduce tus apellidos.", errores);
        Assert.Contains("Introduce la dirección de facturación.", errores);
        Assert.True(crear.SigueEnCreate());
        Assert.True(datosEsperados.Equals(datos));
        Assert.True(LineaUnaHora("Impresora Filamento 01")
            .Equals(Assert.Single(crear.ObtenerLineas())));
    }

    [Theory]
    [InlineData("UCReserva_42_TC21", "UnaHora", 315, 833)]
    [InlineData("UCReserva_42_TC22", "DosHoras", 330, 848)]
    [InlineData("UCReserva_42_TC23", "TresHoras", 345, 863)]
    [InlineData("UCReserva_42_TC24", "CuatroHoras", 360, 878)]
    [InlineData("UCReserva_42_TC25", "CincoHoras", 375, 893)]
    [InlineData("UCReserva_42_TC26", "UnDia", 660, 1178)]
    [InlineData("UCReserva_42_TC27", "DosDias", 1020, 1538)]
    public void UCReserva_42_TC21_TC27_CambiarTiempoActualizaImportes(
        string caso, string tiempo, int subtotalCentimos, int totalCentimos)
    {
        // Arrange
        _output.WriteLine(caso);
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.AnadirImpresora("Impresora Resina 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.RellenarDatos("Cliente", "Prueba", "Calle de prueba 1", "TarjetaCredito");

        var filamentoEsperado = LineaUnaHora("Impresora Filamento 01") with
        {
            TiempoReserva = tiempo,
            PrecioSubtotal = subtotalCentimos / 100m
        };
        var resinaEsperada = LineaUnaHora("Impresora Resina 01");
        var datosEsperados = new DatosReservaMostrados(
            "Cliente", "Prueba", "Calle de prueba 1", "TarjetaCredito", totalCentimos / 100m);

        // Act
        if (tiempo == "UnaHora")
        {
            crear.CambiarTiempo("Impresora Filamento 01", "DosHoras");
            crear.EsperarSubtotal("Impresora Filamento 01", 3.30m);
        }
        crear.CambiarTiempo("Impresora Filamento 01", tiempo);
        crear.EsperarSubtotal("Impresora Filamento 01", subtotalCentimos / 100m);
        var lineasFormulario = crear.ObtenerLineas();
        var datosFormulario = crear.ObtenerDatosFormulario();

        crear.Confirmar();
        var detalle = new DetailReserva_PO(_driver, _output);
        detalle.EsperarPagina();
        var lineasGuardadas = detalle.ObtenerLineas();
        var datosGuardados = detalle.ObtenerDatos();

        // Assert
        Assert.Equal(2, lineasFormulario.Count);
        Assert.True(filamentoEsperado.Equals(lineasFormulario[0]));
        Assert.True(resinaEsperada.Equals(lineasFormulario[1]));
        Assert.True(datosEsperados.Equals(datosFormulario));
        Assert.Equal(2, lineasGuardadas.Count);
        Assert.True(filamentoEsperado.Equals(lineasGuardadas[0]));
        Assert.True(resinaEsperada.Equals(lineasGuardadas[1]));
        Assert.True(datosEsperados.Equals(datosGuardados));
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC20")]
    public void UCReserva_42_TC20_ModificarSeleccionConservaFormulario()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.AnadirImpresora("Impresora Resina 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        crear.RellenarDatos("Cliente", "Prueba", "Calle de prueba 1", "PayPal");

        var datosEsperados = new DatosReservaMostrados(
            "Cliente", "Prueba", "Calle de prueba 1", "PayPal", 12.38m);
        var resinaEsperada = LineaUnaHora("Impresora Resina 01");
        var polimeroEsperado = LineaUnaHora("Impresora Polimero 01");

        // Act
        crear.ModificarSeleccion();
        seleccion.ObtenerImpresoras();
        seleccion.QuitarImpresora("Impresora Filamento 01");
        seleccion.AnadirImpresora("Impresora Polimero 01");
        seleccion.Reservar();
        crear.EsperarPagina();
        var datosFormulario = crear.ObtenerDatosFormulario();
        var lineasFormulario = crear.ObtenerLineas();

        crear.Confirmar();
        var detalle = new DetailReserva_PO(_driver, _output);
        detalle.EsperarPagina();
        var datosGuardados = detalle.ObtenerDatos();
        var lineasGuardadas = detalle.ObtenerLineas();

        // Assert
        Assert.True(datosEsperados.Equals(datosFormulario));
        Assert.Equal(2, lineasFormulario.Count);
        Assert.True(resinaEsperada.Equals(lineasFormulario[0]));
        Assert.True(polimeroEsperado.Equals(lineasFormulario[1]));
        Assert.True(datosEsperados.Equals(datosGuardados));
        Assert.Equal(2, lineasGuardadas.Count);
        Assert.True(resinaEsperada.Equals(lineasGuardadas[0]));
        Assert.True(polimeroEsperado.Equals(lineasGuardadas[1]));
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC16")]
    public void UCReserva_42_TC16_LongitudesMaximasValidas()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        string nombre = new string('A', 50);
        string apellidos = new string('B', 100);
        string direccion = new string('C', 250);
        var esperado = new DatosReservaMostrados(
            nombre, apellidos, direccion, "TarjetaCredito", 3.15m);

        // Act
        crear.RellenarDatos(nombre, apellidos, direccion, "TarjetaCredito");
        crear.Confirmar();
        var detalle = new DetailReserva_PO(_driver, _output);
        detalle.EsperarPagina();
        var obtenido = detalle.ObtenerDatos();
        var lineas = detalle.ObtenerLineas();

        // Assert
        Assert.True(esperado.Equals(obtenido),
            "El detalle debe conservar los textos completos, sin truncarlos.");
        Assert.True(LineaUnaHora("Impresora Filamento 01").Equals(Assert.Single(lineas)));
    }

    [Theory]
    [InlineData("UCReserva_42_TC17", "nombreCliente", 50)]
    [InlineData("UCReserva_42_TC18", "apellidosCliente", 100)]
    [InlineData("UCReserva_42_TC19", "direccionFacturacion", 250)]
    public void UCReserva_42_TC17_TC19_LongitudExcesiva(
        string caso, string campo, int maximo)
    {
        // Arrange
        _output.WriteLine(caso);
        var seleccion = PrepararSeleccion();
        seleccion.AnadirImpresora("Impresora Filamento 01");
        seleccion.Reservar();
        var crear = new CreateReserva_PO(_driver, _output);
        string nombre = campo == "nombreCliente" ? new string('A', maximo + 1) : "Cliente";
        string apellidos = campo == "apellidosCliente" ? new string('B', maximo + 1) : "Prueba";
        string direccion = campo == "direccionFacturacion" ? new string('C', maximo + 1) : "Calle de prueba 1";
        var esperado = new DatosReservaMostrados(
            nombre, apellidos, direccion, "TarjetaCredito", 3.15m);

        // Act
        crear.RellenarDatos(nombre, apellidos, direccion, "TarjetaCredito");
        crear.Confirmar();
        var errores = crear.ObtenerErroresValidacion();
        string errorCampo = crear.ObtenerErrorCampo(campo);
        var obtenido = crear.ObtenerDatosFormulario();

        // Assert
        Assert.Equal(errorCampo, Assert.Single(errores));
        Assert.Contains(maximo.ToString(CultureInfo.InvariantCulture), errorCampo);
        Assert.True(crear.SigueEnCreate());
        Assert.True(esperado.Equals(obtenido),
            "Debe conservar el texto introducido para que el usuario pueda corregirlo.");
        Assert.True(LineaUnaHora("Impresora Filamento 01")
            .Equals(Assert.Single(crear.ObtenerLineas())));
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC29")]
    public void UCReserva_42_TC29_SinSesionRedirigeAlLogin()
    {
        // Arrange: cada prueba abre un navegador nuevo, sin cookies de sesión.
        var seleccion = new SelectImpresoras_PO(_driver, _output);
        var login = new Login_PO(_driver, _output);

        // Act
        seleccion.AbrirDirectamente(_URI);
        login.EsperarPagina();

        // Assert
        Assert.True(login.EstaEnLogin());
        Assert.False(seleccion.SeMuestranResultados());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC30")]
    public void UCReserva_42_TC30_DetalleInexistente()
    {
        // Arrange
        PrepararSeleccion();
        var detalle = new DetailReserva_PO(_driver, _output);

        // Act
        detalle.AbrirDirectamente(_URI, 999999);
        string mensaje = detalle.ObtenerError();

        // Assert
        Assert.Equal("No existe una reserva con ese identificador.", mensaje);
        Assert.False(detalle.SeMuestranDatos());
        Assert.True(detalle.SePuedeVolver());
    }

    [Fact]
    [Trait("Caso", "UCReserva_42_TC34")]
    public void UCReserva_42_TC34_CreateSinSeleccion()
    {
        // Arrange
        var seleccion = PrepararSeleccion();
        var crear = new CreateReserva_PO(_driver, _output);

        // Act
        crear.AbrirDirectamente(_URI);
        string mensaje = crear.ObtenerAvisoSinSeleccion();

        // Assert
        Assert.Equal("Debes seleccionar alguna impresora para crear una reserva.", mensaje);
        Assert.False(crear.SeMuestraFormulario());
        Assert.False(crear.PuedeConfirmar());

        crear.ModificarSeleccion();
        seleccion.ObtenerImpresoras();
        Assert.Empty(seleccion.ObtenerNombresSeleccionados());
        Assert.False(seleccion.PuedeReservar());
    }

    private static LineaReservaMostrada LineaUnaHora(string nombre)
    {
        return nombre switch
        {
            "Impresora Filamento 01" => new LineaReservaMostrada(
                nombre, "Modelo F1", "Filamento",
                "Impresora de filamento para piezas y prototipos.",
                "UnaHora", 0.15m, 3m, 3.15m),
            "Impresora Resina 01" => new LineaReservaMostrada(
                nombre, "Modelo R1", "Resina",
                "Impresora de resina para modelos de detalle.",
                "UnaHora", 0.18m, 5m, 5.18m),
            "Impresora Polimero 01" => new LineaReservaMostrada(
                nombre, "Modelo P1", "Polimero",
                "Impresora de polímero para piezas personalizadas.",
                "UnaHora", 0.20m, 7m, 7.20m),
            _ => throw new ArgumentException("Impresora no definida en los datos de prueba.", nameof(nombre))
        };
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
