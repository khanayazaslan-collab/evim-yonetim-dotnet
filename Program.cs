using System.Security.Claims;
using EvimYonetim.Data;
using EvimYonetim.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Uygulama bazen Visual Studio tarafindan bin/Debug/net8.0 klasorunden
// baslatilabiliyor. wwwroot klasorunu bulup ContentRoot'u proje kokune al.
static string? FindProjectRootWithWebRoot()
{
    var starts = new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
    foreach (var start in starts)
    {
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "wwwroot")))
                return directory.FullName;
            directory = directory.Parent;
        }
    }
    return null;
}

var projectRoot = FindProjectRootWithWebRoot();
if (projectRoot is not null)
{
    builder.WebHost.UseContentRoot(projectRoot);
}

builder.Services.AddDbContext<EvimDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("EvimDb")));
builder.Services.AddProblemDetails();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "Evim.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", application = "Evim Yönetim Sistemi", backend = "ASP.NET Core / C#" }));

// Authentication: the first registered account becomes Admin; later accounts become Member.
app.MapPost("/api/auth/register", async (RegisterRequest input, EvimDbContext db, IPasswordHasher<AppUser> hasher) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrWhiteSpace(input.Password))
        return Results.BadRequest(new { message = "Ad, e-posta ve şifre alanları zorunludur." });
    if (input.Password.Length < 8)
        return Results.BadRequest(new { message = "Şifre en az 8 karakter olmalıdır." });
    var email = input.Email.Trim().ToLowerInvariant();
    if (await db.Users.AnyAsync(x => x.Email == email))
        return Results.Conflict(new { message = "Bu e-posta adresi zaten kayıtlı." });
    var user = new AppUser { Name = input.Name.Trim(), Email = email, Role = await db.Users.AnyAsync() ? "Member" : "Admin" };
    user.PasswordHash = hasher.HashPassword(user, input.Password);
    db.Users.Add(user);
    await db.SaveChangesAsync();
    return Results.Ok(new { message = user.Role == "Admin" ? "İlk hesap yönetici olarak oluşturuldu. Giriş yapabilirsin." : "Hesap oluşturuldu. Giriş yapabilirsin." });
});

app.MapPost("/api/auth/login", async (LoginRequest input, EvimDbContext db, IPasswordHasher<AppUser> hasher, HttpContext http) =>
{
    var email = (input.Email ?? "").Trim().ToLowerInvariant();
    var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email);
    if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password ?? "") == PasswordVerificationResult.Failed)
        return Results.Unauthorized();
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.Name),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.Role, user.Role)
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Ok(new { id = user.Id, name = user.Name, email = user.Email, role = user.Role });
});
app.MapPost("/api/auth/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { message = "Oturum kapatıldı." });
}).RequireAuthorization();
app.MapGet("/api/auth/me", (ClaimsPrincipal user) => Results.Ok(new
{
    name = user.Identity?.Name,
    email = user.FindFirstValue(ClaimTypes.Email),
    role = user.FindFirstValue(ClaimTypes.Role)
})).RequireAuthorization();

// Dashboard
app.MapGet("/api/dashboard", async (EvimDbContext db) =>
{
    var today = DateOnly.FromDateTime(DateTime.Today);
    var monthStart = new DateOnly(today.Year, today.Month, 1);
    var monthEnd = monthStart.AddMonths(1);
    var pendingTasks = await db.Tasks.CountAsync(t => t.Status != "Tamamlandı");
    var lowStock = await db.Inventory.CountAsync(i => i.Quantity <= i.MinimumQuantity);
    var monthlyExpenses = await db.Expenses.Where(e => e.ExpenseDate >= monthStart && e.ExpenseDate < monthEnd)
        .Select(e => (decimal?)e.Amount).SumAsync() ?? 0;
    return Results.Ok(new { pendingTasks, lowStock, monthlyExpenses, totalTasks = await db.Tasks.CountAsync() });
}).RequireAuthorization();

