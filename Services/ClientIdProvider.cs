namespace CSculator.Services;

public interface IClientIdProvider
{
    string GetOrCreate();
}

/// <summary>Gives each browser an anonymous random ID, kept in a cookie. It holds no personal data.</summary>
public sealed class ClientIdProvider(IHttpContextAccessor accessor) : IClientIdProvider
{
    private const string CookieName = "csculator_client";

    public string GetOrCreate()
    {
        var context = accessor.HttpContext
            ?? throw new InvalidOperationException("No active request.");

        // Same request: reuse the ID made earlier, since the new cookie is not in Request yet.
        if (context.Items[CookieName] is string current)
        {
            return current;
        }

        if (!context.Request.Cookies.TryGetValue(CookieName, out var id)
            || !Guid.TryParse(id, out _))
        {
            id = Guid.NewGuid().ToString("N");

            context.Response.Cookies.Append(CookieName, id, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddYears(1)
            });
        }

        context.Items[CookieName] = id;
        return id;
    }
}