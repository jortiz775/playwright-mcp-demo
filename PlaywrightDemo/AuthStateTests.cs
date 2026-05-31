// ============================================================
//  AUTH STATE GENERATOR & TESTS
//  ============================================================
//  Este archivo tiene dos responsabilidades:
//
//  1. AuthStateGenerator  ← Punto de entrada CLI que genera
//     .auth/storageState.json abriendo un navegador headed
//     y esperando que el usuario haga login manualmente.
//     Invocado por: scripts\New-AuthState.ps1
//
//  2. AuthStateTests ← Suite de pruebas NUnit que reutiliza
//     el storageState.json generado.
//     • El mismo archivo funciona para C# tests Y para el
//       servidor MCP (perfil "playwright-auth" en mcp.json).
//     • Patrón: generar auth UNA vez, reutilizar muchas.
// ============================================================

using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace PlaywrightDemo;

// ─────────────────────────────────────────────────────────────
//  GENERADOR DE AUTH STATE (ejecutado por New-AuthState.ps1)
//  Clase estática para que dotnet run pueda invocarla via args.
// ─────────────────────────────────────────────────────────────
public static class AuthStateGenerator
{
    /// <summary>
    /// Punto de entrada: dotnet run -- generate-auth [url] [statePath] [browser] [timeout]
    /// </summary>
    public static async Task RunAsync(string[] args)
    {
        if (args.Length < 1 || args[0] != "generate-auth")
            return;

        var targetUrl   = args.Length > 1 ? args[1] : "https://practicetestautomation.com/practice-test-login/";
        var statePath   = args.Length > 2 ? args[2] : ".auth/storageState.json";
        var browserName = args.Length > 3 ? args[3] : "chromium";
        var timeout     = args.Length > 4 ? int.Parse(args[4]) : 90;

        // Asegurar que el directorio existe
        var dir = Path.GetDirectoryName(statePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        using var playwright = await Playwright.CreateAsync();

        IBrowserType browserType = browserName.ToLower() switch
        {
            "firefox" => playwright.Firefox,
            "webkit"  => playwright.Webkit,
            _         => playwright.Chromium
        };

        // Abre HEADED para que el usuario pueda hacer login
        await using var browser = await browserType.LaunchAsync(new()
        {
            Headless = false,
            SlowMo   = 100          // leve delay para que sea legible
        });

        var context = await browser.NewContextAsync();
        var page    = await context.NewPageAsync();

        Console.WriteLine($"\n  🌐 Navegando a: {targetUrl}");
        await page.GotoAsync(targetUrl);

        Console.WriteLine($"  ⏳ Haz LOGIN ahora. Tienes {timeout} segundos...");
        Console.WriteLine("     (el script captura la sesión automáticamente al finalizar)\n");

        // Espera configurable para que el usuario haga login
        await Task.Delay(TimeSpan.FromSeconds(timeout));

        // Guarda el estado completo: cookies + localStorage + sessionStorage
        await context.StorageStateAsync(new() { Path = statePath });

        Console.WriteLine($"  ✅ Auth state guardado en: {statePath}");

        await context.CloseAsync();
    }
}

// ─────────────────────────────────────────────────────────────
//  PRUEBAS QUE REUTILIZAN EL AUTH STATE
//  Demuestran cómo compartir sesión entre:
//    • El servidor MCP  (perfil "playwright-auth")
//    • Las pruebas C#   (esta clase)
// ─────────────────────────────────────────────────────────────
[TestFixture]
[Category("Auth")]
public class AuthStateTests : BrowserTest
{
    private const string StateFile    = "../../../.auth/storageState.json";
    private const string LoginUrl     = "https://practicetestautomation.com/practice-test-login/";
    private const string SuccessUrl   = "https://practicetestautomation.com/logged-in-successfully/";

    // ──────────────────────────────────────────────────────────
    // SETUP: crea el context con el auth state pre-cargado
    // ──────────────────────────────────────────────────────────
    private IBrowserContext _context = null!;
    private IPage           _page    = null!;

    [SetUp]
    public async Task SetupAuthContext()
    {
        // Si no existe el auth state, lo generamos automáticamente
        // usando las credenciales conocidas del sitio de demo.
        if (!File.Exists(StateFile))
        {
            Console.WriteLine("  ⚠️  storageState.json no encontrado. Generándolo con credenciales demo...");
            await GenerateAuthStateForDemo();
        }

        // Crea el contexto del navegador cargando las cookies y localStorage
        // exactamente como si el usuario ya hubiera iniciado sesión.
        _context = await Browser.NewContextAsync(new()
        {
            StorageStatePath = StateFile
        });

        _page = await _context.NewPageAsync();
    }

    [TearDown]
    public async Task CloseContext() => await _context.CloseAsync();

    // ──────────────────────────────────────────────────────────
    // TEST 1: Verificar que la sesión ya está activa
    //         (sin hacer login explícito — lo hizo el auth state)
    // ──────────────────────────────────────────────────────────
    [Test]
    public async Task AuthState_SesionActiva_SinLoginExplicito()
    {
        // Navega directamente a la página protegida
        await _page.GotoAsync(SuccessUrl);

        // Debe mostrar el contenido de usuario logueado
        var heading = _page.Locator("h1, .post-title");
        await Microsoft.Playwright.Assertions.Expect(heading).ToBeVisibleAsync();

        var texto = await heading.InnerTextAsync();
        Console.WriteLine($"✅ Sesión activa — Página: {texto}");

        // Verifica que NO fue redirigido al login
        Assert.That(_page.Url, Does.Not.Contain("login"),
            "No debería redirigir al login — auth state debería estar activo");
    }