// Tasks
app.MapGet("/api/tasks", async (EvimDbContext db) => Results.Ok(await db.Tasks.OrderBy(t => t.DueDate).ThenBy(t => t.Id).ToListAsync())).RequireAuthorization();
app.MapPost("/api/tasks", async (TaskItem input, EvimDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Title)) return Results.BadRequest(new { message = "Görev başlığı zorunludur." });
    var task = new TaskItem { Title = input.Title.Trim(), Description = input.Description?.Trim(), Priority = input.Priority, DueDate = input.DueDate, Status = "Bekliyor", CreatedAt = DateTime.Now };
    db.Tasks.Add(task); await db.SaveChangesAsync(); return Results.Created($"/api/tasks/{task.Id}", task);
}).RequireAuthorization();
app.MapPut("/api/tasks/{id:int}/status", async (int id, TaskStatusUpdate input, EvimDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id); if (task is null) return Results.NotFound();
    if (input.Status is not ("Bekliyor" or "Devam Ediyor" or "Tamamlandı")) return Results.BadRequest(new { message = "Geçersiz görev durumu." });
    task.Status = input.Status; await db.SaveChangesAsync(); return Results.Ok(task);
}).RequireAuthorization();
app.MapDelete("/api/tasks/{id:int}", async (int id, EvimDbContext db) =>
{
    var task = await db.Tasks.FindAsync(id); if (task is null) return Results.NotFound();
    db.Tasks.Remove(task); await db.SaveChangesAsync(); return Results.NoContent();
}).RequireAuthorization();

// Expenses
app.MapGet("/api/expenses", async (EvimDbContext db) => Results.Ok(await db.Expenses.OrderByDescending(e => e.ExpenseDate).ToListAsync())).RequireAuthorization();
app.MapPost("/api/expenses", async (Expense input, EvimDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Title) || input.Amount <= 0) return Results.BadRequest(new { message = "Başlık ve sıfırdan büyük tutar girilmelidir." });
    var expense = new Expense { Title = input.Title.Trim(), Category = string.IsNullOrWhiteSpace(input.Category) ? "Diğer" : input.Category.Trim(), Amount = input.Amount, ExpenseDate = input.ExpenseDate, CreatedAt = DateTime.Now };
    db.Expenses.Add(expense); await db.SaveChangesAsync(); return Results.Created($"/api/expenses/{expense.Id}", expense);
}).RequireAuthorization();
app.MapDelete("/api/expenses/{id:int}", async (int id, EvimDbContext db) =>
{
    var expense = await db.Expenses.FindAsync(id); if (expense is null) return Results.NotFound();
    db.Expenses.Remove(expense); await db.SaveChangesAsync(); return Results.NoContent();
}).RequireAuthorization();

// Inventory
app.MapGet("/api/inventory", async (EvimDbContext db) => Results.Ok(await db.Inventory.OrderBy(i => i.Name).ToListAsync())).RequireAuthorization();
app.MapPost("/api/inventory", async (InventoryItem input, EvimDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) || input.Quantity < 0 || input.MinimumQuantity < 0) return Results.BadRequest(new { message = "Ürün adı ve geçerli miktarlar girilmelidir." });
    var item = new InventoryItem { Name = input.Name.Trim(), Quantity = input.Quantity, Unit = string.IsNullOrWhiteSpace(input.Unit) ? "adet" : input.Unit.Trim(), MinimumQuantity = input.MinimumQuantity };
    db.Inventory.Add(item); await db.SaveChangesAsync(); return Results.Created($"/api/inventory/{item.Id}", item);
}).RequireAuthorization();
app.MapPut("/api/inventory/{id:int}", async (int id, InventoryItem input, EvimDbContext db) =>
{
    var item = await db.Inventory.FindAsync(id); if (item is null) return Results.NotFound();
    if (input.Quantity < 0 || input.MinimumQuantity < 0) return Results.BadRequest(new { message = "Miktar negatif olamaz." });
    item.Quantity = input.Quantity; item.MinimumQuantity = input.MinimumQuantity; item.Unit = input.Unit;
    await db.SaveChangesAsync(); return Results.Ok(item);
}).RequireAuthorization();
app.MapDelete("/api/inventory/{id:int}", async (int id, EvimDbContext db) =>
{
    var item = await db.Inventory.FindAsync(id); if (item is null) return Results.NotFound();
    db.Inventory.Remove(item); await db.SaveChangesAsync(); return Results.NoContent();
}).RequireAuthorization();

