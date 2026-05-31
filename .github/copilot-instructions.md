# Instrucciones para el Agente — Playwright MCP

## Contexto del repositorio

Este workspace contiene un conjunto de pruebas con **Playwright para .NET (C#)** y un servidor **Playwright MCP** configurado para controlar el navegador directamente desde el agente.

---

## Servidores MCP disponibles

El archivo `.vscode/mcp.json` define 7 perfiles. Usa el correcto según la tarea:

| Servidor | Cuándo usarlo |
|---|---|
| `playwright` | Navegación general, demostrar al usuario (visible) |
| `playwright-headless` | Tareas rápidas de extracción de datos, CI |
| `playwright-firefox` | Verificar compatibilidad cross-browser |
| `playwright-mobile` | Inspeccionar versión móvil (iPhone 13 Pro) |
| `playwright-auth` | Páginas que requieren login (usa `.auth/storageState.json`) |
| `playwright-screenshot` | Solo capturar páginas, generar PDF |
| `playwright-webkit` | Simular Safari/iOS |

---

## Cómo usar las herramientas MCP de Playwright

### Flujo estándar para cualquier tarea de browser

```
1. browser_navigate   → ir a la URL
2. browser_snapshot   → obtener árbol de accesibilidad (ARIA) de la página
3. browser_click      → hacer clic usando el ref del snapshot
4. browser_type       → escribir texto en un campo
5. browser_snapshot   → verificar el resultado
```

### Regras clave

- **Siempre llama `browser_snapshot` antes de interactuar** — los refs de los elementos cambian con cada navegación.
- Usa `browser_snapshot` (árbol ARIA) en lugar de `browser_take_screenshot` para interacción — es más fiable y más rápido.
- Usa `browser_take_screenshot` solo para documentar visualmente o cuando el usuario quiera ver la página.
- Para formularios: usa `browser_type` con el ref del `<input>`, no el del `<label>`.
- Para selects: usa `browser_select_option`, no `browser_click`.

---

## Cuándo escribir código C# vs usar MCP

| Tarea | Usa |
|---|---|
| Explorar un sitio, buscar datos, rellenar un form puntualmente | MCP (agente directo) |
| Prueba repetible, CI/CD, aserciones complejas | C# (`dotnet test`) |
| Generar auth state una vez | `.\scripts\New-AuthState.ps1` |
| Reutilizar auth state en tests | `AuthStateTests.cs` o perfil `playwright-auth` |

---

## Comandos del proyecto C#

```powershell
# Compilar
cd PlaywrightDemo; dotnet build

# Ejecutar todos los tests
dotnet test --logger "console;verbosity=normal"

# Solo tests de API (sin browser)
dotnet test --filter "FullyQualifiedName~ApiTests"

# Solo tests de Auth
dotnet test --filter "Category=Auth"

# Generar auth state interactivo
.\scripts\New-AuthState.ps1

# Generar auth state para sitio específico
.\scripts\New-AuthState.ps1 -TargetUrl "https://github.com/login" -TimeoutSeconds 120
```

---

## Estructura del proyecto

```
Playwrite/
├── .vscode/
│   └── mcp.json              ← 7 perfiles de servidor MCP
├── .auth/
│   └── storageState.json     ← Sesión autenticada (generada, no en git)
├── scripts/
│   └── New-AuthState.ps1     ← Generador interactivo de auth state
├── PlaywrightDemo/
│   ├── BrowserTests.cs       ← UI automation (8 tests)
│   ├── ApiTests.cs           ← API testing HTTP (9 tests)
│   ├── AdvancedTests.cs      ← POM, móvil, JS, contextos (7 tests)
│   └── AuthStateTests.cs     ← Autenticación compartida MCP+C# (5 tests)
└── node_modules/
    └── @playwright/mcp/      ← Servidor MCP instalado localmente
```

---

## Sitio de demo para pruebas de auth

- URL: `https://practicetestautomation.com/practice-test-login/`
- Usuario: `student`
- Contraseña: `Password123`
- Página de éxito: `https://practicetestautomation.com/logged-in-successfully/`
