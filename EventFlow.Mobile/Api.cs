using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace EventFlow.Mobile;

public record EventItem(int Id, string Title, string Department, string FocalPerson, string Description, string Venue, DateTime Start, DateTime End, DateTime Deadline);
public record Reg(int EventId, bool Cancelled);
public record Me(List<Reg> Registrations);
public record Uni(int Id, string Name);

/// <summary>Thrown by Login when the account exists but is still awaiting admin approval.</summary>
public class PendingLogin : Exception { public PendingLogin(string email) : base(email) { } }
public record StatusInfo(string Status, string? University, DateTime CreatedAt, string? Reason);
public record AccessRequest(int Id, string Name, string Email, string RegNo, string Department, string Program, string Status, DateTime CreatedAt, string? RejectReason);
public record StudentRow(int Id, string Name, string Email, string RegNo, string Status);
public record UniRequest(int Id, string Name, string EmailDomain, string AdminEmail, string AdminName);
public record UserRow(int Id, string Name, string Email, string Role, string Status, string RegNo, string University, DateTime CreatedAt);
public record Person(int Id, string Name, string Email);
public record AppRow(int Id, int UserId, int DepartmentId, string Status);
public record Assign(int UserId, int DepartmentId, string Responsibility);
public record Details(List<Person> People, List<int> Present, List<AppRow> Applications, List<Comp> Competitions, List<Assign> Assignments);

