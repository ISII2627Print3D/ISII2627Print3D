using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace AppForSEII.UIT.CUReservarImpresoras;

// Los casos que cambian datos usan servicios propios y una base exclusiva de pruebas.
// No se añaden endpoints de borrado a la API de la aplicación.
public sealed class EntornoReservasFixture : IAsyncLifetime
{
    private const string BasePruebas = "Print3D_Reservas_UIT";
    private readonly string raiz = BuscarRaiz();
    private readonly string conexion = new SqlConnectionStringBuilder
    {
        DataSource = @"localhost\SQLEXPRESS",
        InitialCatalog = BasePruebas,
        IntegratedSecurity = true,
        Encrypt = true,
        TrustServerCertificate = true,
        ConnectTimeout = 10
    }.ConnectionString;
    private readonly ConcurrentQueue<string> registro = new();
    private Process? api;
    private Process? web;
    private bool basePreparada;

    public string DireccionApi { get; }
    public string DireccionWeb { get; }

    public EntornoReservasFixture()
    {
        int puertoApi = PuertoLibre();
        int puertoWeb;
        do { puertoWeb = PuertoLibre(); } while (puertoWeb == puertoApi);
        DireccionApi = $"http://127.0.0.1:{puertoApi}/";
        DireccionWeb = $"http://127.0.0.1:{puertoWeb}/";
    }

    public async Task InitializeAsync()
    {
        try
        {
            await ArrancarApiAsync();
            using (var cn = AbrirConexion()) { }
            basePreparada = true;
            RestablecerCatalogo();

            string proyectoWeb = Path.Combine(raiz, "src", "AppForSEII.Web");
            using var configuracion = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(proyectoWeb, "appsettings.json")));
            string identidadWeb = configuracion.RootElement
                .GetProperty("ConnectionStrings").GetProperty("DefaultConnection").GetString()
                ?? throw new InvalidOperationException("Falta la conexión de identidad de la web.");

