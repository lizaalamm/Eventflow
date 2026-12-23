using System.Data;
using System.Threading.RateLimiting;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using EventFlow;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

var b = WebApplication.CreateBuilder(args);
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(b.Configuration["Jwt:Key"]!));
var hasher = new PasswordHasher<User>();
b.Services.AddDbContext<Db>(o => o.UseNpgsql(b.Configuration.GetConnectionString("Db")));
b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new() { IssuerSigningKey = key, ValidateIssuer = false, ValidateAudience = false, RoleClaimType = "role" };
});
b.Services.AddAuthorization();
// Brute-force / spam protection for the public auth endpoints (60 attempts/min/IP).
b.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, token) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsync("{\"error\":\"Too many requests — wait a minute and try again.\"}", token);
    };
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        $"auth:{ctx.Connection.RemoteIpAddress}",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = b.Build();

try
{
using (var s = app.Services.CreateScope())
{
    var db = s.ServiceProvider.GetRequiredService<Db>();
    db.Database.Migrate();
    if (!db.Users.Any(u => u.Role == "SuperAdmin"))
    {
        var u = new User { Name = "Super Admin", Email = app.Configuration["SuperAdmin:Email"]!, Role = "SuperAdmin" };
        u.PasswordHash = hasher.HashPassword(u, app.Configuration["SuperAdmin:Password"]!);
        db.Add(u); db.SaveChanges();
    }
    // Demo universities so the domain check in signup has something to match on first run.
    if (!db.Organizations.Any())
    {
        static string Code() => Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        db.AddRange(
            new Organization { Name = "Air University", EmailDomain = "au.edu.pk", IsApproved = true, InviteCode = Code() },
            new Organization { Name = "National University of Sciences and Technology", EmailDomain = "nust.edu.pk", IsApproved = true, InviteCode = Code() },
            new Organization { Name = "Lahore University of Management Sciences", EmailDomain = "lums.edu.pk", IsApproved = true, InviteCode = Code() });
        db.SaveChanges();
    }
    // University admin for the demo university (see README credentials).
    if (!db.Users.Any(u => u.Email == "admin@au.edu.pk"))
    {
        var org = db.Organizations.FirstOrDefault(o => o.EmailDomain == "au.edu.pk");
        if (org is not null)
        {
            var demoAdmin = new User { OrgId = org.Id, Name = "Dr. Sana Ahmed", Email = "admin@au.edu.pk", Role = "Admin", Department = "Computer Science", Status = "Approved" };
            demoAdmin.PasswordHash = hasher.HashPassword(demoAdmin, "Organizer123");
            db.Add(demoAdmin);
            db.SaveChanges();
        }
    }
    // Demo data so a fresh database is instantly explorable.
    if (!db.Events.Any())
    {
        var demo = db.Organizations.First(o => o.EmailDomain == "au.edu.pk");
        var t = DateTime.Now;
        db.AddRange(
            new Event { OrgId = demo.Id, Title = "TechFest 2027", Category = "Competitions", Fee = 0, Department = "Computing", FocalPerson = "Dr. Sana Ahmed", Description = "Three days of hackathons, product showcases and industry talks with prizes worth Rs. 500,000.", Venue = "Main Auditorium", Start = t.AddDays(6), End = t.AddDays(8), Deadline = t.AddDays(5), Limit = 300, VolunteersNeeded = 20, Status = "Published" },
            new Event { OrgId = demo.Id, Title = "Intro to Machine Learning", Category = "Workshops", Fee = 0, Department = "Computing", FocalPerson = "Dr. Sana Ahmed", Description = "A hands-on workshop covering regression, classification and your first neural network.", Venue = "Lab 4, CS Block", Start = t.AddDays(2).AddHours(9), End = t.AddDays(2).AddHours(12), Deadline = t.AddDays(1), Limit = 60, VolunteersNeeded = 5, Status = "Published" },
            new Event { OrgId = demo.Id, Title = "Career Fair: Spring 2027", Category = "Seminars", Fee = 0, Department = "Career Services", FocalPerson = "Ms. Hina Raza", Description = "Meet 40+ employers hiring interns and fresh graduates across engineering and business.", Venue = "Sports Complex", Start = t.AddDays(12), End = t.AddDays(12).AddHours(5), Deadline = t.AddDays(11), Limit = 500, VolunteersNeeded = 30, Status = "Published" },
            new Event { OrgId = demo.Id, Title = "Inter-University Football Cup", Category = "Sports", Fee = 500, Department = "Sports", FocalPerson = "Coach Bilal Khan", Description = "Eight universities, one trophy. Group stages and finals across a weekend.", Venue = "University Ground", Start = t.AddDays(20), End = t.AddDays(22), Deadline = t.AddDays(18), Limit = 200, VolunteersNeeded = 12, Status = "Published" },
            new Event { OrgId = demo.Id, Title = "Startup Pitch Night", Category = "Conferences", Fee = 0, Department = "Entrepreneurship", FocalPerson = "Mr. Usman Tariq", Description = "Student founders pitch to a panel of investors and alumni. Top three take seed funding.", Venue = "Innovation Hub", Start = t.AddDays(15), End = t.AddDays(15).AddHours(4), Deadline = t.AddDays(14), Limit = 120, VolunteersNeeded = 8, Status = "Published" },
            new Event { OrgId = demo.Id, Title = "Photography Walk", Category = "Social", Fee = 0, Department = "Societies", FocalPerson = "Ayesha Noor", Description = "Golden hour city walk for beginners. Cameras and phones both welcome.", Venue = "Gate 1", Start = t.AddDays(4).AddHours(17), End = t.AddDays(4).AddHours(19), Deadline = t.AddDays(3), Limit = 40, VolunteersNeeded = 4, Status = "Published" });
        db.SaveChanges();
    }
    if (!db.Users.Any(u => u.Role == "Student"))
    {
        var demo = db.Organizations.First(o => o.EmailDomain == "au.edu.pk");
        var pending = new User { OrgId = demo.Id, Name = "Ayesha Khan", Email = "ayesha@au.edu.pk", Role = "Student", Department = "Computer Science", RegNo = "2023-FAIET-0142", Program = "BS", Status = "Pending" };
        pending.PasswordHash = hasher.HashPassword(pending, "Student123!");
        db.Add(pending);
        db.SaveChanges();
    }
}
}
catch (Exception ex)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine("============================================================");
    Console.Error.WriteLine(" EventFlow could not reach its database (Supabase).");
    Console.Error.WriteLine(" " + ex.Message);
    Console.Error.WriteLine();
    Console.Error.WriteLine(" Fix checklist:");
    Console.Error.WriteLine("  1. Connection string: appsettings.Development.json or the");
    Console.Error.WriteLine("     ConnectionStrings__Db environment variable");
    Console.Error.WriteLine("  2. Supabase dashboard - is the project paused? (Restore it)");
    Console.Error.WriteLine("  3. Test:  Test-NetConnection <db-host> -Port 5432");
    Console.Error.WriteLine("============================================================");
    Environment.Exit(1);
}
// ---------- production hardening ----------
// Security headers. No CSP on purpose: the web client uses inline handlers/styles.
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    ctx.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    try { await next(); }
    catch (Exception ex) when (ctx.Request.Path.StartsWithSegments("/api") && !ctx.Response.HasStarted)
    {
        Console.Error.WriteLine($"[error] {ctx.Request.Method} {ctx.Request.Path}: {ex}");
        ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsync("{\"error\":\"Something went wrong on the server.\"}");
    }
});
// Friendly JSON 404s for unknown API routes (the SPA uses hash routing).
app.UseStatusCodePages(async ctx =>
{
    var r = ctx.HttpContext;
    if (r.Response.StatusCode == StatusCodes.Status404NotFound && r.Request.Path.StartsWithSegments("/api"))
    {
        r.Response.ContentType = "application/json";
        await r.Response.WriteAsync("{\"error\":\"Not found\"}");
    }
});
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // No asset hashing in this project — always revalidate so users never see stale files.
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});
app.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }));
app.UseAuthentication();
app.UseAuthorization();
// A suspended or unapproved university loses access at once
app.Use(async (ctx, next) =>
{
    if (!ctx.User.IsInRole("SuperAdmin") && int.TryParse(ctx.User.FindFirstValue("org"), out var org))
    {
        var db = ctx.RequestServices.GetRequiredService<Db>();
        if (!await db.Organizations.AnyAsync(o => o.Id == org && o.IsApproved))
        {
            ctx.Response.StatusCode = 403;
            await ctx.Response.WriteAsJsonAsync(new { error = "Your university does not have access" });
            return;
        }
    }
    await next(ctx);
});

