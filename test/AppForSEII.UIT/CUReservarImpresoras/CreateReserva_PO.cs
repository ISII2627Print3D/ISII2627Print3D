using AppForSEII.UIT.Shared;
using System.Globalization;

namespace AppForSEII.UIT.CUReservarImpresoras;

public class CreateReserva_PO : PageObject
{
    private readonly By nombre = By.Id("nombreCliente");
    private readonly By apellidos = By.Id("apellidosCliente");
    private readonly By direccion = By.Id("direccionFacturacion");
    private readonly By metodoPago = By.Id("metodoPago");
    private readonly By confirmar = By.CssSelector("button[type='submit'].btn-success");
    private readonly By errores = By.CssSelector(".validation-message");
    private readonly By total = By.XPath("//p/strong[starts-with(normalize-space(.), 'Total:')]");
    private readonly By filas = By.CssSelector(".table-responsive table tbody tr");
    private readonly By modificar = By.XPath("//button[normalize-space(.)='Modificar selección']");
    private readonly By aviso = By.CssSelector(".alert-info");
    private readonly WebDriverWait espera;

    public CreateReserva_PO(IWebDriver driver, ITestOutputHelper output)
        : base(driver, output)
    {
        espera = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException),
            typeof(StaleElementReferenceException));
    }

    public void EsperarPagina()
    {
        espera.Until(d => new Uri(d.Url).AbsolutePath == "/reservas/crear"
            && d.FindElement(nombre).Displayed);
    }

    public void AbrirDirectamente(string direccionWeb)
    {
        _driver.Navigate().GoToUrl(new Uri(new Uri(direccionWeb), "reservas/crear"));
    }

    public string ObtenerAvisoSinSeleccion()
    {
        espera.Until(d => new Uri(d.Url).AbsolutePath == "/reservas/crear"
            && d.FindElements(aviso).Any(e => e.Displayed));
        return _driver.FindElement(aviso).Text;
    }

    public bool SeMuestraFormulario()
    {
        return _driver.FindElements(nombre).Any(e => e.Displayed);
    }

    public bool PuedeConfirmar()
    {
        return _driver.FindElements(confirmar).Any(e => e.Displayed && e.Enabled);
    }

    public void RellenarDatos(string valorNombre, string valorApellidos,
        string valorDireccion, string valorPago)
    {
        EsperarPagina();
        Escribir(nombre, valorNombre);
        Escribir(apellidos, valorApellidos);
        Escribir(direccion, valorDireccion);
        new SelectElement(_driver.FindElement(metodoPago)).SelectByValue(valorPago);
        _driver.FindElement(metodoPago).SendKeys(Keys.Tab);
    }

    public void Confirmar()
    {
        PulsarBoton(confirmar);
    }

    private void PulsarBoton(By selector)
    {
        espera.Until(d =>
        {
            var boton = d.FindElement(selector);
            if (!boton.Displayed || !boton.Enabled)
                return false;

            ((IJavaScriptExecutor)d).ExecuteScript(
                "arguments[0].scrollIntoView({block: 'center', behavior: 'instant'});",
                boton);

            try
            {
                boton.Click();
                return true;
            }
            catch (ElementClickInterceptedException)
            {
                // El clic no se ha enviado: esperar a que deje de estar cubierto.
                return false;
            }
        });
    }

    public void CambiarTiempo(string nombreImpresora, string tiempo)
    {
        EsperarPagina();
        var fila = ObtenerFila(nombreImpresora);
        var desplegable = fila.FindElement(By.TagName("select"));
        new SelectElement(desplegable).SelectByValue(tiempo);
        desplegable.SendKeys(Keys.Tab);
    }

    public void EsperarSubtotal(string nombreImpresora, decimal subtotal)
    {
        espera.Until(d => LeerPrecio(ObtenerFila(nombreImpresora)
            .FindElements(By.TagName("td"))[7].Text) == subtotal);
    }

    public void ModificarSeleccion()
    {
        PulsarBoton(modificar);
    }

    public List<string> ObtenerErroresValidacion()
    {
        espera.Until(d => d.FindElements(errores).Any(e => e.Displayed));
        return _driver.FindElements(errores).Where(e => e.Displayed)
            .Select(e => e.Text).ToList();
    }

    public string ObtenerErrorCampo(string identificador)
    {
        return espera.Until(d =>
        {
            var campo = d.FindElement(By.Id(identificador));
            var mensajes = campo.FindElements(By.XPath(
                "following-sibling::*[contains(@class, 'validation-message')]"));
            return mensajes.FirstOrDefault(e => e.Displayed)?.Text;
        });
    }

    public DatosReservaMostrados ObtenerDatosFormulario()
    {
        EsperarPagina();
        return new DatosReservaMostrados(
            _driver.FindElement(nombre).GetDomProperty("value") ?? "",
            _driver.FindElement(apellidos).GetDomProperty("value") ?? "",
            _driver.FindElement(direccion).GetDomProperty("value") ?? "",
            _driver.FindElement(metodoPago).GetDomProperty("value") ?? "",
            LeerPrecio(_driver.FindElement(total).Text.Replace("Total:", "")));
    }

    public List<LineaReservaMostrada> ObtenerLineas()
    {
        EsperarPagina();
        return _driver.FindElements(filas).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            return new LineaReservaMostrada(
                celdas[0].Text, celdas[1].Text, celdas[2].Text, celdas[3].Text,
                celdas[6].FindElement(By.TagName("select")).GetDomProperty("value") ?? "",
                LeerPrecio(celdas[4].Text), LeerPrecio(celdas[5].Text),
                LeerPrecio(celdas[7].Text));
        }).ToList();
    }

    public bool SigueEnCreate()
    {
        return new Uri(_driver.Url).AbsolutePath == "/reservas/crear";
    }

    public string ObtenerErrorConexion()
    {
        return espera.Until(d => d.FindElement(By.CssSelector(".alert-danger")).Text);
    }

    private IWebElement ObtenerFila(string nombreImpresora)
    {
        return _driver.FindElements(filas).Single(fila =>
            fila.FindElements(By.TagName("td"))[0].Text == nombreImpresora);
    }

    private static decimal LeerPrecio(string texto)
    {
        string numero = texto.Replace("€", "").Trim().Replace(',', '.');
        return decimal.Parse(numero, CultureInfo.InvariantCulture);
    }

    private void Escribir(By campo, string valor)
    {
        var elemento = _driver.FindElement(campo);
        elemento.Clear();
        elemento.SendKeys(valor);
        elemento.SendKeys(Keys.Tab);
    }
}
