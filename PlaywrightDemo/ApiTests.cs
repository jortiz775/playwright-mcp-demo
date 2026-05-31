// ============================================================
//  PLAYWRIGHT — PRUEBAS DE API (API TESTING)
//  ============================================================
//  Playwright incluye un cliente HTTP integrado llamado
//  APIRequestContext que permite:
//    • Hacer peticiones GET, POST, PUT, PATCH, DELETE
//    • Manejar headers, cookies y autenticación
//    • Compartir sesión/cookies entre UI y API en la misma prueba
//    • Verificar respuestas JSON, status codes y headers
//
//  La API pública que usamos como ejemplo es:
//    https://jsonplaceholder.typicode.com  (fake REST API)
// ============================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace PlaywrightDemo;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class ApiTests : PlaywrightTest            // PlaywrightTest = base sin browser
{
    private IAPIRequestContext _api = null!;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // ----------------------------------------------------------
    // SETUP: crea el contexto HTTP antes de cada prueba
    // ----------------------------------------------------------
    [SetUp]
    public async Task CrearContextoApi()
    {
        _api = await Playwright.APIRequest.NewContextAsync(new()
        {
            // URL base — se antepone a todas las rutas relativas
            BaseURL = "https://jsonplaceholder.typicode.com",

            // Headers globales para todas las peticiones
            ExtraHTTPHeaders = new Dictionary<string, string>
            {
                ["Accept"]       = "application/json",
                ["Content-Type"] = "application/json"
            }
        });
    }

    [TearDown]
    public async Task DisposeApi()
    {
        await _api.DisposeAsync();
    }

    // ----------------------------------------------------------
    // 1. GET — Obtener un recurso
    // ----------------------------------------------------------
    [Test]
    public async Task Get_ObtenerPost()
    {
        // Petición GET a /posts/1
        var response = await _api.GetAsync("/posts/1");

        // Verificar status code 200
        Assert.That(response.Status, Is.EqualTo(200), "Esperado HTTP 200");

        // Deserializar el cuerpo JSON
        var body = await response.JsonAsync<Post>();

        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Id, Is.EqualTo(1));
        Assert.That(body.Title, Is.Not.Empty);

        Console.WriteLine($"✅ GET Post #{body.Id}: {body.Title}");
    }

    // ----------------------------------------------------------
    // 2. GET lista — Verificar colección
    // ----------------------------------------------------------
    [Test]
    public async Task Get_ListaDePosts()
    {
        var response = await _api.GetAsync("/posts");

        Assert.That(response.Status, Is.EqualTo(200));

        // Verificar header de Content-Type
        var contentType = response.Headers["content-type"];
        Assert.That(contentType, Does.Contain("application/json"));

        // Parsear como lista
        var json = await response.JsonAsync<JsonElement>();
        var posts = json.EnumerateArray().ToList();

        Assert.That(posts.Count, Is.EqualTo(100), "JSONPlaceholder devuelve 100 posts");
        Console.WriteLine($"✅ GET /posts → {posts.Count} posts recibidos");
    }

    // ----------------------------------------------------------
    // 3. POST — Crear recurso
    // ----------------------------------------------------------
    [Test]
    public async Task Post_CrearNuevoPost()
    {
        var nuevoPost = new
        {
            title  = "Mi prueba con Playwright",
            body   = "Playwright es increíble para pruebas de API",
            userId = 1
        };

        var response = await _api.PostAsync("/posts", new APIRequestContextOptions
        {
            DataObject = nuevoPost          // Playwright serializa a JSON automáticamente
        });

        // JSONPlaceholder devuelve 201 Created al crear recursos
        Assert.That(response.Status, Is.EqualTo(201));

        var creado = await response.JsonAsync<Post>();

        Assert.That(creado!.Title, Is.EqualTo(nuevoPost.title));
        Assert.That(creado.Id, Is.GreaterThan(0));   // ID asignado por el servidor

        Console.WriteLine($"✅ POST → Recurso creado con ID: {creado.Id}");
    }

    // ----------------------------------------------------------
    // 4. PUT — Reemplazar un recurso completo
    // ----------------------------------------------------------
    [Test]
    public async Task Put_ActualizarPostCompleto()
    {
        var postActualizado = new
        {
            id     = 1,
            title  = "Título actualizado",
            body   = "Cuerpo actualizado",
            userId = 1
        };

        var response = await _api.PutAsync("/posts/1", new APIRequestContextOptions
        {
            DataObject = postActualizado
        });

        Assert.That(response.Status, Is.EqualTo(200));

        var resultado = await response.JsonAsync<Post>();
        Assert.That(resultado!.Title, Is.EqualTo("Título actualizado"));

        Console.WriteLine($"✅ PUT /posts/1 → Título: {resultado.Title}");
    }

    // ----------------------------------------------------------
    // 5. PATCH — Actualizar campo parcial
    // ----------------------------------------------------------
    [Test]
    public async Task Patch_ActualizarSoloElTitulo()
    {
        var response = await _api.PatchAsync("/posts/1", new APIRequestContextOptions
        {
            DataObject = new { title = "Solo cambié el título" }
        });

        Assert.That(response.Status, Is.EqualTo(200));

        var resultado = await response.JsonAsync<Post>();
        Assert.That(resultado!.Title, Is.EqualTo("Solo cambié el título"));

        Console.WriteLine($"✅ PATCH /posts/1 → Nuevo título: {resultado.Title}");
    }

    // ----------------------------------------------------------
    // 6. DELETE — Eliminar recurso
    // ----------------------------------------------------------
    [Test]
    public async Task Delete_EliminarPost()
    {
        var response = await _api.DeleteAsync("/posts/1");

        // 200 OK tras eliminar (comportamiento de JSONPlaceholder)
        Assert.That(response.Status, Is.EqualTo(200));

        Console.WriteLine("✅ DELETE /posts/1 → Recurso eliminado");
    }

    // ----------------------------------------------------------
    // 7. QUERY PARAMS — Filtrar resultados
    // ----------------------------------------------------------
    [Test]
    public async Task Get_FiltrarPorUsuario()
    {
        // Filtra posts del usuario 1 mediante query string
        var response = await _api.GetAsync("/posts?userId=1");

        Assert.That(response.Status, Is.EqualTo(200));

        var json = await response.JsonAsync<JsonElement>();
        var posts = json.EnumerateArray().ToList();

        // Todos los posts deben pertenecer al usuario 1
        Assert.That(posts.All(p => p.GetProperty("userId").GetInt32() == 1), Is.True);
        Console.WriteLine($"✅ GET /posts?userId=1 → {posts.Count} posts del usuario 1");
    }

    // ----------------------------------------------------------
    // 8. ENCADENAMIENTO DE PETICIONES (flujo realista)
    //    Crear → leer → verificar
    // ----------------------------------------------------------
    [Test]
    public async Task FlujoCompleto_CrearYVerificar()
    {
        // Paso 1: Crear un comentario
        var createResponse = await _api.PostAsync("/comments", new APIRequestContextOptions
        {
            DataObject = new
            {
                postId = 1,
                name   = "Prueba automatizada",
                email  = "test@playwright.dev",
                body   = "Comentario creado por Playwright"
            }
        });

        Assert.That(createResponse.Status, Is.EqualTo(201));
        var comentario = await createResponse.JsonAsync<Comment>();
        Console.WriteLine($"  ➡️  Comentario creado con ID: {comentario!.Id}");

        // Paso 2: Obtener todos los comentarios del post
        var listResponse = await _api.GetAsync($"/posts/1/comments");
        Assert.That(listResponse.Status, Is.EqualTo(200));

        var lista = await listResponse.JsonAsync<JsonElement>();
        var count = lista.EnumerateArray().Count();
        Console.WriteLine($"  ➡️  El post tiene {count} comentarios");

        Console.WriteLine("✅ Flujo completo ejecutado correctamente");
    }

    // ----------------------------------------------------------
    // 9. PRUEBA MIXTA: API + UI en la misma prueba
    //    Crea datos vía API y luego verifica en el navegador
    //    (Ejemplo conceptual — el sitio real no lo soporta,
    //     pero el patrón es válido para aplicaciones propias)
    // ----------------------------------------------------------
    [Test]
    public async Task ConceptoMixto_ApiMasUI()
    {
        // ► Fase API: prepara datos
        var response = await _api.GetAsync("/users/1");
        Assert.That(response.Status, Is.EqualTo(200));
        var usuario = await response.JsonAsync<JsonElement>();
        var nombre = usuario.GetProperty("name").GetString();

        Console.WriteLine($"  ➡️  API: usuario obtenido → {nombre}");

        // ► Fase UI: usa esos datos en el navegador
        //   (En un proyecto real abrirías tu propia app y harías login
        //    con las credenciales que devolvió la API)
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var page = await browser.NewPageAsync();

        await page.GotoAsync("https://example.com");
        var title = await page.TitleAsync();

        Assert.That(title, Is.Not.Empty);
        Console.WriteLine($"  ➡️  UI: página cargada → {title}");
        Console.WriteLine("✅ Prueba mixta API + UI completada");
    }

    // ----------------------------------------------------------
    // MODELOS (DTOs)
    // [JsonPropertyName] mapea campos camelCase del JSON a
    // propiedades PascalCase de C# sin opciones adicionales.
    // ----------------------------------------------------------
    private record Post(
        [property: JsonPropertyName("id")]     int    Id,
        [property: JsonPropertyName("title")]  string Title,
        [property: JsonPropertyName("body")]   string Body,
        [property: JsonPropertyName("userId")] int    UserId);

    private record Comment(
        [property: JsonPropertyName("id")]     int    Id,
        [property: JsonPropertyName("postId")] int    PostId,
        [property: JsonPropertyName("name")]   string Name,
        [property: JsonPropertyName("email")]  string Email,
        [property: JsonPropertyName("body")]   string Body);
}