static int Me(ClaimsPrincipal p) => int.Parse(p.FindFirstValue("id")!);
static int Org(ClaimsPrincipal p) => int.Parse(p.FindFirstValue("org")!);
static IResult Bad(string m) => Results.BadRequest(new { error = m });
static string NewCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
static void Notify(Db db, int user, string msg) => db.Add(new Notification { UserId = user, Message = msg });
static Task<Event?> Open(Db db, int id, int org) => db.Events.FirstOrDefaultAsync(e => e.Id == id && e.OrgId == org && e.Status == "Published" && e.End > DateTime.Now);
static async Task<string?> UniName(Db db, int? org) => org is int o ? await db.Organizations.Where(x => x.Id == o).Select(x => x.Name).FirstOrDefaultAsync() : null;
static async Task FillRegistered(Db db, List<Event> list)
{
    var ids = list.Select(e => e.Id).ToList();
    var counts = await db.Registrations.Where(r => ids.Contains(r.EventId) && !r.Cancelled)
        .GroupBy(r => r.EventId).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
    var map = counts.ToDictionary(c => c.Key, c => c.N);
    foreach (var e in list) e.Registered = map.TryGetValue(e.Id, out var n) ? n : 0;
}
static async Task<IResult> NewEvent(Db db, int org, EventInput x, string status = "Approved", int createdBy = 0, string? dept = null, string? focal = null)
{
    if (x.End <= x.Start || x.Deadline > x.Start || x.Limit < 1) return Bad("Check dates and limit");
    var e = new Event { OrgId = org };
    db.Add(e).CurrentValues.SetValues(x);
    if (string.IsNullOrEmpty(e.Category)) e.Category = "Seminars";
    e.Status = status; e.CreatedBy = createdBy;
    if (dept != null) e.Department = dept;
    if (focal != null) e.FocalPerson = focal;
    await db.SaveChangesAsync();
    return Results.Ok(e);
}

async Task<IResult> CreateUser(Db db, NewUser x, string role, int? org, string dept = "", string regNo = "", string program = "", string status = "Approved")
{
    var email = x.Email.Trim().ToLower();
    if (x.Password.Length < 8) return Bad("Password needs 8 or more characters");
    if (await db.Users.AnyAsync(u => u.Email == email)) return Bad("Email already used");
    var u = new User { Name = x.Name, Email = email, Role = role, OrgId = org, Department = dept, RegNo = regNo, Program = program, Status = status };
    u.PasswordHash = hasher.HashPassword(u, x.Password);
    db.Add(u); await db.SaveChangesAsync();
    return Results.Ok(new { u.Id, u.Name, u.Email, u.Role, u.Status });
}

// --- credential allotment -------------------------------------------------
static string GenPassword() => "Ef-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
static string NextAdminEmail(Db db, Organization o)
{
    var stem = o.EmailDomain != ""
        ? "admin@" + o.EmailDomain
        : "admin-" + new string(o.Name.ToLowerInvariant().Where(char.IsLetterOrDigit).Take(12).ToArray()) + "@eventflow.local";
    var email = stem; var i = 1;
    while (db.Users.Any(u => u.Email == email)) { i++; email = stem.Replace("@", i + "@"); }
    return email;
}
async Task<(string? Email, string? Password, string? Error)> AllotAdmin(Db db, Organization o, string? name, string? email, string? password)
{
    var mail = string.IsNullOrWhiteSpace(email) ? NextAdminEmail(db, o) : email.Trim().ToLower();
    if (await db.Users.AnyAsync(u => u.Email == mail)) return (null, null, "Email already used");
    var pass = string.IsNullOrWhiteSpace(password) ? GenPassword() : password;
    if (pass.Length < 8) return (null, null, "Password needs 8 or more characters");
    var u = new User { OrgId = o.Id, Name = string.IsNullOrWhiteSpace(name) ? "Administrator" : name.Trim(), Email = mail, Role = "Admin", Status = "Approved", CreatedAt = DateTime.Now };
    u.PasswordHash = hasher.HashPassword(u, pass);
    db.Add(u); await db.SaveChangesAsync();
    Notify(db, u.Id, $"Administrator account created for {o.Name}.");
    await db.SaveChangesAsync();
    return (u.Email, pass, null);
}

