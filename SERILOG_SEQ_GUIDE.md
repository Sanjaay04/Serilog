# Serilog & Seq Integration Guide (POC)

This document provides a comprehensive, step-by-step guide to setting up structured logging with **Serilog** and **Seq** in a .NET solution featuring a **Blazor WebAssembly** frontend and an **ASP.NET Core Web API** backend with **Entity Framework Core**.

---

## 🔍 What is Seq and Why Use It?

**Seq** is a self-hosted search engine for **structured log data**. While standard logging (like console or file) just writes lines of text, Seq works by indexing **JSON objects** sent by Serilog.

### **Key Benefits of Using Seq:**
1.  **Search & Filter**: Instead of searching for "Failed to create product" in a 1GB text file, you can filter by properties like `Price > 100` or `Environment == 'Production'`.
2.  **Structured Events**: It preserves the original data types. A number remains a number, and an object remains a searchable JSON structure.
3.  **Real-Time Dashboards**: You can quickly create charts to see things like "API requests per minute" or "Number of validation errors today."
4.  **Alerting**: Seq can be configured to send Slack or email notifications when a critical error occurs.
5.  **Clean Logs**: It group similar logs together, making it easier to spot trends and recurring bugs.

---

## 🚀 Prerequisites

1.  **Install Seq**: 
    -   Download from [datalust.co/seq](https://datalust.co/download).
    -   Or run via Docker: `docker run --name seq -d --restart unless-stopped -e ACCEPT_EULA=Y -p 5341:80 datalust/seq`.
    -   Verify by navigating to `http://localhost:5341`.

---

## 🛠️ Step 1: Backend API Configuration (`SerilogSEQ.API`)

### 1.1 Install NuGet Packages
Run the following commands in your API project directory:
```powershell
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.Seq
dotnet add package Serilog.Settings.Configuration
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
```

### 1.2 Configure `Program.cs`
Setting up Serilog and Seq requires initializing the logger *before* the application starts.
```csharp
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 1. Initialize Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.Seq("http://localhost:5341") // Your Seq URL
    .CreateLogger();

// 2. Register Serilog as the logging provider
builder.Host.UseSerilog();

// 3. Configure CORS (Required for Blazor Wasm)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorOrigin",
        policy => policy.WithOrigins("https://localhost:7052") // Blazor's URL
                        .AllowAnyMethod()
                        .AllowAnyHeader());
});

builder.Services.AddControllers();
var app = builder.Build();
app.UseCors("AllowBlazorOrigin"); // Use CORS before MapControllers
app.MapControllers();
app.Run();

### 💡 **What’s happening here?**
*   **Initialization**: `Log.Logger` sets up the global logger instance. This replaces default .NET logging with Serilog, capturing everything from startup errors to system logs.
*   **Seq Sink**: `.WriteTo.Seq(...)` tells the API to send every log event over HTTP to your Seq server. 
*   **CORS**: Essential for cross-project communication. Since the Blazor app and API run on different ports, the browser blocks requests unless the API "trusts" the Blazor port.

---

## 📝 Step 2: CRUD with Structured Logging

### 2.1 The Controller Implementation
Inject `ILogger<T>` into your controller and use structured logging (passing objects with `@`) to enrich your Seq logs.
```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProductController> _logger;
    public ProductController(AppDbContext context, ILogger<ProductController> logger)
    {
        _context = context;
        _logger = logger;
    }
    [HttpPost]
    public async Task<IActionResult> Create(Product product)
    {
        // 🚨 Warning Logging for validation failures
        if (string.IsNullOrWhiteSpace(product.Name) || product.Price <= 0)
        {
            _logger.LogWarning("Validation failed for Create: {@Product}", product);
            return BadRequest("Name is required and Price must be positive.");
        }

        // ✅ Information Logging for success
        _logger.LogInformation("Creating product: {@Product}", product);
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Product created with Id: {Id}", product.Id);

        return Ok(product);
    }
}
```

### 💡 **What’s happening here?**
*   **Structured Logging (`@Product`)**: The `@` symbol tells Serilog to **serialize the entire object** as JSON. Instead of a simple text message, Seq receives the full data structure, allowing you to filter by properties like `Price` or `Name`.
*   **Log Levels**: `LogInformation` is used for successful operations, while `LogWarning` captures data entry mistakes without crashing the app.

---

## 🌐 Step 3: Blazor WebAssembly Configuration (`Serilog`)

### 3.1 Install NuGet Packages
```powershell
dotnet add package Microsoft.Extensions.Http
```

### 3.2 Configure `Program.cs`
Use **Named HttpClients** to prevent port conflicts with local resources.

```csharp
// Default client for local static files (e.g., weather.json)
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Named client for the Backend API
builder.Services.AddHttpClient("API", client =>
{
    client.BaseAddress = new Uri("https://localhost:7274/");
});
```

### 3.3 Consuming the API in Razor Components
Inject `IHttpClientFactory` and create the "API" client.

```razor
@inject IHttpClientFactory ClientFactory

@code {
    private async Task SaveData()
    {
        var http = ClientFactory.CreateClient("API");
        var response = await http.PostAsJsonAsync("api/product", myProduct);
    }
}
```

### 💡 **What’s happening here?**
*   **Named Client**: Blazor apps normally use one `HttpClient`. By using a **Named Client**, you create a dedicated "channel" for your backend API while leaving the default client available for internal frontend resources.
*   **IHttpClientFactory**: This manages the lifecycle of `HttpClient` instances, preventing "socket exhaustion" and improving performance.

---

## 🔍 How to Filter Logs in Seq (Examples)

One of the main reasons to use Seq is its powerful query language. Since we are using **Structured Logging** with the `@` symbol, Seq understands the properties of your objects.

### **Common Query Examples:**

1.  **Find specific products by name:**
    ```sql
    Product.Name == "Laptop"
    ```

2.  **Filter by price range:**
    ```sql
    Product.Price > 1000
    ```

3.  **Find all validation warnings:**
    ```sql
    @Level == "Warning" and Product.Name is null
    ```

4.  **Search for partial text in Name:**
    ```sql
    Product.Name contains "Phone"
    ```

5.  **Filter by product ID:**
    ```sql
    ProductId == 5
    ```

> **Tip:** You can click on any property in the Seq UI to automatically add it to your current filter.

---

## ⚠️ Common Pitfalls

### 1. Assembly Naming Collision
Do **NOT** name your project exactly `Serilog`. This produces a `Serilog.dll` that conflicts with the actual Serilog library DLL. If your project is named `Serilog`, use the following in your `.csproj`:
```xml
<PropertyGroup>
    <AssemblyName>SerilogUI</AssemblyName> <!-- Prevents collision -->
</PropertyGroup>
```

### 2. CORS Placement
`app.UseCors()` **must** be placed after `app.UseRouting()` but **before** `app.MapControllers()`. If placed incorrectly, the browser will block every request.

---

## ✅ Testing the Integration

1.  Run the API and Blazor projects.
2.  Submit an empty form.
3.  Open **Seq Dashboard** (`http://localhost:5341`).
4.  You will see a **Warning** event containing the detailed JSON representation of the failed request.

---
*Created by Antigravity AI Assistant.*
