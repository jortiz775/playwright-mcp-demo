// ============================================================
//  PLAYWRIGHT — AUTOMATIZACIÓN DE NAVEGADOR (UI TESTS)
//  ============================================================
//  Playwright permite controlar navegadores reales (Chromium,
//  Firefox, WebKit) de forma programática para:
//    • Navegar páginas web
//    • Hacer clic, escribir, seleccionar elementos
//    • Tomar capturas de pantalla / grabaciones de video
//    • Verificar estado visual y funcional de la app
//
//  PLAYWRIGHT MCP (Model Context Protocol)
//  ----------------------------------------
//  Playwright tiene un servidor MCP oficial que expone sus
//  capacidades como "herramientas" que un agente de IA puede usar.
//  Esto permite a modelos como GitHub Copilot o Claude controlar
//  el navegador directamente: navegar, hacer clic, tomar screenshots,
//  rellenar formularios, etc., sin escribir código manualmente.
//  El servidor MCP actúa como puente entre el LLM y Playwright.
// ============================================================

using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace PlaywrightDemo;

/// <summary>
/// Pruebas de UI que controlan un navegador real.
/// Hereda de PageTest para obtener Page, Browser y Context listos.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class BrowserTests : PageTest
{
    // ----------------------------------------------------------
    // 1. NAVEGACIÓN Y TÍTULO DE PÁGINA
    // ----------------------------------------------------------
    [Test]
    public async Task VerificarTituloDePagina()
    {
        // Navega a la página de ejemplo de Playwright
        await Page.GotoAsync("https://playwright.dev");

        // Espera a que la página cargue completamente
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Verifica que el título contiene el texto esperado
        await Expect(Page).ToHaveTitleAsync(new System.Text.RegularExpressions.Regex("Playwright"));

        Console.WriteLine($"✅ Título: {await Page.TitleAsync()}");
    }

    // ----------------------------------------------------------
    // 2. CLIC EN ELEMENTO Y NAVEGACIÓN POR ENLACE
    // ----------------------------------------------------------
    [Test]
    public async Task HacerClicEnEnlace()
    {
        await Page.GotoAsync("https://playwright.dev");

        // Localiza el enlace "Docs" usando texto visible
        var docsLink = Page.GetByRole(AriaRole.Link, new() { Name = "Docs" }).First;

        // Hace clic y espera la navegación
        await docsLink.ClickAsync();

        // Verifica que la URL cambió a la sección de documentación
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/docs"));

        Console.WriteLine($"✅ URL actual: {Page.Url}");
    }

    // ----------------------------------------------------------
    // 3. RELLENAR FORMULARIO / BÚSQUEDA
    // ----------------------------------------------------------
    [Test]
    public async Task BuscarEnLaPagina()
    {
        await Page.GotoAsync("https://playwright.dev");

        // Abre la búsqueda con el botón de búsqueda
        var searchButton = Page.GetByRole(AriaRole.Button, new() { Name = "Search" });
        await searchButton.ClickAsync();

        // Escribe en el campo de búsqueda
        var searchInput = Page.GetByPlaceholder("Search docs");
        await searchInput.FillAsync("API testing");

        // Espera que aparezcan resultados
        await Page.WaitForSelectorAsync(".DocSearch-Hits", new() { Timeout = 5000 });

        Console.WriteLine("✅ Búsqueda completada, resultados encontrados");
    }

    // ----------------------------------------------------------
    // 4. SCREENSHOT — CAPTURA DE PANTALLA
    // ----------------------------------------------------------
    [Test]
    public async Task TomarCapturaDePantalla()
    {
        await Page.GotoAsync("https://example.com");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Captura pantalla completa
        var screenshotPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshot.png");
        await Page.ScreenshotAsync(new()
        {
            Path = screenshotPath,
            FullPage = true
        });

        Assert.That(File.Exists(screenshotPath), Is.True);
        Console.WriteLine($"✅ Screenshot guardado en: {screenshotPath}");
    }

    // ----------------------------------------------------------
    // 5. LOCATORS — FORMAS DE ENCONTRAR ELEMENTOS
    // ----------------------------------------------------------
    [Test]
    public async Task DemoDeLocators()
    {
        await Page.GotoAsync("https://example.com");

        // Por texto visible
        var heading = Page.GetByText("Example Domain");
        await Expect(heading).ToBeVisibleAsync();

        // Por rol ARIA (accesibilidad)
        var link = Page.GetByRole(AriaRole.Link, new() { Name = "Learn more" });
        await Expect(link).ToBeVisibleAsync();

        // Por selector CSS
        var paragraph = Page.Locator("p").First;
        var texto = await paragraph.InnerTextAsync();
        Assert.That(texto, Is.Not.Empty);

        Console.WriteLine($"✅ Párrafo encontrado: {texto[..50]}...");
    }

    // ----------------------------------------------------------
    // 6. ESPERAR ELEMENTOS DINÁMICOS (WAIT)
    // ----------------------------------------------------------
    [Test]
    public async Task EsperarElementoDinamico()
    {
        await Page.GotoAsync("https://example.com");

        // Playwright espera automáticamente que el elemento sea
        // visible, habilitado y estable antes de interactuar.
        // También puedes esperar manualmente:
        await Page.WaitForSelectorAsync("h1");

        var h1 = Page.Locator("h1");
        var titulo = await h1.InnerTextAsync();

        Assert.That(titulo, Is.EqualTo("Example Domain"));
        Console.WriteLine($"✅ H1 encontrado: {titulo}");
    }

    // ----------------------------------------------------------
    // 7. MULTIBROWSER — EJECUTAR EN FIREFOX
    // ----------------------------------------------------------
    [Test]
    public async Task PruebaEnFirefox()
    {
        // Crea una instancia explícita de Firefox
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Firefox.LaunchAsync(new() { Headless = true });
        var page = await browser.NewPageAsync();

        await page.GotoAsync("https://example.com");
        var title = await page.TitleAsync();

        Assert.That(title, Is.EqualTo("Example Domain"));
        Console.WriteLine($"✅ Firefox - Título: {title}");
    }

    // ----------------------------------------------------------
    // 8. INTERCEPTAR RED (MOCK / STUB)
    // ----------------------------------------------------------
    [Test]
    public async Task InterceptarPeticionesDeRed()
    {
        // Bloquea imágenes para acelerar la prueba
        await Page.RouteAsync("**/*.{png,jpg,jpeg,gif,webp,svg}", route =>
        {
            Console.WriteLine($"  🚫 Imagen bloqueada: {route.Request.Url}");
            return route.AbortAsync();
        });

        await Page.GotoAsync("https://playwright.dev");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        Console.WriteLine("✅ Página cargada sin imágenes (red interceptada)");
    }
}