// Accounts
app.MapGet("/api/universities", (Db db) => db.Organizations.Where(o => o.IsApproved).OrderBy(o => o.Name).Select(o => new { o.Id, o.Name }).ToListAsync());
// Screen 2 of registration: type the university email, the server identifies the university.
app.MapGet("/api/auth/lookup", async (Db db, string email) =>
{
    var e = email.Trim().ToLower();
    var at = e.LastIndexOf('@');
    if (at < 1) return Bad("Enter your university email");
    var domain = e[(at + 1)..];
    var uni = await db.Organizations.FirstOrDefaultAsync(o => o.IsApproved && o.EmailDomain == domain);
    return uni is null
        ? Results.Ok(new { identified = false, domain })
        : Results.Ok(new { identified = true, universityId = uni.Id, university = uni.Name, domain, campus = "Main campus" });
});

// Screen 1 and 2 combined: the account is created in Pending status.
app.MapPost("/api/auth/signup", async (Db db, StudentSignup x) =>
{
    var uni = await db.Organizations.FirstOrDefaultAsync(o => o.Id == x.UniversityId && o.IsApproved);
    if (uni is null) return Bad("Choose your university");
    var email = x.Email.Trim().ToLower();
    var at = email.LastIndexOf('@');
    if (at < 1) return Bad("Enter your university email");
    var byDomain = uni.EmailDomain != "" && email.EndsWith("@" + uni.EmailDomain);
    var byCode = uni.InviteCode != "" && string.Equals(x.InviteCode?.Trim(), uni.InviteCode, StringComparison.OrdinalIgnoreCase);
    if (!byDomain && !byCode) return Bad("Use your university email or a valid invite code");
    if (string.IsNullOrWhiteSpace(x.Name)) return Bad("Enter your full name");
    if (string.IsNullOrWhiteSpace(x.RegNo)) return Bad("Enter your registration number");
    var password = x.Password ?? "";
    if (password.Length < 8) return Bad("Password needs 8 or more characters");
    if (await db.Users.AnyAsync(u => u.Email == email)) return Bad("Email already used");
    var u = new User { Name = x.Name.Trim(), Email = email, Role = "Student", OrgId = uni.Id, Department = x.Department ?? "", RegNo = x.RegNo.Trim(), Program = x.Program ?? "", Status = "Pending", CreatedAt = DateTime.Now };
    u.PasswordHash = hasher.HashPassword(u, password);
    db.Add(u); await db.SaveChangesAsync();
    Notify(db, u.Id, $"Your registration request was sent to {uni.Name}.");
    await db.SaveChangesAsync();
    return Results.Ok(new { u.Id, u.Name, u.Email, u.Role, u.Status, university = uni.Name, u.CreatedAt });
}).RequireRateLimiting("auth");
// A university can request registration; it stays invisible to students
// until the super admin approves it (see /api/super/requests).
app.MapPost("/api/auth/register-university", async (Db db, UniversitySignup x) =>
{
    var uni = (x.University ?? "").Trim();
    if (uni == "" || await db.Organizations.AnyAsync(o => o.Name.ToLower() == uni.ToLower())) return Bad("University name is empty or already registered");
    var domain = (x.EmailDomain ?? "").Trim().ToLower().TrimStart('@');
    var email = (x.Email ?? "").Trim().ToLower();
    if (string.IsNullOrWhiteSpace(x.Name)) return Bad("Enter your name");
    if (!email.Contains('@')) return Bad("Enter a valid email");
    if (domain != "" && !email.EndsWith("@" + domain)) return Bad($"The admin email must end with @{domain}");
    if ((x.Password ?? "").Length < 8) return Bad("Password needs 8 or more characters");
    if (await db.Users.AnyAsync(u => u.Email == email)) return Bad("Email already used");
    await using var tx = await db.Database.BeginTransactionAsync();
    var o = new Organization { Name = uni, EmailDomain = domain, InviteCode = NewCode() }; // IsApproved = false → request
    db.Add(o); await db.SaveChangesAsync();
    var u = new User { OrgId = o.Id, Name = x.Name.Trim(), Email = email, Role = "Admin", Status = "Approved", CreatedAt = DateTime.Now };
    u.PasswordHash = hasher.HashPassword(u, x.Password ?? "");
    db.Add(u); await db.SaveChangesAsync();
    var super = await db.Users.FirstOrDefaultAsync(s => s.Role == "SuperAdmin");
    if (super is not null) Notify(db, super.Id, $"University request: {uni} ({email})");
    await db.SaveChangesAsync();
    await tx.CommitAsync();
    return Results.Ok(new { status = "Pending", university = uni, adminEmail = email, message = $"Request sent. {uni} gets access once the super admin approves it." });
}).RequireRateLimiting("auth");
app.MapPost("/api/auth/login", async (Db db, Login x) =>
{
    var u = await db.Users.FirstOrDefaultAsync(u => u.Email == x.Email.Trim().ToLower());
    if (u is null || hasher.VerifyHashedPassword(u, u.PasswordHash, x.Password) == PasswordVerificationResult.Failed) return Results.Unauthorized();
    if (u.Role != "SuperAdmin" && !await db.Organizations.AnyAsync(o => o.Id == u.OrgId && o.IsApproved)) return Bad("Your university is waiting for super admin approval, or the account has no university");
    // A student waiting on approval logs in, but only to see the pending screen.
    if (u.Role == "Student" && u.Status == "Pending")
        return Results.Ok(new { status = "Pending", u.Name, u.Email, university = await UniName(db, u.OrgId), u.CreatedAt });
    if (u.Role == "Student" && u.Status == "Rejected")
        return Results.Ok(new { status = "Rejected", u.Name, u.Email, reason = u.RejectReason, university = await UniName(db, u.OrgId) });
    var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Claims = new Dictionary<string, object> { ["id"] = u.Id.ToString(), ["role"] = u.Role, ["org"] = (u.OrgId ?? 0).ToString() },
        Expires = DateTime.UtcNow.AddHours(8),
        SigningCredentials = new(key, SecurityAlgorithms.HmacSha256)
    });
    var uni = u.OrgId is int oid ? await db.Organizations.Where(o => o.Id == oid).Select(o => o.Name).FirstOrDefaultAsync() : null;
    return Results.Ok(new { token, u.Role, u.Name, u.Email, status = u.Status, university = uni, u.Department, u.Program, u.RegNo });
}).RequireRateLimiting("auth");

