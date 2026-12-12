using AppForSEII.UIT.Shared;

namespace AppForSEII.UIT.CUReservarImpresoras;

public class Login_PO : PageObject
{
    private readonly By correo = By.Id("Input.Email");
    private readonly By clave = By.Id("Input.Password");

    public Login_PO(IWebDriver driver, ITestOutputHelper output) : base(driver, output)
    {
    }

    public void EsperarPagina()
    {
        var espera = new WebDriverWait(_driver, TimeSpan.FromSeconds(30));
        espera.IgnoreExceptionTypes(typeof(NoSuchElementException),
            typeof(StaleElementReferenceException));
        espera.Until(d => new Uri(d.Url).AbsolutePath == "/Account/Login"
            && d.FindElement(correo).Displayed && d.FindElement(clave).Displayed);
    }

    public bool EstaEnLogin()
    {
        return new Uri(_driver.Url).AbsolutePath == "/Account/Login"
            && _driver.FindElement(correo).Displayed && _driver.FindElement(clave).Displayed;
    }
}