public static partial class Api
{
    // Android (phone or emulator) reaches the PC through its Wi-Fi address;
    // the API binds http://0.0.0.0:5080 so both work. If your PC's IP changes,
    // update this address (ipconfig / Get-NetIPAddress) and rebuild.
    static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(DeviceInfo.Platform == DevicePlatform.Android ? "http://172.24.146.137:5080/api/" : "http://localhost:5080/api/")
    };
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task SignUp(string name, string email, string password, int universityId, string inviteCode, string regNo, string department = "", string program = "") =>
        await Check(await Http.PostAsJsonAsync("auth/signup", new { name, email, password, universityId, inviteCode, regNo, department, program }));

    public static async Task Login(string email, string password)
    {
        var res = await Check(await Http.PostAsJsonAsync("auth/login", new { email, password }));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        var status = root.TryGetProperty("status", out var st) ? st.GetString() : null;
        // No token yet: the account is still waiting for university admin approval.
        if (status == "Pending") { PendingEmail = email; throw new PendingLogin(email); }
        if (status == "Rejected")
        {
            var reason = root.TryGetProperty("reason", out var rs) ? rs.GetString() : "";
            throw new Exception(string.IsNullOrWhiteSpace(reason)
                ? "Your account request was declined by your university admin."
                : "Your account request was declined. " + reason);
        }
        Role = root.GetProperty("role").GetString() ?? "";
        Name = root.TryGetProperty("name", out var nm) ? nm.GetString() ?? "" : "";
        Email = root.TryGetProperty("email", out var em) ? em.GetString() ?? email : email;
        University = root.TryGetProperty("university", out var un) ? un.GetString() ?? "" : "";
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", root.GetProperty("token").GetString());
    }

    public record Allot(string Email, string Password);

    public static async Task<Allot> AllotAdmin(int orgId)
    {
        var res = await Check(await Http.PostAsJsonAsync($"super/organizations/{orgId}/admins", new { }));
        return (await res.Content.ReadFromJsonAsync<Allot>(Json))!;
    }

    public static async Task<List<Uni>> Universities() => (await Http.GetFromJsonAsync<List<Uni>>("universities", Json))!;
    public static void Logout()
    {
        Http.DefaultRequestHeaders.Authorization = null;
        Role = Name = Email = University = PendingEmail = PendingPassword = "";
    }

    // ---- approval / pending flow ----
    public static async Task<StatusInfo> Status(string email)
    {
        var res = await Http.PostAsJsonAsync("auth/status", new { email }, Json);
        if (!res.IsSuccessStatusCode) throw new Exception("Could not check the status right now.");
        return (await res.Content.ReadFromJsonAsync<StatusInfo>(Json))!;
    }

    // ---- university admin ----
    public static async Task<List<AccessRequest>> AccessRequests() =>
        (await Http.GetFromJsonAsync<List<AccessRequest>>("admin/requests", Json))!;
    public static async Task DecideRequest(int id, bool approve, string reason = "") =>
        await Check(await Http.PostAsJsonAsync($"admin/requests/{id}/{(approve ? "approve" : "reject")}", new { reason }));
    public static async Task<List<StudentRow>> Students() =>
        (await Http.GetFromJsonAsync<List<StudentRow>>("admin/students", Json))!;
    public static async Task<string> EnrollStudent(string name, string email, string regNo, string department = "", string program = "", string password = "")
    {
        var res = await Check(await Http.PostAsJsonAsync("admin/students", new { name, email, regNo, department, program, password }));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("password").GetString() ?? "";
    }

    // ---- super admin ----
    public static async Task<List<UniRequest>> UniRequests() =>
        (await Http.GetFromJsonAsync<List<UniRequest>>("super/requests", Json))!;
    public static async Task OrgAction(int id, string action) => await Act($"super/organizations/{id}/{action}");
    public static async Task<List<UserRow>> Users() =>
        (await Http.GetFromJsonAsync<List<UserRow>>("super/users", Json))!;
    public static async Task<Allot> AddUniversity(string name, string emailDomain)
    {
        var res = await Check(await Http.PostAsJsonAsync("super/organizations", new { name, emailDomain }));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var admin = doc.RootElement.GetProperty("admin");
        return new Allot(admin.GetProperty("email").GetString() ?? "", admin.GetProperty("password").GetString() ?? "");
    }
    public static async Task<List<EventItem>> Events() => (await Http.GetFromJsonAsync<List<EventItem>>("events", Json))!;
    public static async Task<bool> IsRegistered(int id) =>
        (await Http.GetFromJsonAsync<Me>("me", Json))!.Registrations.Any(r => r.EventId == id && !r.Cancelled);
    public static async Task Register(int id) => await Check(await Http.PostAsync($"events/{id}/register", null));
    public static async Task Cancel(int id) => await Check(await Http.DeleteAsync($"events/{id}/register"));

    public static async Task<string> RegisterUniversity(string university, string name, string email, string password, string emailDomain)
    {
        var res = await Check(await Http.PostAsJsonAsync("auth/register-university",
            new { university, name, email, password, emailDomain }));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() ?? "" : "Request submitted.";
    }

    // ---- password recovery / change ----
    public static async Task ChangePassword(string current, string next) =>
        await Check(await Http.PostAsJsonAsync("auth/change-password", new { currentPassword = current, newPassword = next }));

    public static async Task<string> ResetPassword(int userId)
    {
        var res = await Check(await Http.PostAsJsonAsync($"super/users/{userId}/reset-password", new { }));
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("password").GetString() ?? "";
    }

    // ---- event create / edit / delete ----
    public static async Task CreateEvent(string title, string category, string department, string focalPerson,
        string description, string venue, DateTime start, DateTime end, DateTime deadline,
        int limit, int volunteersNeeded, decimal fee) =>
        await Check(await Http.PostAsJsonAsync("admin/events", new
        { title, category, department, focalPerson, description, venue, start, end, deadline, limit, volunteersNeeded, fee }));

    public static async Task EditEvent(int id, string title, string category, string department, string focalPerson,
        string description, string venue, DateTime start, DateTime end, DateTime deadline,
        int limit, int volunteersNeeded, decimal fee) =>
        await Check(await Http.PutAsJsonAsync($"admin/events/{id}", new
        { title, category, department, focalPerson, description, venue, start, end, deadline, limit, volunteersNeeded, fee }));

    public static async Task DeleteEvent(int id) => await Check(await Http.DeleteAsync($"admin/events/{id}"));

    // ---- participants: people, check-ins, volunteer decisions, competitions ----
    public static async Task<Details> EventDetails(int id) =>
        (await Http.GetFromJsonAsync<Details>($"admin/events/{id}/details", Json))!;

    public static async Task MarkPresent(int eventId, int userId) =>
        await Check(await Http.PostAsync($"admin/events/{eventId}/attendance/{userId}", null));

    public static async Task VolunteerDecide(int eventId, int applicationId, bool approve) =>
        await Check(await Http.PostAsync($"admin/events/{eventId}/applications/{applicationId}/{(approve ? "approve" : "reject")}", null));

    public static async Task AddCompetition(int eventId, string title, int minMembers, int maxMembers,
        decimal feePerPerson, DateTime date, int durationMinutes) =>
        await Check(await Http.PostAsJsonAsync($"admin/events/{eventId}/competitions", new
        { title, minMembers, maxMembers, feePerPerson, date, durationMinutes }));

    public static async Task DeleteCompetition(int id) => await Check(await Http.DeleteAsync($"admin/competitions/{id}"));

    static async Task<HttpResponseMessage> Check(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return res;
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new Exception("Wrong email or password, or your session ended. Log in again.");
        var text = await res.Content.ReadAsStringAsync();
        try { text = JsonDocument.Parse(text).RootElement.GetProperty("error").GetString()!; } catch { }
        throw new Exception(string.IsNullOrWhiteSpace(text) ? $"Request failed ({(int)res.StatusCode})" : text);
    }
}