// The pending screen polls this so the student sees approval without logging out.
app.MapPost("/api/auth/status", async (Db db, StatusCheck x) =>
{
    var u = await db.Users.FirstOrDefaultAsync(u => u.Email == x.Email.Trim().ToLower());
    if (u is null) return Results.NotFound();
    var uni = u.OrgId is int oid ? await db.Organizations.Where(o => o.Id == oid).Select(o => o.Name).FirstOrDefaultAsync() : null;
    return Results.Ok(new { status = u.Status, university = uni, u.CreatedAt, reason = u.RejectReason });
});
// Any signed-in user changes their own password.
app.MapPost("/api/auth/change-password", async (Db db, ClaimsPrincipal p, ChangePw x) =>
{
    var u = await db.Users.FindAsync(Me(p));
    if (u is null) return Results.Unauthorized();
    if (hasher.VerifyHashedPassword(u, u.PasswordHash, x.CurrentPassword ?? "") == PasswordVerificationResult.Failed)
        return Bad("Your current password is incorrect");
    if ((x.NewPassword ?? "").Length < 8) return Bad("New password needs 8 or more characters");
    u.PasswordHash = hasher.HashPassword(u, x.NewPassword!);
    await db.SaveChangesAsync();
    return Results.Ok(new { status = "ok" });
}).RequireAuthorization();

// Super admin: organizations, their admins, event approval
var sup = app.MapGroup("/api/super").RequireAuthorization(p => p.RequireRole("SuperAdmin"));
sup.MapPost("/organizations", async (Db db, Named x) =>
{
    var name = x.Name.Trim();
    if (name == "" || await db.Organizations.AnyAsync(o => o.Name.ToLower() == name.ToLower())) return Bad("University name is empty or already registered");
    var o = new Organization { Name = name, EmailDomain = (x.EmailDomain ?? "").Trim().ToLower().TrimStart('@'), IsApproved = true, InviteCode = NewCode() };
    db.Add(o); await db.SaveChangesAsync();
    var (email, pass, err) = await AllotAdmin(db, o, null, null, null);
    if (err != null) return Bad(err);
    return Results.Ok(new { o.Id, o.Name, o.EmailDomain, admin = new { email, password = pass } });
});
sup.MapPost("/organizations/{orgId:int}/invite-code", async (Db db, int orgId) =>
{
    var code = NewCode();
    return await db.Organizations.Where(o => o.Id == orgId).ExecuteUpdateAsync(s => s.SetProperty(o => o.InviteCode, code)) == 1 ? Results.Ok(new { code }) : Results.NotFound();
});
sup.MapPost("/organizations/{orgId:int}/admins", async (Db db, int orgId, AdminGen x) =>
{
    var o = await db.Organizations.FindAsync(orgId);
    if (o is null) return Results.NotFound();
    var (email, pass, err) = await AllotAdmin(db, o, x.Name, x.Email, x.Password);
    return err != null ? Bad(err) : Results.Ok(new { email, password = pass });
});
sup.MapPost("/organizations/{orgId:int}/{action:regex(^(approve|suspend|reject)$)}", async (Db db, int orgId, string action) =>
{
    var o = await db.Organizations.FindAsync(orgId);
    if (o is null) return Results.NotFound();
    if (action == "reject")
    {
        var admins = await db.Users.Where(u => u.OrgId == orgId && u.Role == "Admin").ToListAsync();
        var ids = admins.Select(a => a.Id).ToList();
        db.Notifications.RemoveRange(db.Notifications.Where(n => ids.Contains(n.UserId)));
        db.Users.RemoveRange(admins);
        db.Remove(o);
        await db.SaveChangesAsync();
        return Results.Ok();
    }
    o.IsApproved = action == "approve";
    await db.SaveChangesAsync();
    return Results.Ok();
});
sup.MapPost("/organizations/{orgId:int}/events", async (Db db, int orgId, EventInput x) =>
    await db.Organizations.AnyAsync(o => o.Id == orgId) ? await NewEvent(db, orgId, x) : Results.NotFound());

// Admin: events
var admin = app.MapGroup("/api/admin").RequireAuthorization(p => p.RequireRole("Admin", "SuperAdmin", "Focal"));
admin.MapGet("/events", async (Db db, ClaimsPrincipal p) => { var org = Org(p); var all = p.IsInRole("SuperAdmin"); var me = Me(p); var focal = p.IsInRole("Focal"); var list = await db.Events.Where(e => (all || e.OrgId == org) && (!focal || e.CreatedBy == me)).ToListAsync(); await FillRegistered(db, list); return list; });
admin.MapPost("/events", async (Db db, ClaimsPrincipal p, EventInput x) =>
{
    if (p.IsInRole("SuperAdmin")) return Bad("Add the event under a university");
    if (!p.IsInRole("Focal")) return await NewEvent(db, Org(p), x);
    var u = (await db.Users.FindAsync(Me(p)))!;
    return await NewEvent(db, Org(p), x, "Draft", u.Id, u.Department, u.Name);
});
admin.MapPost("/focals", (Db db, ClaimsPrincipal p, FocalInput x) =>
    CreateUser(db, new NewUser(x.Name, x.Email, x.Password), "Focal", Org(p), x.Department)).RequireAuthorization(p => p.RequireRole("Admin"));

// Access requests: students waiting for university admin approval
admin.MapGet("/requests", (Db db, ClaimsPrincipal p) =>
{
    var org = Org(p); var all = p.IsInRole("SuperAdmin");
    return (from u in db.Users
            where (all || u.OrgId == org) && u.Role == "Student" && u.Status != "Approved"
            orderby u.CreatedAt descending
            select new { u.Id, u.Name, u.Email, u.RegNo, u.Department, u.Program, u.Status, u.CreatedAt, u.RejectReason }).ToListAsync();
});
admin.MapGet("/students", (Db db, ClaimsPrincipal p) =>
{
    var org = Org(p); var all = p.IsInRole("SuperAdmin");
    return (from u in db.Users
            where (all || u.OrgId == org) && u.Role == "Student"
            orderby u.CreatedAt descending
            select new { u.Id, u.Name, u.Email, u.RegNo, u.Department, u.Program, u.Status, u.CreatedAt, u.RejectReason }).ToListAsync();
});
admin.MapPost("/requests/{id:int}/{action:regex(^(approve|reject)$)}", async (Db db, ClaimsPrincipal p, int id, string action, DecisionInput? x) =>
{
    var org = Org(p); var all = p.IsInRole("SuperAdmin");
    var u = await db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == "Student" && (all || u.OrgId == org));
    if (u is null) return Results.NotFound();
    if (u.Status == "Approved") return Bad("This request was already approved");
    var approve = action == "approve";
    var reason = x?.Reason?.Trim() ?? "";
    if (!approve && reason == "") return Bad("Give a reason for rejection");
    u.Status = approve ? "Approved" : "Rejected";
    u.RejectReason = approve ? "" : reason;
    Notify(db, u.Id, approve ? "Your account was approved. You can now open EventFlow." : $"Your account request was declined. {u.RejectReason}");
    await db.SaveChangesAsync();
    return Results.Ok(new { u.Id, u.Status });
});

