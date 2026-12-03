using System.Globalization;
using Citaspp.Web.Contracts;
using Microsoft.JSInterop;

namespace Citaspp.Web.Client;

public sealed class FirebaseClient(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private IJSObjectReference? module;

    public bool IsConfigured { get; private set; }
    public bool IsAuthenticated { get; private set; }
    public bool IsAuthorized { get; private set; }
    public bool IsAdmin { get; private set; }
    public string? UserEmail { get; private set; }
    public string? DeviceTimeZoneId { get; private set; }
    public event Action? StateChanged;

    public async Task InitializeAsync()
    {
        var result = await (await GetModuleAsync()).InvokeAsync<FirebaseStatus>("initialize");
        IsConfigured = result.Configured;
        IsAuthenticated = result.Authenticated;
        IsAuthorized = result.Authorized;
        IsAdmin = result.IsAdmin;
        UserEmail = result.Email;
        DeviceTimeZoneId = result.DeviceTimeZoneId;
        StateChanged?.Invoke();
    }

    public async Task SignInAsync(string email, string password)
    {
        var result = await (await GetModuleAsync())
            .InvokeAsync<FirebaseSignInResult>("signIn", email, password);
        IsAuthenticated = true;
        IsAuthorized = result.Authorized;
        IsAdmin = result.IsAdmin;
        UserEmail = result.Email;
        DeviceTimeZoneId = result.DeviceTimeZoneId;
        StateChanged?.Invoke();
    }

    public async Task SignOutAsync()
    {
        await (await GetModuleAsync()).InvokeVoidAsync("signOut");
        IsAuthenticated = false;
        IsAuthorized = false;
        IsAdmin = false;
        UserEmail = null;
        StateChanged?.Invoke();
    }

    public async Task ValidateDeviceClockAsync()
    {
        var deviceTimeZoneId = await (await GetModuleAsync()).InvokeAsync<string>("validateDeviceClock");
        if (DeviceTimeZoneId != deviceTimeZoneId)
        {
            DeviceTimeZoneId = deviceTimeZoneId;
            StateChanged?.Invoke();
        }
    }

    public async Task<AppointmentResponse[]> GetAppointmentsAsync(DateTimeOffset start, DateTimeOffset end)
        => await (await GetModuleAsync()).InvokeAsync<AppointmentResponse[]>(
            "getAppointments",
            start.ToString("O", CultureInfo.InvariantCulture),
            end.ToString("O", CultureInfo.InvariantCulture));

    public async Task<AppointmentResponse[]> GetAllAppointmentsAsync()
        => await (await GetModuleAsync()).InvokeAsync<AppointmentResponse[]>("getAllAppointments");

    public async Task<AppointmentResponse?> GetAppointmentAsync(int id)
        => await (await GetModuleAsync()).InvokeAsync<AppointmentResponse?>("getAppointment", id);

    public async Task<SharedConfigurationResponse> GetConfigurationAsync()
        => await (await GetModuleAsync()).InvokeAsync<SharedConfigurationResponse>("getConfiguration");

    public async Task SaveConfigurationSectionsAsync(IReadOnlyDictionary<string, object> sections)
        => await (await GetModuleAsync()).InvokeVoidAsync("saveConfigurationSections", sections);

    public async Task<string[]> GetAuthorizedUidsAsync()
        => await (await GetModuleAsync()).InvokeAsync<string[]>("getAuthorizedUids");

    public async Task AddAuthorizedUidAsync(string uid)
        => await (await GetModuleAsync()).InvokeVoidAsync("addAuthorizedUid", uid);

    public async Task<LocalMigrationPreview> GetLocalMigrationPreviewAsync()
        => await (await GetModuleAsync()).InvokeAsync<LocalMigrationPreview>("getLocalMigrationPreview");

    public async Task<int> ImportLocalAppointmentsAsync(int expectedLocalCount)
        => await (await GetModuleAsync()).InvokeAsync<int>("importLocalAppointments", expectedLocalCount);

    public async Task<int> CreateAppointmentAsync(AppointmentResponse appointment)
        => await (await GetModuleAsync()).InvokeAsync<int>("createAppointment", appointment);

    public async Task UpdateAppointmentAsync(AppointmentResponse appointment)
        => await (await GetModuleAsync()).InvokeVoidAsync("updateAppointment", appointment);

    public async Task DeleteAppointmentAsync(int id)
        => await (await GetModuleAsync()).InvokeVoidAsync("deleteAppointment", id);

    public async Task DeleteAppointmentsAsync(int[] ids)
        => await (await GetModuleAsync()).InvokeVoidAsync("deleteAppointments", ids);

    public async Task SaveMovedAppointmentsAsync(AppointmentResponse[] appointments)
        => await (await GetModuleAsync()).InvokeVoidAsync("saveMovedAppointments", appointments);

    public async Task<int> SubscribeAppointmentsAsync<T>(
        DateTimeOffset start,
        DateTimeOffset end,
        DotNetObjectReference<T> callback)
        where T : class
        => await (await GetModuleAsync()).InvokeAsync<int>(
            "subscribeAppointments",
            start.ToString("O", CultureInfo.InvariantCulture),
            end.ToString("O", CultureInfo.InvariantCulture),
            callback);

    public async Task UnsubscribeAppointmentsAsync(int subscriptionId)
        => await (await GetModuleAsync()).InvokeVoidAsync("unsubscribeAppointments", subscriptionId);

    public async Task<int> SubscribeConfigurationAsync<T>(DotNetObjectReference<T> callback)
        where T : class
        => await (await GetModuleAsync()).InvokeAsync<int>("subscribeConfiguration", callback);

    public async Task UnsubscribeConfigurationAsync(int subscriptionId)
        => await (await GetModuleAsync()).InvokeVoidAsync("unsubscribeConfiguration", subscriptionId);

    public static string UserFriendlyError(Exception exception)
    {
        var message = exception.Message;
        if (message.Contains("DEVICE_CLOCK_OUT_OF_SYNC", StringComparison.Ordinal))
        {
            return "La fecha y hora del equipo difieren más de 5 minutos del reloj de Firebase. Corrige la fecha, la hora y la zona horaria del dispositivo y vuelve a intentarlo.";
        }

        if (message.Contains("auth/invalid-credential", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("auth/wrong-password", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("auth/user-not-found", StringComparison.OrdinalIgnoreCase))
        {
            return "El correo o la contraseña no son correctos.";
        }

        if (message.Contains("auth/too-many-requests", StringComparison.OrdinalIgnoreCase))
        {
            return "Se han realizado demasiados intentos. Espera un momento y vuelve a intentarlo.";
        }

        if (message.Contains("permission-denied", StringComparison.OrdinalIgnoreCase))
        {
            return "Firebase rechazó el acceso. Comprueba que la cuenta tenga un UID autorizado.";
        }

        if (message.Contains("no está autorizada", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("no está autorizado", StringComparison.OrdinalIgnoreCase))
        {
            return "Esta cuenta no tiene acceso. Pide al administrador que añada su UID en Configuración > Accesos.";
        }

        return "No se pudo conectar con Firebase. Comprueba la configuración y las reglas de Firestore.";
    }

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            await module.DisposeAsync();
        }
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync()
    {
        module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./firebase-client.js");
        return module;
    }

    public sealed record FirebaseStatus(
        bool Configured,
        bool Authenticated,
        bool Authorized,
        string? Email,
        bool IsAdmin,
        string? DeviceTimeZoneId);
    public sealed record FirebaseSignInResult(
        string? Email,
        bool IsAdmin,
        bool Authorized,
        string? DeviceTimeZoneId);
    public sealed record LocalMigrationPreview(
        string MigrationStatus,
        int CloudAppointmentCount,
        int LocalAppointmentCount,
        bool CanMigrate);
}
