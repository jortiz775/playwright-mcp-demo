# Playwright Demo — C# + MCP

A learning and demonstration project that combines **Playwright for .NET (C#)** automated tests with a **Playwright MCP server** so GitHub Copilot (or any MCP-capable AI agent) can control a real browser directly from the chat.

---

## Purpose

| Layer | What it does |
|---|---|
| **C# tests** (`PlaywrightDemo/`) | Repeatable, CI-friendly automated tests: UI, API, auth flows, Page Object Model |
| **Playwright MCP server** (`node_modules/@playwright/mcp`) | Exposes browser control as AI tools — the agent navigates, clicks, fills forms, and takes screenshots without writing code |

Together they let you explore Playwright concepts interactively (via the agent) and lock them down as automated tests (via `dotnet test`).

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org) (for the MCP server)
- PowerShell 7+ (for scripts)

---

## Setup

```powershell
# 1 — Install Node dependencies (MCP server)
npm install

# 2 — Restore NuGet packages and build
cd PlaywrightDemo
dotnet build

# 3 — Install Playwright browsers (run once)
pwsh bin/Debug/net8.0/playwright.ps1 install
```

---

## Running the tests

```powershell
# All tests
dotnet test --logger "console;verbosity=normal"

# UI / browser tests only
dotnet test --filter "FullyQualifiedName~BrowserTests"

# API tests (no browser needed)
dotnet test --filter "FullyQualifiedName~ApiTests"

# Advanced tests (POM, mobile, JS interop)
dotnet test --filter "FullyQualifiedName~AdvancedTests"

# Auth-state tests
dotnet test --filter "Category=Auth"
```

---

## Authenticated sessions

Some tests reuse a saved browser session so you only log in once.

```powershell
# Generate auth state interactively (opens a visible browser)
.\scripts\New-AuthState.ps1

# Or target a specific URL
.\scripts\New-AuthState.ps1 -TargetUrl "https://github.com/login" -TimeoutSeconds 120
```

The session is saved to `.auth/storageState.json`. **This file is excluded from git** — it contains cookies and tokens.

Demo credentials for the practice login site:
- URL: `https://practicetestautomation.com/practice-test-login/`
- Username: `student` / Password: `Password123`

---

## MCP server profiles

The `.vscode/mcp.json` file defines seven browser profiles for use in VS Code Copilot chat:

| Profile | Browser | Use case |
|---|---|---|
| `playwright` | Chromium (headed) | General navigation, demos |
| `playwright-headless` | Chromium (headless) | Fast data extraction, CI |
| `playwright-firefox` | Firefox | Cross-browser checks |
| `playwright-mobile` | Chromium (iPhone 13 Pro) | Mobile layout inspection |
| `playwright-auth` | Chromium + saved session | Pages that require login |
| `playwright-screenshot` | Chromium | Screenshots and PDF export |
| `playwright-webkit` | WebKit | Safari / iOS simulation |

### Typical agent workflow

```
1. browser_navigate   → go to URL
2. browser_snapshot   → get ARIA tree (use refs to identify elements)
3. browser_click      → click using the ref from the snapshot
4. browser_type       → type into an input field
5. browser_snapshot   → verify the result
```

---

## Project structure

```
Playwrite/
├── .vscode/
│   └── mcp.json              ← MCP server profiles
├── .auth/
│   └── storageState.json     ← Saved session (git-ignored)
├── scripts/
│   └── New-AuthState.ps1     ← Interactive auth state generator
├── PlaywrightDemo/
│   ├── BrowserTests.cs       ← UI automation (8 tests)
│   ├── ApiTests.cs           ← HTTP API testing (9 tests)
│   ├── AdvancedTests.cs      ← POM, mobile, JS interop (7 tests)
│   └── AuthStateTests.cs     ← Shared auth session tests (5 tests)
└── node_modules/
    └── @playwright/mcp/      ← MCP server (npm install)
```

---

## When to use the agent vs. write a test

| Scenario | Approach |
|---|---|
| Explore a site, fill a form once, scrape data ad-hoc | MCP via Copilot chat |
| Repeatable verification, CI/CD pipeline, assertions | C# test with `dotnet test` |
| Generate auth state once | `New-AuthState.ps1` |
| Reuse auth state in tests | `AuthStateTests.cs` or `playwright-auth` profile |