// University admin enrolls students directly (status Approved from the start)
admin.MapPost("/students", async (Db db, ClaimsPrincipal p, EnrollStudent x) =>
{
    if (!p.IsInRole("Admin")) return Bad("Only a university admin can enroll students");
    var org = Org(p);
    var uni = await db.Organizations.FindAsync(org);
    if (uni is null) return Results.NotFound();
    var email = (x.Email ?? "").Trim().ToLower();
    if (!email.Contains('@')) return Bad("Enter a valid university email");
    if (uni.EmailDomain != "" && !email.EndsWith("@" + uni.EmailDomain)) return Bad($"Students must use a @{uni.EmailDomain} address");
    if (string.IsNullOrWhiteSpace(x.Name)) return Bad("Enter the student's full name");
    if (string.IsNullOrWhiteSpace(x.RegNo)) return Bad("Enter the registration number");
    if (await db.Users.AnyAsync(u => u.Email == email)) return Bad("Email already used");
    var pass = string.IsNullOrWhiteSpace(x.Password) ? GenPassword() : x.Password;
    if (pass.Length < 8) return Bad("Password needs 8 or more characters");
    var u = new User { OrgId = org, Name = x.Name.Trim(), Email = email, Role = "Student", Department = (x.Department ?? "").Trim(), RegNo = x.RegNo.Trim(), Program = (x.Program ?? "").Trim(), Status = "Approved", CreatedAt = DateTime.Now };
    u.PasswordHash = hasher.HashPassword(u, pass);
    db.Add(u); await db.SaveChangesAsync();
    Notify(db, u.Id, $"You have been enrolled at {uni.Name}.");
    await db.SaveChangesAsync();
    return Results.Ok(new { u.Id, u.Name, u.Email, u.Status, password = pass });
});

admin.MapGet("/competitions", async (Db db, ClaimsPrincipal p) =>
{
    var org = Org(p); var all = p.IsInRole("SuperAdmin");
    return await (from c in db.Competitions
                  join e in db.Events on c.EventId equals e.Id
                  where all || e.OrgId == org
                  orderby c.Date
                  select new { c.Id, c.EventId, EventTitle = e.Title, c.Title, c.MinMembers, c.MaxMembers, c.FeePerPerson, c.Date, c.DurationMinutes }).ToListAsync();
});
admin.MapDelete("/competitions/{id:int}", async (Db db, ClaimsPrincipal p, int id) =>
{
    var org = Org(p); var all = p.IsInRole("SuperAdmin");
    var c = await (from x in db.Competitions join e in db.Events on x.EventId equals e.Id
                   where x.Id == id && (all || e.OrgId == org) select x).FirstOrDefaultAsync();
    if (c is null) return Results.NotFound();
    var teamIds = await db.Teams.Where(t => t.CompetitionId == id).Select(t => t.Id).ToListAsync();
    await db.TeamMembers.Where(m => teamIds.Contains(m.TeamId)).ExecuteDeleteAsync();
    await db.Teams.Where(t => t.CompetitionId == id).ExecuteDeleteAsync();
    db.Remove(c); await db.SaveChangesAsync();
    return Results.NoContent();
});

admin.MapGet("/university", (Db db, ClaimsPrincipal p) => { var org = Org(p); return db.Organizations.Where(o => o.Id == org).Select(o => new { o.Name, o.EmailDomain, o.InviteCode }).FirstOrDefaultAsync(); }).RequireAuthorization(p => p.RequireRole("Admin"));
admin.MapPost("/university/invite-code", async (Db db, ClaimsPrincipal p) =>
{
    var org = Org(p); var code = NewCode();
    await db.Organizations.Where(o => o.Id == org).ExecuteUpdateAsync(s => s.SetProperty(o => o.InviteCode, code));
    return Results.Ok(new { code });
}).RequireAuthorization(p => p.RequireRole("Admin"));

// Every route below checks that the event belongs to the admin's organization
var ev = admin.MapGroup("/events/{eventId:int}");
ev.AddEndpointFilter(async (c, next) =>
{
    var id = int.Parse(c.HttpContext.Request.RouteValues["eventId"]!.ToString()!);
    var org = Org(c.HttpContext.User);
    var all = c.HttpContext.User.IsInRole("SuperAdmin");
    var focal = c.HttpContext.User.IsInRole("Focal"); var me = Me(c.HttpContext.User);
    var db = c.HttpContext.RequestServices.GetRequiredService<Db>();
    return await db.Events.AnyAsync(e => e.Id == id && (all || e.OrgId == org) && (!focal || e.CreatedBy == me)) ? await next(c) : Results.NotFound();
});
ev.MapPut("", async (Db db, ClaimsPrincipal p, int eventId, EventInput x) =>
{
    if (x.End <= x.Start || x.Deadline > x.Start || x.Limit < 1) return Bad("Check dates and limit");
    var e = (await db.Events.FindAsync(eventId))!;
    var focal = p.IsInRole("Focal");
    if (focal && e.Status is not ("Draft" or "Rejected")) return Bad("Only drafts and rejected events can be edited");
    var (dept, person) = (e.Department, e.FocalPerson);
    db.Entry(e).CurrentValues.SetValues(x);
    if (string.IsNullOrEmpty(e.Category)) e.Category = "Seminars";
    if (focal) { e.Department = dept; e.FocalPerson = person; }
    await db.SaveChangesAsync(); return Results.Ok(e);
});
ev.MapDelete("", async (Db db, int eventId) =>
{
    var e = (await db.Events.FindAsync(eventId))!;
    if (e.Status is not ("Draft" or "Rejected")) return Bad("Cancel published events instead");
    await db.Competitions.Where(c => c.EventId == eventId).ExecuteDeleteAsync();
    await db.Resources.Where(r => r.EventId == eventId).ExecuteDeleteAsync();
    await db.EventBudgets.Where(r => r.EventId == eventId).ExecuteDeleteAsync();
    db.Remove(e); await db.SaveChangesAsync(); return Results.NoContent();
}).RequireAuthorization(p => p.RequireRole("Admin", "SuperAdmin"));
ev.MapPost("/submit", async (Db db, int eventId) =>
{
    var e = (await db.Events.FindAsync(eventId))!;
    if (e.Status is not ("Draft" or "Rejected")) return Bad("Only drafts can be submitted");
    e.Status = "Submitted"; e.Remarks = "";
    await db.SaveChangesAsync(); return Results.Ok(e);
});
ev.MapPost("/review", async (Db db, int eventId, ReviewInput x) =>
{
    var e = (await db.Events.FindAsync(eventId))!;
    if (e.Status != "Submitted") return Bad("Only submitted events can be reviewed");
    if (!x.Approve && string.IsNullOrWhiteSpace(x.Remarks)) return Bad("Give a reason for rejection");
    e.Status = x.Approve ? "Approved" : "Rejected"; e.Remarks = x.Approve ? "" : x.Remarks;
    if (e.CreatedBy > 0) Notify(db, e.CreatedBy, $"{e.Title}: {e.Status}" + (x.Approve ? "" : $". {x.Remarks}"));
    await db.SaveChangesAsync(); return Results.Ok(e);
}).RequireAuthorization(p => p.RequireRole("Admin", "SuperAdmin"));
ev.MapPost("/publish", async (Db db, int eventId) =>
{
    var e = (await db.Events.FindAsync(eventId))!;
    if (!(e.Status == "Approved" || (e.Status == "Draft" && e.CreatedBy == 0))) return Bad("Approve the event before publishing");
    e.Status = "Published"; await db.SaveChangesAsync(); return Results.Ok(e);
}).RequireAuthorization(p => p.RequireRole("Admin", "SuperAdmin"));
ev.MapPost("/cancel", async (Db db, int eventId) =>
{
    var e = (await db.Events.FindAsync(eventId))!;
    e.Status = "Cancelled";
    foreach (var r in await db.Registrations.Where(r => r.EventId == eventId && !r.Cancelled).ToListAsync()) Notify(db, r.UserId, $"{e.Title} was cancelled");
    await db.SaveChangesAsync(); return Results.Ok(e);
}).RequireAuthorization(p => p.RequireRole("Admin", "SuperAdmin"));