            web = Arrancar("AppForSEII.Web", DireccionWeb, new Dictionary<string, string>
            {
                ["DBConnection2Use"] = "Local",
                ["ConnectionStrings__DefaultConnection"] = identidadWeb,
                ["AppForSEIIAPIClient_URL"] = DireccionApi
            });
            await EsperarServicioAsync(web, DireccionWeb + "Account/Login");
        }
        catch
        {
            Detener(web);
            web = null;
            Detener(api);
            api = null;
            throw;
        }
    }

    public async Task ArrancarApiAsync()
    {
        if (api != null && !api.HasExited)
            return;

        api?.Dispose();
        api = Arrancar("AppForSEII.API", DireccionApi, new Dictionary<string, string>
        {
            ["DBConnection2Use"] = "Local",
            ["ConnectionStrings__DefaultConnection"] = conexion
        });
        await EsperarServicioAsync(api, DireccionApi + "api/Impresoras/GetImpresorasForReserva");
    }

    public void DetenerApi()
    {
        Detener(api);
        api = null;
    }

    public void RestablecerCatalogo()
    {
        using var cn = AbrirConexion();
        using var transaccion = cn.BeginTransaction();
        using var comando = cn.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = """
            DELETE FROM dbo.LineasReserva;
            DELETE FROM dbo.ReservasImpresoras;
            DELETE FROM dbo.Impresoras3D;
            INSERT INTO dbo.Impresoras3D
                (Nombre, Modelo, Tipo, Descripcion, PrecioKilovatioHora, PrecioReserva)
            VALUES
                (N'Impresora Filamento 01', N'Modelo F1', 0,
                 N'Impresora de filamento para piezas y prototipos.', 0.1500, 3.00),
                (N'Impresora Resina 01', N'Modelo R1', 1,
                 N'Impresora de resina para modelos de detalle.', 0.1800, 5.00),
                (N'Impresora Polimero 01', N'Modelo P1', 2,
                 N'Impresora de polímero para piezas personalizadas.', 0.2000, 7.00);
            """;
        comando.ExecuteNonQuery();
        transaccion.Commit();
    }

    public void VaciarCatalogo()
    {
        using var cn = AbrirConexion();
        using var comando = cn.CreateCommand();
        comando.CommandText = "DELETE FROM dbo.Impresoras3D;";
        comando.ExecuteNonQuery();
    }

    public void EliminarImpresora(string nombre)
    {
        using var cn = AbrirConexion();
        using var comando = cn.CreateCommand();
        comando.CommandText = "DELETE FROM dbo.Impresoras3D WHERE Nombre = @nombre;";
        comando.Parameters.AddWithValue("@nombre", nombre);
        if (comando.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("No se ha eliminado la impresora de prueba esperada.");
    }

    public int ContarReservas()
    {
        using var cn = AbrirConexion();
        using var comando = cn.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM dbo.ReservasImpresoras;";
        return Convert.ToInt32(comando.ExecuteScalar());
    }

    public Task DisposeAsync()
    {
        Detener(web);
        web = null;
        Detener(api);
        api = null;
        if (basePreparada)
            RestablecerCatalogo();
        return Task.CompletedTask;
    }

    private SqlConnection AbrirConexion()
    {
        // Toda operación de preparación queda limitada a esta base local concreta.
        var opciones = new SqlConnectionStringBuilder(conexion);
        if (opciones.InitialCatalog != BasePruebas
            || opciones.DataSource != @"localhost\SQLEXPRESS" || !opciones.IntegratedSecurity)
            throw new InvalidOperationException("La preparación solo permite la base local de pruebas.");

        var cn = new SqlConnection(conexion);
        try
        {
            cn.Open();
            using var comprobar = cn.CreateCommand();
            comprobar.CommandText = "SELECT DB_NAME();";
            if (!string.Equals(comprobar.ExecuteScalar()?.ToString(), BasePruebas,
                    StringComparison.Ordinal))
                throw new InvalidOperationException("La conexión no corresponde a la base de pruebas.");
            return cn;
        }
        catch
        {
            cn.Dispose();
            throw;
        }
    }

    private Process Arrancar(string nombreProyecto, string direccion,
        Dictionary<string, string> variables)
    {
#if DEBUG
        const string configuracion = "Debug";
#else
        const string configuracion = "Release";
#endif
        string carpeta = Path.Combine(raiz, "src", nombreProyecto);
        string dll = Path.Combine(carpeta, "bin", configuracion, "net10.0", nombreProyecto + ".dll");
        if (!File.Exists(dll))
            throw new FileNotFoundException($"Compila primero el proyecto {nombreProyecto}.", dll);

        var inicio = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = carpeta,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        inicio.ArgumentList.Add(dll);
        inicio.ArgumentList.Add("--urls");
        inicio.ArgumentList.Add(direccion);
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        inicio.Environment["DOTNET_ENVIRONMENT"] = "Development";
        inicio.Environment["Logging__LogLevel__Default"] = "Warning";
        inicio.Environment.Remove("ASPNETCORE_HTTPS_PORT");
        inicio.Environment.Remove("HTTPS_PORT");
        inicio.Environment.Remove("UIT_PASSWORD");
        foreach (var variable in variables)
            inicio.Environment[variable.Key] = variable.Value;

        var proceso = new Process { StartInfo = inicio };
        proceso.OutputDataReceived += (_, e) => { if (e.Data != null) registro.Enqueue(e.Data); };
        proceso.ErrorDataReceived += (_, e) => { if (e.Data != null) registro.Enqueue(e.Data); };
        if (!proceso.Start())
            throw new InvalidOperationException($"No se ha podido arrancar {nombreProyecto}.");
        proceso.BeginOutputReadLine();
        proceso.BeginErrorReadLine();
        return proceso;
    }

    private async Task EsperarServicioAsync(Process proceso, string direccion)
    {
        using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var reloj = Stopwatch.StartNew();
        while (reloj.Elapsed < TimeSpan.FromSeconds(60) && !proceso.HasExited)
        {
            try
            {
                using var respuesta = await cliente.GetAsync(direccion);
                if (respuesta.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            await Task.Delay(200);
        }
        throw new InvalidOperationException(
            "No ha arrancado el servicio de pruebas. " + direccion + Environment.NewLine
            + string.Join(Environment.NewLine, registro.Take(30).Concat(registro.TakeLast(25))));
    }

    private static void Detener(Process? proceso)
    {
        if (proceso == null)
            return;
        try
        {
            if (!proceso.HasExited)
            {
                proceso.Kill(entireProcessTree: true);
                proceso.WaitForExit(10000);
            }
        }
        finally { proceso.Dispose(); }
    }

    private static int PuertoLibre()
    {
        var escucha = new TcpListener(IPAddress.Loopback, 0);
        escucha.Start();
        int puerto = ((IPEndPoint)escucha.LocalEndpoint).Port;
        escucha.Stop();
        return puerto;
    }

    private static string BuscarRaiz()
    {
        string? configurada = Environment.GetEnvironmentVariable("UIT_REPOSITORY_ROOT");
        if (!string.IsNullOrWhiteSpace(configurada)
            && Directory.Exists(Path.Combine(configurada, "src", "AppForSEII.API")))
            return Path.GetFullPath(configurada);

        for (var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
             carpeta != null; carpeta = carpeta.Parent)
        {
            if (Directory.Exists(Path.Combine(carpeta.FullName, "src", "AppForSEII.API")))
                return carpeta.FullName;
        }
        throw new DirectoryNotFoundException("No se encuentra la raíz del repositorio.");
    }
}
