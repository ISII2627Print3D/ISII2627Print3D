using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.CUReservarImpresoras;

public class SelectImpresoras_PO : PageObject
{
    private readonly By enlaceSeleccion = By.CssSelector("a[href='reservas/seleccionar']");
    private readonly By nombre = By.Id("nombre");
    private readonly By tipo = By.Id("tipo");
    private readonly By buscar = By.Id("buscarImpresoras");
    private readonly By resultados = By.Id("resultadosImpresoras");
    private readonly By filas = By.CssSelector("#tablaImpresoras tbody tr");
    private readonly By error = By.CssSelector("#resultadosImpresoras .alert-danger");
    private readonly By mensaje = By.CssSelector("#resultadosImpresoras .alert-info");
    private readonly By seleccionadas = By.CssSelector("ul.list-group li.list-group-item");
    private readonly By total = By.XPath("//p/strong[starts-with(normalize-space(.), 'Total:')]");
    private readonly By reservar = By.XPath("//button[normalize-space(.)='Reservar']");
    private readonly By seleccionVacia = By.XPath(
        "//p[normalize-space(.)='No has seleccionado ninguna impresora.']");
    private readonly WebDriverWait espera;

    public SelectImpresoras_PO(IWebDriver driver, ITestOutputHelper output)
        : base(driver, output)
    {
        espera = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException),
            typeof(StaleElementReferenceException));
    }

    public void AbrirDesdeMenu()
    {
        // El HTML del menú aparece antes de que Blazor pueda gestionar sus enlaces.
        espera.Until(d => d.FindElement(By.Id("menuPrincipal"))
            .GetDomAttribute("data-interactivo") == "true");
        WaitForBeingClickable(enlaceSeleccion);
        _driver.FindElement(enlaceSeleccion).Click();
        EsperarResultados();
    }

    public void AbrirDirectamente(string direccionWeb)
    {
        _driver.Navigate().GoToUrl(new Uri(new Uri(direccionWeb),
            "reservas/seleccionar"));
    }

    public bool SeMuestranResultados()
    {
        return _driver.FindElements(resultados).Any(e => e.Displayed);
    }

    public void Filtrar(string filtroNombre, string filtroTipo)
    {
        EsperarResultados();

        var campoNombre = _driver.FindElement(nombre);
        campoNombre.Clear();
        campoNombre.SendKeys(filtroNombre);
        campoNombre.SendKeys(Keys.Tab);

        new SelectElement(_driver.FindElement(tipo)).SelectByValue(filtroTipo);

        string? busquedaAnterior = _driver.FindElement(resultados)
            .GetDomAttribute("data-busqueda");

        WaitForBeingClickable(buscar);
        _driver.FindElement(buscar).Click();

        // Esperar a esta búsqueda, no leer los resultados de la anterior.
        espera.Until(d =>
        {
            var panel = d.FindElement(resultados);
            return panel.GetDomAttribute("data-busqueda") != busquedaAnterior
                && panel.GetDomAttribute("data-cargando") == "false";
        });
    }

    public List<ImpresoraMostrada> ObtenerImpresoras()
    {
        EsperarResultados();

        var errores = _driver.FindElements(error);
        if (errores.Count > 0)
            throw new InvalidOperationException(errores[0].Text);

        return _driver.FindElements(filas).Select(fila =>
        {
            var celdas = fila.FindElements(By.TagName("td"));
            return new ImpresoraMostrada(
                celdas[0].Text,
                celdas[1].Text,
                celdas[2].Text,
                celdas[3].Text,
                LeerPrecio(celdas[4].Text),
                LeerPrecio(celdas[5].Text));
        }).ToList();
    }

    public string ObtenerMensaje()
    {
        EsperarResultados();
        WaitForBeingVisible(mensaje);
        return _driver.FindElement(mensaje).Text;
    }

    public string ObtenerAviso()
    {
        EsperarResultados();
        return espera.Until(d => d.FindElement(By.CssSelector(".alert-warning")).Text);
    }

    public void AnadirImpresora(string nombreImpresora)
    {
        EsperarResultados();
        ObtenerFila(nombreImpresora).FindElement(By.TagName("button")).Click();
        espera.Until(d => ObtenerNombresSeleccionados().Contains(nombreImpresora));
    }

    public void QuitarImpresora(string nombreImpresora)
    {
        var elemento = _driver.FindElements(seleccionadas)
            .Single(e => LeerNombreSeleccionado(e) == nombreImpresora);
        elemento.FindElement(By.TagName("button")).Click();
        espera.Until(d => !ObtenerNombresSeleccionados().Contains(nombreImpresora));
    }

    public List<string> ObtenerNombresSeleccionados()
    {
        return _driver.FindElements(seleccionadas)
            .Select(LeerNombreSeleccionado).ToList();
    }

    public decimal ObtenerTotal()
    {
        WaitForBeingVisible(total);
        return LeerPrecio(_driver.FindElement(total).Text.Replace("Total:", ""));
    }

    public bool PuedeReservar()
    {
        WaitForBeingVisible(reservar);
        return _driver.FindElement(reservar).Enabled;
    }

    public void Reservar()
    {
        WaitForBeingClickable(reservar);
        _driver.FindElement(reservar).Click();
    }

    public bool PuedeAnadir(string nombreImpresora)
    {
        EsperarResultados();
        return ObtenerFila(nombreImpresora).FindElement(By.TagName("button")).Enabled;
    }

    public string ObtenerMensajeSeleccionVacia()
    {
        WaitForBeingVisible(seleccionVacia);
        return _driver.FindElement(seleccionVacia).Text;
    }

    private IWebElement ObtenerFila(string nombreImpresora)
    {
        return _driver.FindElements(filas).Single(fila =>
            fila.FindElements(By.TagName("td"))[0].Text == nombreImpresora);
    }

    private static string LeerNombreSeleccionado(IWebElement elemento)
    {
        return elemento.Text.Split('—')[0].Trim();
    }

    private void EsperarResultados()
    {
        try
        {
            espera.Until(d =>
            {
                var panel = d.FindElement(resultados);
                return panel.GetDomAttribute("data-interactivo") == "true"
                    && panel.GetDomAttribute("data-cargando") == "false";
            });
        }
        catch (WebDriverTimeoutException)
        {
            _output.WriteLine("URL al agotar la espera: " + _driver.Url);
            _output.WriteLine("Título de la página: " + _driver.Title);
            foreach (var elemento in _driver.FindElements(By.CssSelector(
                         "h1, .alert-danger, #blazor-error-ui")))
            {
                if (elemento.Displayed)
                    _output.WriteLine(elemento.Text);
            }
            throw;
        }
    }

    private static decimal LeerPrecio(string texto)
    {
        string numero = texto.Replace("€", "").Trim().Replace(',', '.');
        return decimal.Parse(numero, CultureInfo.InvariantCulture);
    }
}
