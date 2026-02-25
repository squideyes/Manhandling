# Using Discord as an Identity Provider in ASP.NET / Blazor

> ⚠️ **Design document — not yet implemented.** No OAuth packages are installed, and no authentication middleware is configured in any project. This document describes the planned integration approach. The domain model (User, LinkedIdentity, IdentityProviderMapping) is defined and ready for this integration.

## 1. Create a Discord Application

Go to the [Discord Developer Portal](https://discord.com/developers/applications), create a new application, then under **OAuth2**:

- Add a redirect URI: `https://localhost:PORT/signin-discord` (for development)
- Note your **Client ID** and **Client Secret**

---

## 2. Install the NuGet Package

```bash
dotnet add package AspNet.Security.OAuth.Discord
```

This is from the `AspNet.Security.OAuth.Providers` community library.

---

## 3. Configure Services

In `Program.cs`:

```csharp
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = DiscordAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie()
.AddDiscord(options =>
{
    options.ClientId     = builder.Configuration["Discord:ClientId"]!;
    options.ClientSecret = builder.Configuration["Discord:ClientSecret"]!;

    // Optional: request extra scopes
    options.Scope.Add("email");        // user's email
    options.Scope.Add("guilds");       // servers the user is in

    // Optional: save the access token for later API calls
    options.SaveTokens = true;
});

// Required for Blazor Web App with interactive rendering
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();
```

Then in the middleware pipeline:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

---

## 4. Store Secrets Safely

Use User Secrets in development:

```bash
dotnet user-secrets set "Discord:ClientId" "YOUR_CLIENT_ID"
dotnet user-secrets set "Discord:ClientSecret" "YOUR_CLIENT_SECRET"
```

In production, use environment variables or Azure Key Vault.

---

## 5. Add Login/Logout Endpoints

Because Blazor interactive components don't support HTTP redirects directly, add a minimal API endpoint for the auth flow:

```csharp
// Minimal API approach
app.MapGet("/login", () => Results.Challenge(
    new AuthenticationProperties { RedirectUri = "/" },
    [DiscordAuthenticationDefaults.AuthenticationScheme]
));

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});
```

---

## 6. Use Auth State in Blazor Components

```razor
@inject AuthenticationStateProvider AuthStateProvider

<AuthorizeView>
    <Authorized>
        <p>Hello, @context.User.Identity?.Name!</p>
        <a href="/logout">Log out</a>
    </Authorized>
    <NotAuthorized>
        <a href="/login">Log in with Discord</a>
    </NotAuthorized>
</AuthorizeView>
```

---

## 7. Access Discord Claims

Discord exposes claims you can read from the `ClaimsPrincipal`:

```csharp
var userId   = User.FindFirstValue(ClaimTypes.NameIdentifier); // Discord user ID
var username = User.FindFirstValue(ClaimTypes.Name);
var email    = User.FindFirstValue(ClaimTypes.Email);           // if scope requested
var avatar   = User.FindFirstValue("urn:discord:avatar:url");
```

---

## 8. Guild Membership Discovery

After login, use the saved access token to retrieve the user's guild list. This is how the platform determines which chapter(s) a user belongs to.

```csharp
// Retrieve guilds after OAuth — requires "guilds" scope
var accessToken = await HttpContext.GetTokenAsync("access_token");

using var http = new HttpClient();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

var response = await http.GetFromJsonAsync<List<DiscordGuild>>(
    "https://discord.com/api/v10/users/@me/guilds");

// Match against configured guild → chapter mappings
foreach (var guild in response)
{
    var mapping = await db.IdentityProviderMappings
        .FirstOrDefaultAsync(m => m.ExternalIdentifier == guild.Id.ToString()
                                && m.ProviderType == "Discord");
    if (mapping is not null)
    {
        // User is a member of a mapped guild → affiliate with chapter
    }
}

public record DiscordGuild(ulong Id, string Name, string? Icon, bool Owner, ulong Permissions);
```

For role discovery within a specific guild, use the `guilds.members.read` scope and call:

```
GET https://discord.com/api/v10/users/@me/guilds/{guild.id}/member
```

This returns the user's roles within that guild, which are then mapped to Manhandling roles via the `RoleMappings` config.

---

## 9. Role Mapping from Discord to Manhandling

Discord roles within a guild map to Manhandling roles. The mapping is configurable per organization:

```json
{
  "guildId": "1234567890",
  "chapterId": "pauseai-us",
  "roleMappings": [
    { "discordRoleName": "National Leader", "manhandlingRole": "ChapterLead" },
    { "discordRoleName": "Coordinator",     "manhandlingRole": "Coordinator" },
    { "discordRoleName": "Captain",         "manhandlingRole": "Captain" },
    { "discordRoleName": "Volunteer",       "manhandlingRole": "Volunteer" }
  ]
}
```

If a user has no mapped role, they default to `Volunteer`. If they have multiple mapped roles, the highest-privilege role wins. Role sync happens on every login; manual overrides in Manhandling take precedence over Discord-derived roles.

---

## 10. Multi-Guild Handling

PauseAI has one primary Discord server plus chapter-specific servers in some countries. A single user may be in multiple mapped guilds:

| Guild | Chapter | User's Role |
|---|---|---|
| PauseAI (main server) | Org-wide + role-based chapter | `@PauseAI US` role → PauseAI US |
| PauseAI Nederland (separate server) | PauseAI NL | `@Volunteer` |

**Resolution logic:**

1. Collect all chapter affiliations from all mapped guilds
2. Set `HomeChapter` = the most specific chapter (separate guild > role-derived chapter)
3. Register opt-ins for any additional chapters
4. If a user has a leadership role in any guild, that role applies to the corresponding chapter

If conflicts arise (e.g., `ChapterLead` in one guild but `Volunteer` in another for the same chapter), the higher role wins and is logged for admin review.

---

## 11. Linking Secondary Identity Providers

Not all PauseAI chapter members use Discord. Some chapters maintain Google Workspaces, Slack, or email lists. The platform supports **identity linking** so these members can participate without a Discord account.

On the login page, users see:

```
Log in with:
  [Discord]  (primary)
  [Google]   (for chapters using Google Workspace)
  [Email]    (magic link — for anyone)
```

When a user logs in with a secondary provider:

1. Platform checks for an existing user with the same **verified email**
2. If found, offers to link the new provider to the existing account
3. If not found, creates a new user and assigns the home chapter based on the provider's mapping

A user with multiple linked providers can log in via any of them. All resolve to the same internal `UserId`.

See [Architecture: Identity Federation](ARCHITECTURE.md#identity-federation-for-secondary-providers) for the full data model and migration strategy.

---

## Notes

- **Blazor Web App**: Make sure interactive render mode components use `@rendermode InteractiveServer` (or `InteractiveAuto`) and that auth state is properly cascaded via `<CascadingAuthenticationState>`.
- **MAUI Blazor Hybrid**: The MAUI app authenticates via the API's token endpoint (OAuth device flow or PKCE), not cookie auth. The access token is stored in secure device storage and sent as a Bearer token to the API.
- **No OpenID Connect**: Discord OAuth2 does not support OIDC natively, so you can't use `AddOpenIdConnect`. The community provider handles Discord-specific endpoints for you.
- **Rate Limits**: Discord API rate limits apply to guild and member lookups. Cache guild membership for the session duration and refresh on next login rather than polling.
- **Bot Token Alternative**: For richer guild member data (roles, nicknames) without requiring the `guilds.members.read` scope from each user, consider using a Discord bot token that is a member of the mapped guilds. The bot can look up any member's roles on demand.
