using System.Globalization;
using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.CUReservarImpresoras;

public class DetailReserva_PO : PageObject
{
    private readonly By datos = By.CssSelector("dl.row");
    private readonly By filas = By.CssSelector(".table-responsive table tbody tr");
    private readonly By total = By.XPath("//p/strong[starts-with(normalize-space(.), 'Total:')]");
    private readonly By volver = By.LinkText("Volver a selección");
    private readonly By error = By.CssSelector(".alert-danger");
    private readonly WebDriverWait espera;

    public DetailReserva_PO(IWebDriver driver, ITestOutputHelper output)
        : base(driver, output)
    {
        espera = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException),
            typeof(StaleElementReferenceException));
    }

    public void EsperarPagina()
    {
        espera.Until(d => new Uri(d.Url).AbsolutePath.StartsWith("/reservas/detalle/")
            && d.FindElements(datos).Any(e => e.Displayed));
    }

    public void AbrirDirectamente(string direccionWeb, int id)
    {
        _driver.Navigate().GoToUrl(new Uri(new Uri(direccionWeb), $"reservas/detalle/{id}"));
    }

    public string ObtenerError()
    {
        espera.Until(d => new Uri(d.Url).AbsolutePath.StartsWith("/reservas/detalle/")
            && d.FindElements(error).Any(e => e.Displayed));
        return _driver.FindElement(error).Text;
    }

    public bool SeMuestranDatos()
    {
        return _driver.FindElements(datos).Any(e => e.Displayed);
    }

    public bool SePuedeVolver()
    {
        return _driver.FindElements(volver).Any(e => e.Displayed && e.Enabled);
    }

    public DatosReservaMostrados ObtenerDatos()
    {
        EsperarPagina();
        return new DatosReservaMostrados(
            LeerDato("Nombre"), LeerDato("Apellidos"),
            LeerDato("Dirección de facturación"), LeerDato("Método de pago"),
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
                celdas[4].Text, LeerPrecio(celdas[5].Text),
                LeerPrecio(celdas[6].Text), LeerPrecio(celdas[7].Text));
        }).ToList();
    }

    public int ObtenerIdMostrado()
    {
        return int.Parse(LeerDato("Identificador"), CultureInfo.InvariantCulture);
    }

    public int ObtenerIdDeDireccion()
    {
        string id = new Uri(_driver.Url).AbsolutePath.TrimEnd('/').Split('/').Last();
        return int.Parse(id, CultureInfo.InvariantCulture);
    }

    public string ObtenerFecha()
    {
        return LeerDato("Fecha");
    }

    public void VolverSeleccion()
    {
        WaitForBeingClickable(volver);
        _driver.FindElement(volver).Click();
    }

    private string LeerDato(string etiqueta)
    {
        EsperarPagina();
        return _driver.FindElement(By.XPath(
            $"//dt[normalize-space(.)='{etiqueta}']/following-sibling::dd[1]")).Text;
    }

    private static decimal LeerPrecio(string texto)
    {
        string numero = texto.Replace("€", "").Trim().Replace(',', '.');
        return decimal.Parse(numero, CultureInfo.InvariantCulture);
    }
}