// Shared calendar
app.MapGet("/api/calendar", async (EvimDbContext db) => Results.Ok(await db.CalendarEvents.OrderBy(x => x.EventDate).ThenBy(x => x.EventTime).ToListAsync())).RequireAuthorization();
app.MapPost("/api/calendar", async (CalendarEvent input, EvimDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Title)) return Results.BadRequest(new { message = "Etkinlik başlığı zorunludur." });
    var item = new CalendarEvent { Title = input.Title.Trim(), Description = input.Description?.Trim(), EventDate = input.EventDate, EventTime = input.EventTime, CreatedAt = DateTime.Now };
    db.CalendarEvents.Add(item); await db.SaveChangesAsync(); return Results.Created($"/api/calendar/{item.Id}", item);
}).RequireAuthorization();
app.MapDelete("/api/calendar/{id:int}", async (int id, EvimDbContext db) =>
{
    var item = await db.CalendarEvents.FindAsync(id); if (item is null) return Results.NotFound();
    db.CalendarEvents.Remove(item); await db.SaveChangesAsync(); return Results.NoContent();
}).RequireAuthorization();

// Weekly meal plan
app.MapGet("/api/meals", async (EvimDbContext db) => Results.Ok(await db.MealPlans.OrderBy(x => x.PlanDate).ThenBy(x => x.MealType).ToListAsync())).RequireAuthorization();
app.MapPost("/api/meals", async (MealPlan input, EvimDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Dish)) return Results.BadRequest(new { message = "Yemek adı zorunludur." });
    if (input.MealType is not ("Kahvaltı" or "Öğle" or "Akşam" or "Atıştırmalık")) return Results.BadRequest(new { message = "Geçersiz öğün türü." });
    var item = new MealPlan { PlanDate = input.PlanDate, MealType = input.MealType, Dish = input.Dish.Trim(), Notes = input.Notes?.Trim(), CreatedAt = DateTime.Now };
    db.MealPlans.Add(item); await db.SaveChangesAsync(); return Results.Created($"/api/meals/{item.Id}", item);
}).RequireAuthorization();
app.MapDelete("/api/meals/{id:int}", async (int id, EvimDbContext db) =>
{
    var item = await db.MealPlans.FindAsync(id); if (item is null) return Results.NotFound();
    db.MealPlans.Remove(item); await db.SaveChangesAsync(); return Results.NoContent();
}).RequireAuthorization();

// EnsureCreated does not add tables to an already-existing database. Create the new module tables explicitly
// so users upgrading from the earlier project keep their existing Tasks/Expenses/Inventory data.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EvimDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.Users (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
  Name nvarchar(100) NOT NULL,
  Email nvarchar(180) NOT NULL,
  PasswordHash nvarchar(500) NOT NULL,
  Role nvarchar(20) NOT NULL,
  CreatedAt datetime2 NOT NULL
 );
 CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users(Email);
END;
IF OBJECT_ID(N'dbo.CalendarEvents', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CalendarEvents (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CalendarEvents PRIMARY KEY,
  Title nvarchar(160) NOT NULL,
  Description nvarchar(max) NULL,
  EventDate date NOT NULL,
  EventTime nvarchar(5) NULL,
  CreatedAt datetime2 NOT NULL
 );
END;
IF OBJECT_ID(N'dbo.MealPlans', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MealPlans (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MealPlans PRIMARY KEY,
  PlanDate date NOT NULL,
  MealType nvarchar(30) NOT NULL,
  Dish nvarchar(180) NOT NULL,
  Notes nvarchar(max) NULL,
  CreatedAt datetime2 NOT NULL
 );
END;");
}

app.Run();

record RegisterRequest(string Name, string Email, string Password);
record LoginRequest(string Email, string Password);
record TaskStatusUpdate(string Status);