    // ──────────────────────────────────────────────────────────
    // TEST 2: Mismo auth state, múltiples páginas paralelas
    //         (varios tabs compartiendo la misma sesión)
    // ──────────────────────────────────────────────────────────
    [Test]
    public async Task AuthState_MultiplesTabs_MismaSesion()
    {
        var tab1 = await _context.NewPageAsync();
        var tab2 = await _context.NewPageAsync();

        // Ambos tabs usan la misma sesión autenticada
        await Task.WhenAll(
            tab1.GotoAsync(SuccessUrl),
            tab2.GotoAsync(SuccessUrl)
        );

        var url1 = tab1.Url;
        var url2 = tab2.Url;

        Console.WriteLine($"  Tab 1: {url1}");
        Console.WriteLine($"  Tab 2: {url2}");

        // Ninguno debe haber sido redirigido a login
        Assert.That(url1, Does.Not.Contain("login"));
        Assert.That(url2, Does.Not.Contain("login"));

        Console.WriteLine("✅ Dos tabs comparten la misma sesión autenticada");

        await tab1.CloseAsync();
        await tab2.CloseAsync();
    }

    // ──────────────────────────────────────────────────────────
    // TEST 3: Inspeccionar las cookies cargadas
    // ──────────────────────────────────────────────────────────
    [Test]
    public async Task AuthState_InspeccionarCookies()
    {
        var cookies = await _context.CookiesAsync();

        Console.WriteLine($"  Total cookies en sesión: {cookies.Count}");
        foreach (var cookie in cookies)
        {
            Console.WriteLine($"    🍪 {cookie.Name} = {cookie.Value[..Math.Min(30, cookie.Value.Length)]}...");
        }

        Assert.That(cookies.Count, Is.GreaterThan(0),
            "El auth state debería contener al menos una cookie");

        Console.WriteLine("✅ Cookies del auth state inspeccionadas correctamente");
    }

    // ──────────────────────────────────────────────────────────
    // TEST 4: Verificar localStorage cargado
    // ──────────────────────────────────────────────────────────
    [Test]
    public async Task AuthState_InspeccionarLocalStorage()
    {
        await _page.GotoAsync(SuccessUrl);

        // Inspecciona el localStorage desde JavaScript
        var keys = await _page.EvaluateAsync<string[]>(
            "Object.keys(localStorage)"
        );

        Console.WriteLine($"  Keys en localStorage: {keys.Length}");
        foreach (var key in keys)
        {
            var value = await _page.EvaluateAsync<string>($"localStorage.getItem('{key}')");
            Console.WriteLine($"    📦 {key} = {value?[..Math.Min(40, value?.Length ?? 0)]}");
        }

        // No hay assertion estricta — el localStorage puede estar vacío
        // dependiendo del sitio. Lo importante es que no hubo redirección.
        Assert.That(_page.Url, Does.Not.Contain("login"));
        Console.WriteLine("✅ localStorage inspeccionado correctamente");
    }

    // ──────────────────────────────────────────────────────────
    // TEST 5: Renovar el auth state automáticamente
    //         (útil en CI/CD para mantener sesiones frescas)
    // ──────────────────────────────────────────────────────────
    [Test]
    public async Task AuthState_RenovarSesion()
    {
        // Simula una visita que "refresca" la sesión
        await _page.GotoAsync(SuccessUrl);

        // Sobrescribe el auth state con el estado actual (renovado)
        var updatedStatePath = StateFile.Replace(".json", "_renewed.json");
        await _context.StorageStateAsync(new() { Path = updatedStatePath });

        Assert.That(File.Exists(updatedStatePath), Is.True);

        var info = new FileInfo(updatedStatePath);
        Console.WriteLine($"✅ Auth state renovado:");
        Console.WriteLine($"   Archivo: {updatedStatePath}");
        Console.WriteLine($"   Tamaño:  {info.Length / 1024.0:F1} KB");
        Console.WriteLine($"   Creado:  {info.LastWriteTime:yyyy-MM-dd HH:mm:ss}");

        // Limpieza del archivo temporal de prueba
        File.Delete(updatedStatePath);
    }

    // ──────────────────────────────────────────────────────────
    // HELPER: genera auth state programáticamente con creds demo
    // ──────────────────────────────────────────────────────────
    private async Task GenerateAuthStateForDemo()
    {
        // Credenciales públicas del sitio de práctica
        const string username = "student";
        const string password = "Password123";

        var dir = Path.GetDirectoryName(StateFile);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        await using var browser = await Playwright.Chromium.LaunchAsync(new() { Headless = true });
        var context = await browser.NewContextAsync();
        var page    = await context.NewPageAsync();

        await page.GotoAsync(LoginUrl);

        // Rellena formulario de login
        await page.GetByLabel("Username").FillAsync(username);
        await page.GetByLabel("Password").FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Submit" }).ClickAsync();

        // Espera la página de éxito
        await page.WaitForURLAsync(SuccessUrl, new() { Timeout = 10000 });

        // Guarda la sesión
        await context.StorageStateAsync(new() { Path = StateFile });
        Console.WriteLine($"  ✅ Auth state generado automáticamente: {StateFile}");

        await context.CloseAsync();
    }
}