// Competitions, teams, registrations
ev.MapPost("/competitions", async (Db db, int eventId, CompetitionInput x) =>
{
    if (x.MinMembers < 1 || x.MaxMembers < x.MinMembers || x.FeePerPerson < 0) return Bad("Check team size and fee");
    var c = new Competition { EventId = eventId };
    db.Add(c).CurrentValues.SetValues(x);
    await db.SaveChangesAsync(); return Results.Ok(c);
});
ev.MapGet("/teams", (Db db, int eventId) => db.Teams.Where(t => db.Competitions.Any(c => c.Id == t.CompetitionId && c.EventId == eventId)).ToListAsync());
ev.MapPost("/teams/{id:int}/paid", async (Db db, int eventId, int id) =>
    await db.Teams.Where(t => t.Id == id && db.Competitions.Any(c => c.Id == t.CompetitionId && c.EventId == eventId))
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsPaid, true)) == 1 ? Results.Ok() : Results.NotFound());
ev.MapPost("/teams/{id:int}/reject-payment", async (Db db, int eventId, int id) =>
{
    var t = await db.Teams.FirstOrDefaultAsync(t => t.Id == id && !t.IsPaid && db.Competitions.Any(c => c.Id == t.CompetitionId && c.EventId == eventId));
    if (t is null) return Results.NotFound();
    t.PaymentRef = "";
    Notify(db, t.LeaderId, $"Payment for team {t.Name} was not accepted. Send the correct reference.");
    await db.SaveChangesAsync(); return Results.Ok();
});
ev.MapGet("/registrations", (Db db, int eventId) => (from r in db.Registrations join u in db.Users on r.UserId equals u.Id where r.EventId == eventId select new { u.Id, u.Name, u.Email, r.Cancelled }).ToListAsync());

// Volunteers
ev.MapGet("/applications", (Db db, int eventId) => db.VolunteerApplications.Where(a => a.EventId == eventId).ToListAsync());
ev.MapPost("/applications/{id:int}/{decision:regex(^(approve|reject)$)}", async (Db db, int eventId, int id, string decision) =>
{
    var a = await db.VolunteerApplications.FirstOrDefaultAsync(a => a.Id == id && a.EventId == eventId);
    if (a is null) return Results.NotFound();
    if (a.Status != "Pending") return Bad("Already decided");
    var e = (await db.Events.FindAsync(eventId))!;
    if (decision == "approve" && await db.VolunteerApplications.CountAsync(v => v.EventId == eventId && v.Status == "Approved") >= e.VolunteersNeeded) return Bad("Volunteer places are full");
    a.Status = decision == "approve" ? "Approved" : "Rejected";
    Notify(db, a.UserId, $"Volunteer application for {e.Title}: {a.Status}");
    await db.SaveChangesAsync(); return Results.Ok(a);
});
ev.MapPost("/applications/{id:int}/assignments", async (Db db, int eventId, int id, AssignmentInput x) =>
{
    var a = await db.VolunteerApplications.FirstOrDefaultAsync(a => a.Id == id && a.EventId == eventId && a.Status == "Approved");
    if (a is null || !await db.Departments.AnyAsync(d => d.Id == x.DepartmentId)) return Bad("Need an approved volunteer and a valid department");
    db.Add(new VolunteerAssignment { ApplicationId = id, DepartmentId = x.DepartmentId, Responsibility = x.Responsibility });
    Notify(db, a.UserId, $"New duty: {x.Responsibility}");
    await db.SaveChangesAsync(); return Results.Ok();
});

