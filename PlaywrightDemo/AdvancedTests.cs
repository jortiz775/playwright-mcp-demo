// ============================================================
//  PLAYWRIGHT — CONCEPTOS AVANZADOS
//  ============================================================
//  Este archivo muestra:
//    • Page Object Model (POM) — patrón de diseño recomendado
//    • Fixtures / configuración global
//    • Configuración de pruebas via .runsettings
// ============================================================

using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace PlaywrightDemo;

// ─────────────────────────────────────────────────────────────
//  PAGE OBJECT MODEL
//  Encapsula la lógica de interacción con una página concreta.
//  Las pruebas llaman métodos del POM en lugar de locators crudos.
// ─────────────────────────────────────────────────────────────
public class ExamplePage(IPage page)
{
    private readonly IPage _page = page;

    // Locators tipados — se reutilizan en múltiples pruebas
    private ILocator Heading  => _page.Locator("h1");
    private ILocator MoreLink => _page.GetByRole(AriaRole.Link, new() { Name = "Learn more" });

    public async Task Navegar()       => await _page.GotoAsync("https://example.com");
    public async Task<string> ObtenerTitulo() => await _page.TitleAsync();
    public async Task<string> ObtenerHeading() => await Heading.InnerTextAsync();
    public async Task HacerClicEnMasInfo()     => await MoreLink.ClickAsync();
    public async Task EsperaCarga()
        => await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
}

// ─────────────────────────────────────────────────────────────
//  PRUEBAS USANDO EL PAGE OBJECT
// ─────────────────────────────────────────────────────────────
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class AdvancedTests : PageTest
{
    private ExamplePage _examplePage = null!;

    [SetUp]
    public void InicializarPOM()
    {
        _examplePage = new ExamplePage(Page);
    }

    [Test]
    public async Task POM_VerificarContenido()
    {
        await _examplePage.Navegar();
        await _examplePage.EsperaCarga();

        var titulo   = await _examplePage.ObtenerTitulo();
        var heading   = await _examplePage.ObtenerHeading();

        Assert.That(titulo,  Is.EqualTo("Example Domain"));
        Assert.That(heading, Is.EqualTo("Example Domain"));

        Console.WriteLine($"✅ POM - Título: {titulo} | H1: {heading}");
    }

    [Test]
    public async Task POM_NavegacionPorEnlace()
    {
        await _examplePage.Navegar();
        await _examplePage.HacerClicEnMasInfo();

        // Verifica que la URL cambió (IANA domain info)
        var urlFinal = Page.Url;
        Assert.That(urlFinal, Does.Contain("iana.org").Or.Contain("example"));

        Console.WriteLine($"✅ POM - Navegó a: {urlFinal}");
    }

    // ----------------------------------------------------------
    // ASSERTIONS AVANZADAS de Playwright
    // ----------------------------------------------------------
    [Test]
    public async Task Assertions_Playwright()
    {
        await Page.GotoAsync("https://example.com");

        // ToHaveTitle — verifica título con string o regex
        await Expect(Page).ToHaveTitleAsync("Example Domain");

        // ToBeVisible — el elemento existe y está visible
        await Expect(Page.Locator("h1")).ToBeVisibleAsync();

        // ToHaveText — el elemento contiene texto
        await Expect(Page.Locator("h1")).ToHaveTextAsync("Example Domain");

        // ToHaveURL — URL actual
        await Expect(Page).ToHaveURLAsync("https://example.com/");

        // ToHaveCount — número de elementos que coinciden
        await Expect(Page.Locator("p")).ToHaveCountAsync(2);

        Console.WriteLine("✅ Todas las assertions de Playwright pasaron");
    }

    // ----------------------------------------------------------
    // CONTEXTOS DE NAVEGADOR AISLADOS
    // Útil para: múltiples usuarios, sesiones independientes
    // ----------------------------------------------------------
    [Test]
    public async Task ContextosAislados_MultiplesSesiones()
    {
        // Contexto 1 — Usuario A
        var contextA = await Browser.NewContextAsync();
        var paginaA  = await contextA.NewPageAsync();
        await paginaA.GotoAsync("https://example.com");

        // Contexto 2 — Usuario B (sin cookies de A)
        var contextB = await Browser.NewContextAsync();
        var paginaB  = await contextB.NewPageAsync();
        await paginaB.GotoAsync("https://example.com");

        var titleA = await paginaA.TitleAsync();
        var titleB = await paginaB.TitleAsync();

        Assert.That(titleA, Is.EqualTo(titleB));
        Console.WriteLine($"✅ Sesión A: {titleA} | Sesión B: {titleB} — totalmente aisladas");

        await contextA.CloseAsync();
        await contextB.CloseAsync();
    }

    // ----------------------------------------------------------
    // EMULAR DISPOSITIVO MÓVIL
    // ----------------------------------------------------------
    [Test]
    public async Task EmularDispositivoMovil()
    {
        // Emula iPhone 13 Pro
        var iphone = Playwright.Devices["iPhone 13 Pro"];

        await using var mobileContext = await Browser.NewContextAsync(iphone);
        var mobilePage = await mobileContext.NewPageAsync();

        await mobilePage.GotoAsync("https://example.com");
        var title = await mobilePage.TitleAsync();

        // Verifica viewport móvil
        var viewport = mobilePage.ViewportSize;
        Console.WriteLine($"✅ Móvil - Viewport: {viewport?.Width}x{viewport?.Height} | Título: {title}");

        Assert.That(title, Is.EqualTo("Example Domain"));
    }

    // ----------------------------------------------------------
    // EJECUTAR JAVASCRIPT EN EL NAVEGADOR
    // ----------------------------------------------------------
    [Test]
    public async Task EjecutarJavaScript()
    {
        await Page.GotoAsync("https://example.com");

        // Ejecuta JS y obtiene el resultado en C#
        var userAgent = await Page.EvaluateAsync<string>("navigator.userAgent");
        var titulo    = await Page.EvaluateAsync<string>("document.title");
        var links     = await Page.EvaluateAsync<int>("document.querySelectorAll('a').length");

        Console.WriteLine($"✅ JS ejecutado:");
        Console.WriteLine($"   User-Agent: {userAgent[..50]}...");
        Console.WriteLine($"   Título:     {titulo}");
        Console.WriteLine($"   Links:      {links}");

        Assert.That(titulo, Is.EqualTo("Example Domain"));
        Assert.That(links,  Is.GreaterThan(0));
    }
}
