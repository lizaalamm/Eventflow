using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace EventFlow.Mobile;

public record EventItem(int Id, string Title, string Department, string FocalPerson, string Description, string Venue, DateTime Start, DateTime End, DateTime Deadline);
public record Reg(int EventId, bool Cancelled);
public record Me(List<Reg> Registrations);
public record Uni(int Id, string Name);
public record Session(string Token, string Role, string Name);

public static partial class Api
{
    // The Android emulator reaches your PC through 10.0.2.2
    static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5080/api/" : "http://localhost:5080/api/")
    };
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task SignUp(string name, string email, string password, int universityId, string inviteCode) =>
        await Check(await Http.PostAsJsonAsync("auth/signup", new { name, email, password, universityId, inviteCode }));

    public static async Task Login(string email, string password)
    {
        var res = await Check(await Http.PostAsJsonAsync("auth/login", new { email, password }));
        var s = (await res.Content.ReadFromJsonAsync<Session>(Json))!;
        Role = s.Role;
        Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s.Token);
    }

    public static async Task<List<Uni>> Universities() => (await Http.GetFromJsonAsync<List<Uni>>("universities", Json))!;
    public static void Logout() => Http.DefaultRequestHeaders.Authorization = null;
    public static async Task<List<EventItem>> Events() => (await Http.GetFromJsonAsync<List<EventItem>>("events", Json))!;
    public static async Task<bool> IsRegistered(int id) =>
        (await Http.GetFromJsonAsync<Me>("me", Json))!.Registrations.Any(r => r.EventId == id && !r.Cancelled);
    public static async Task Register(int id) => await Check(await Http.PostAsync($"events/{id}/register", null));
    public static async Task Cancel(int id) => await Check(await Http.DeleteAsync($"events/{id}/register"));

    static async Task<HttpResponseMessage> Check(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return res;
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new Exception("Wrong email or password, or your session ended. Log in again.");
        var text = await res.Content.ReadAsStringAsync();
        try { text = JsonDocument.Parse(text).RootElement.GetProperty("error").GetString()!; } catch { }
        throw new Exception(string.IsNullOrWhiteSpace(text) ? $"Request failed ({(int)res.StatusCode})" : text);
    }
}