// Resources, budget, attendance, report
ev.MapPost("/resources", async (Db db, int eventId, ResourceInput x) =>
{
    var r = new Resource { EventId = eventId }; db.Add(r).CurrentValues.SetValues(x);
    await db.SaveChangesAsync(); return r;
});
ev.MapPut("/resources/{id:int}", async (Db db, int eventId, int id, ResourceInput x) =>
{
    var r = await db.Resources.FirstOrDefaultAsync(r => r.Id == id && r.EventId == eventId);
    if (r is null) return Results.NotFound();
    db.Entry(r).CurrentValues.SetValues(x); await db.SaveChangesAsync(); return Results.Ok(r);
});
ev.MapPost("/budget", async (Db db, int eventId, BudgetInput x) =>
{
    var r = new EventBudget { EventId = eventId }; db.Add(r).CurrentValues.SetValues(x);
    await db.SaveChangesAsync(); return r;
});
ev.MapPost("/attendance/{userId:int}", async (Db db, int eventId, int userId) =>
{
    var allowed = await db.Registrations.AnyAsync(r => r.EventId == eventId && r.UserId == userId && !r.Cancelled)
        || await db.VolunteerApplications.AnyAsync(a => a.EventId == eventId && a.UserId == userId && a.Status == "Approved")
        || await db.TeamMembers.AnyAsync(m => m.UserId == userId && db.Competitions.Any(c => c.Id == m.CompetitionId && c.EventId == eventId));
    if (!allowed) return Bad("User is not part of this event");
    if (await db.Attendance.AnyAsync(a => a.EventId == eventId && a.UserId == userId)) return Bad("Already marked");
    db.Add(new Attendance { EventId = eventId, UserId = userId, MarkedAt = DateTime.Now });
    await db.SaveChangesAsync(); return Results.Ok();
});
ev.MapGet("/report", async (Db db, int eventId) =>
{
    var res = await db.Resources.Where(r => r.EventId == eventId).ToListAsync();
    var bud = await db.EventBudgets.Where(r => r.EventId == eventId).ToListAsync();
    return new
    {
        Registered = await db.Registrations.CountAsync(r => r.EventId == eventId && !r.Cancelled),
        Attended = await db.Attendance.CountAsync(a => a.EventId == eventId),
        ApprovedVolunteers = await db.VolunteerApplications.CountAsync(a => a.EventId == eventId && a.Status == "Approved"),
        EstimatedCost = res.Sum(r => r.EstimatedCost) + bud.Sum(r => r.Estimated),
        ActualCost = res.Sum(r => r.ActualCost) + bud.Sum(r => r.Actual),
        Resources = res,
        Assignments = await (from x in db.VolunteerAssignments join a in db.VolunteerApplications on x.ApplicationId equals a.Id where a.EventId == eventId select new { a.UserId, x.DepartmentId, x.Responsibility }).ToListAsync()
    };
});

// Student and volunteer (used by the MAUI app)
var me = app.MapGroup("/api").RequireAuthorization();
me.MapGet("/events", async (Db db, ClaimsPrincipal p) => { var org = Org(p); var all = p.IsInRole("SuperAdmin"); var list = await db.Events.Where(e => e.Status == "Published" && e.End > DateTime.Now && (all || e.OrgId == org)).OrderBy(e => e.Start).ToListAsync(); await FillRegistered(db, list); return list; });
me.MapGet("/events/{id:int}/competitions", async (Db db, ClaimsPrincipal p, int id) => !p.IsInRole("SuperAdmin") && await Open(db, id, Org(p)) is null ? Results.NotFound() : Results.Ok(await db.Competitions.Where(c => c.EventId == id).ToListAsync()));
me.MapGet("/departments", (Db db) => db.Departments.ToListAsync());

var st = app.MapGroup("/api").RequireAuthorization(p => p.RequireRole("Student"));
st.MapPost("/events/{id:int}/register", async (Db db, ClaimsPrincipal p, int id) =>
{
    await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
    var e = await Open(db, id, Org(p)); var uid = Me(p);
    if (e is null || e.Deadline < DateTime.Now) return Bad("Registration is closed");
    var r = await db.Registrations.FirstOrDefaultAsync(r => r.EventId == id && r.UserId == uid);
    if (r is { Cancelled: false }) return Bad("Already registered");
    if (await db.Registrations.CountAsync(r => r.EventId == id && !r.Cancelled) >= e.Limit) return Bad("Event is full");
    if (r is null) db.Add(new Registration { EventId = id, UserId = uid }); else r.Cancelled = false;
    Notify(db, uid, $"Registered for {e.Title}");
    await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok();
});
st.MapDelete("/events/{id:int}/register", async (Db db, ClaimsPrincipal p, int id) =>
{
    var uid = Me(p); var e = await Open(db, id, Org(p));
    if (e is null || e.Deadline < DateTime.Now) return Bad("Cancellation is closed");
    await db.Registrations.Where(r => r.EventId == id && r.UserId == uid).ExecuteUpdateAsync(s => s.SetProperty(r => r.Cancelled, true));
    return Results.NoContent();
});
st.MapPost("/competitions/{id:int}/teams", async (Db db, ClaimsPrincipal p, int id, TeamInput x) =>
{
    var c = await db.Competitions.FindAsync(id);
    var e = c is null ? null : await Open(db, c.EventId, Org(p));
    if (c is null || e is null || e.Deadline < DateTime.Now) return Bad("Registration is closed");
    var uid = Me(p); var org = Org(p);
    var emails = x.MemberEmails.Select(m => m.Trim().ToLower()).Distinct().ToList();
    var found = await db.Users.Where(u => emails.Contains(u.Email) && u.Role == "Student" && u.OrgId == org).Select(u => u.Id).ToListAsync();
    if (found.Count != emails.Count) return Bad("Every member needs a student account at your university");
    var ids = found.Append(uid).Distinct().ToList();
    if (ids.Count < c.MinMembers || ids.Count > c.MaxMembers) return Bad($"Team size must be {c.MinMembers} to {c.MaxMembers}");
    if (await db.TeamMembers.AnyAsync(m => m.CompetitionId == id && ids.Contains(m.UserId))) return Bad("A member is already in a team");
    await using var tx = await db.Database.BeginTransactionAsync();
    var t = new Team { CompetitionId = id, LeaderId = uid, Name = x.Name, Fee = c.FeePerPerson * ids.Count };
    db.Add(t); await db.SaveChangesAsync();
    foreach (var m in ids) { db.Add(new TeamMember { TeamId = t.Id, CompetitionId = id, UserId = m }); Notify(db, m, $"Added to team {t.Name} for {c.Title}"); }
    await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Ok(t);
});
st.MapPost("/teams/{id:int}/payment", async (Db db, ClaimsPrincipal p, int id, PaymentInput x) =>
{
    var uid = Me(p);
    var t = await db.Teams.FirstOrDefaultAsync(t => t.Id == id && t.LeaderId == uid);
    if (t is null) return Results.NotFound();
    if (t.IsPaid) return Bad("Already paid");
    if (string.IsNullOrWhiteSpace(x.Reference)) return Bad("Enter your payment reference");
    t.PaymentRef = x.Reference.Trim();
    await db.SaveChangesAsync(); return Results.Ok();
});
st.MapPost("/events/{id:int}/volunteer", async (Db db, ClaimsPrincipal p, int id, VolunteerInput x) =>
{
    var uid = Me(p);
    if (await Open(db, id, Org(p)) is null || !await db.Departments.AnyAsync(d => d.Id == x.DepartmentId)) return Bad("Invalid event or department");
    if (await db.VolunteerApplications.AnyAsync(a => a.EventId == id && a.UserId == uid)) return Bad("Already applied");
    db.Add(new VolunteerApplication { EventId = id, UserId = uid, DepartmentId = x.DepartmentId });
    await db.SaveChangesAsync(); return Results.Ok();
});
st.MapGet("/me", async (Db db, ClaimsPrincipal p) =>
{
    var uid = Me(p);
    var prof = await db.Users.FindAsync(uid);
    var uni = await UniName(db, prof?.OrgId);
    return new
    {
        UserId = uid,
        Name = prof?.Name, Email = prof?.Email, RegNo = prof?.RegNo, Department = prof?.Department, Program = prof?.Program,
        Status = prof?.Status, University = uni, CreatedAt = prof?.CreatedAt,
        Teams = await (from m in db.TeamMembers
                       join t in db.Teams on m.TeamId equals t.Id
                       join c in db.Competitions on t.CompetitionId equals c.Id
                       where m.UserId == uid
                       select new { t.Id, t.Name, c.EventId, t.Fee, t.IsPaid, t.PaymentRef, IsLeader = t.LeaderId == uid }).ToListAsync(),
        Registrations = await db.Registrations.Where(r => r.UserId == uid).ToListAsync(),
        Applications = await db.VolunteerApplications.Where(a => a.UserId == uid).ToListAsync(),
        Duties = await (from x in db.VolunteerAssignments join a in db.VolunteerApplications on x.ApplicationId equals a.Id where a.UserId == uid select new { a.EventId, x.DepartmentId, x.Responsibility }).ToListAsync(),
        Attendance = await db.Attendance.Where(a => a.UserId == uid).ToListAsync(),
        Notifications = await db.Notifications.Where(n => n.UserId == uid).OrderByDescending(n => n.CreatedAt).ToListAsync()
    };
});
sup.MapGet("/requests", async (Db db) =>
    await (from o in db.Organizations
           where !o.IsApproved
           let a = db.Users.FirstOrDefault(u => u.OrgId == o.Id && u.Role == "Admin")
           select new { o.Id, o.Name, o.EmailDomain, AdminEmail = a != null ? a.Email : "", AdminName = a != null ? a.Name : "" }).ToListAsync());

sup.MapGet("/users", async (Db db) =>
{
    var orgs = await db.Organizations.ToDictionaryAsync(o => o.Id, o => o.Name);
    var users = await db.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
    return users.Select(u => new { u.Id, u.Name, u.Email, u.Role, u.Status, u.RegNo, University = u.OrgId is int oid && orgs.ContainsKey(oid) ? orgs[oid] : null, u.CreatedAt }).ToList();
});
// Recovery: super admin mints a fresh one-time password for any account.
sup.MapPost("/users/{id:int}/reset-password", async (Db db, int id) =>
{
    var u = await db.Users.FindAsync(id);
    if (u is null) return Results.NotFound();
    var pass = GenPassword();
    u.PasswordHash = hasher.HashPassword(u, pass);
    await db.SaveChangesAsync();
    return Results.Ok(new { u.Email, password = pass });
});

sup.MapGet("/organizations", async (Db db) =>
{
    var list = await db.Organizations.ToListAsync();
    var counts = await db.Users.Where(u => u.Role == "Student").GroupBy(u => u.OrgId).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
    var map = counts.Where(c => c.Key != null).ToDictionary(c => c.Key!.Value, c => c.N);
    var adminEmails = await db.Users.Where(u => u.Role == "Admin" && u.OrgId != null).ToListAsync();
    foreach (var o in list)
    {
        o.Students = map.TryGetValue(o.Id, out var n) ? n : 0;
        o.Admins = adminEmails.Where(a => a.OrgId == o.Id).Select(a => a.Email).ToList();
    }
    return list;
});
ev.MapGet("/details", async (Db db, int eventId) =>
{
    var ids = await db.Registrations.Where(r => r.EventId == eventId && !r.Cancelled).Select(r => r.UserId)
        .Union(db.VolunteerApplications.Where(a => a.EventId == eventId).Select(a => a.UserId))
        .Union(db.TeamMembers.Where(m => db.Competitions.Any(c => c.Id == m.CompetitionId && c.EventId == eventId)).Select(m => m.UserId)).ToListAsync();
    return new
    {
        People = await db.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.Name, u.Email }).ToListAsync(),
        Competitions = await db.Competitions.Where(c => c.EventId == eventId).ToListAsync(),
        Budget = await db.EventBudgets.Where(x => x.EventId == eventId).ToListAsync(),
        Present = await db.Attendance.Where(a => a.EventId == eventId).Select(a => a.UserId).ToListAsync(),
        Applications = await db.VolunteerApplications.Where(a => a.EventId == eventId).ToListAsync(),
        Assignments = await (from x in db.VolunteerAssignments
                             join a in db.VolunteerApplications on x.ApplicationId equals a.Id
                             where a.EventId == eventId
                             select new { a.UserId, x.DepartmentId, x.Responsibility }).ToListAsync()
    };
});
app.Run();

record StudentSignup(string Name, string Email, string Password, int UniversityId, string? InviteCode, string? RegNo, string? Department, string? Program);
record StatusCheck(string Email);
record ChangePw(string? CurrentPassword = null, string? NewPassword = null);
record DecisionInput(string? Reason);
record UniversitySignup(string University, string Name, string Email, string Password, string EmailDomain);
record PaymentInput(string Reference);
record FocalInput(string Name, string Email, string Password, string Department);
record ReviewInput(bool Approve, string Remarks);
record NewUser(string Name, string Email, string Password);
record Login(string Email, string Password);
record Named(string Name, string? EmailDomain = null);
record AdminGen(string? Name = null, string? Email = null, string? Password = null);
record EnrollStudent(string? Name = null, string? Email = null, string? RegNo = null, string? Department = null, string? Program = null, string? Password = null);
record EventInput(string Title, string Department, string FocalPerson, string Description, string Venue, DateTime Start, DateTime End, DateTime Deadline, int Limit, int VolunteersNeeded, string? Category = null, decimal Fee = 0);
record CompetitionInput(string Title, int MinMembers, int MaxMembers, decimal FeePerPerson, DateTime Date, int DurationMinutes);
record TeamInput(string Name, List<string> MemberEmails);
record VolunteerInput(int DepartmentId);
record AssignmentInput(int DepartmentId, string Responsibility);
record ResourceInput(string Name, int Quantity, decimal EstimatedCost, decimal ActualCost, bool IsAvailable);
record BudgetInput(string Item, decimal Estimated, decimal Actual);