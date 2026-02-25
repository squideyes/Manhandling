# Twilio Integration

> ⚠️ **Design document — not yet implemented.** No Twilio NuGet packages are installed, and no provider interfaces or implementations exist in the codebase. This document describes the planned integration approach.

> Twilio Programmable Video · Twilio Programmable Voice · Access Tokens · Webhooks

Manhandling will use **Twilio** as the primary real-time communication provider. Two Twilio products are planned:

| Product | Use Case | Manhandling Feature |
|---|---|---|
| **Programmable Video** | Browser/mobile video rooms | Facilitated sessions (letter-writing, training, 1-on-1 coaching) |
| **Programmable Voice** | Conference calls over PSTN/VoIP | Phone banks (volunteers calling legislative targets with coordinator support) |

Both are consumed via Twilio's REST API and server-side .NET SDK (`Twilio` NuGet package). The front-end uses Twilio's JavaScript SDK (`twilio-video`) for video and the Twilio Voice JS SDK (`@twilio/voice-sdk`) for browser-based dialing.

---

## Architecture

```
┌──────────────────────────────────────────────────────┐
│  Blazor Web / MAUI Client                            │
│                                                      │
│  ┌──────────────┐   ┌──────────────┐                 │
│  │ twilio-video  │   │ @twilio/     │                 │
│  │ JS SDK        │   │ voice-sdk    │                 │
│  └──────┬───────┘   └──────┬───────┘                 │
│         │                  │                          │
│         │  Access Token    │  Access Token             │
│         │  (JWT)           │  (JWT)                    │
└─────────┼──────────────────┼─────────────────────────┘
          │                  │
          ▼                  ▼
┌─────────────────────────────────────────┐
│  Manhandling API                        │
│                                         │
│  POST /api/sessions/{id}/join           │
│  POST /api/sessions/{id}/phone-token    │
│  POST /api/webhooks/twilio/video        │
│  POST /api/webhooks/twilio/voice        │
│                                         │
│  ┌─────────────────────────────┐        │
│  │ IMeetingProvider             │        │
│  │   └─ TwilioMeetingProvider   │        │
│  ├─────────────────────────────┤        │
│  │ IConferenceProvider          │        │
│  │   └─ TwilioConferenceProvider│        │
│  └─────────────────────────────┘        │
└──────────────┬──────────────────────────┘
               │  REST API
               ▼
┌──────────────────────────┐
│  Twilio Cloud            │
│                          │
│  Video Rooms  ──────┐    │
│  Voice Conferences ─┤    │
│  Recordings ────────┘    │
│                          │
│  Status Callbacks ──────►│ webhooks back to API
└──────────────────────────┘
```

---

## Provider Interfaces

The business logic never calls Twilio directly. Two interfaces abstract the integration:

### IMeetingProvider (Video)

```csharp
public interface IMeetingProvider
{
    /// Create a room and return its metadata (SID, URL, etc.)
    Task<MeetingRoom> CreateRoomAsync(CreateRoomRequest request, CancellationToken ct = default);

    /// Generate a short-lived access token for a participant to join a room
    Task<string> GenerateParticipantTokenAsync(Guid sessionId, Guid userId, string identity, CancellationToken ct = default);

    /// End the room and disconnect all participants
    Task EndRoomAsync(string roomSid, CancellationToken ct = default);

    /// List active participants in a room
    Task<IReadOnlyList<RoomParticipant>> GetParticipantsAsync(string roomSid, CancellationToken ct = default);
}
```

### IConferenceProvider (Voice)

```csharp
public interface IConferenceProvider
{
    /// Create a voice conference and return dial-in details
    Task<ConferenceInfo> CreateConferenceAsync(CreateConferenceRequest request, CancellationToken ct = default);

    /// Generate a capability token for browser-based dialing (Twilio Device)
    Task<string> GenerateVoiceTokenAsync(Guid sessionId, Guid userId, string identity, CancellationToken ct = default);

    /// Dial an external phone number into the conference (outbound call to a legislative target)
    Task<string> DialOutAsync(string conferenceSid, string toPhoneNumber, string callerId, CancellationToken ct = default);

    /// End the conference
    Task EndConferenceAsync(string conferenceSid, CancellationToken ct = default);
}
```

Both have a `Stub` implementation for development and testing that returns fake SIDs and tokens.

---

## Video Rooms — Facilitated Sessions

### Flow

1. **Coordinator creates a Session** — `POST /api/sessions`. A `Session` record is created with `MeetingProvider = "twilio-video"`.
2. **Room provisioned on demand** — When the coordinator clicks "Start Session," the API calls `IMeetingProvider.CreateRoomAsync()`, which creates a Twilio Video Room (type: `group`, max participants: configurable, default 10). The room SID and compose URL are stored in `MeetingProviderMetadata` (jsonb).
3. **Participants join** — Each participant calls `POST /api/sessions/{id}/join`. The API:
   - Validates the user is a `SessionParticipant` (or the host)
   - Calls `GenerateParticipantTokenAsync()` to mint a short-lived JWT (TTL: 4 hours)
   - Returns the token + room name to the client
4. **Client connects** — The Blazor/MAUI client uses `twilio-video` JS SDK (or native SDK on MAUI) to connect to the room.
5. **Session ends** — Coordinator clicks "End Session." API calls `EndRoomAsync()`, which completes the room. Twilio disconnects all participants.

### Room Configuration

| Setting | Value | Rationale |
|---|---|---|
| Room Type | `group` | Supports 2–50 participants, recording, dominant speaker events |
| Max Participants | 10 (default, configurable per session) | Facilitated sessions are small-group |
| Recording | Enabled per session (coordinator toggle) | Compliance + training review |
| Status Callback URL | `{baseUrl}/api/webhooks/twilio/video` | Room and participant lifecycle events |
| Media Region | Auto (Twilio selects nearest) | Minimize latency for distributed chapters |
| Empty Room Timeout | 5 minutes | Auto-cleanup if everyone drops |

### MeetingProviderMetadata (jsonb)

```json
{
  "provider": "twilio-video",
  "roomSid": "RM1234567890abcdef",
  "roomName": "session-{sessionId}",
  "roomType": "group",
  "recordingSid": "RT1234567890abcdef",
  "compositionSid": "CJ1234567890abcdef",
  "maxParticipants": 10,
  "createdAt": "2026-02-22T14:00:00Z"
}
```



---

## Voice Conferences — Phone Banks

Phone banks are the core outreach mechanic: a coordinator runs a session where volunteers call legislative targets in sequence, with the coordinator listening in for coaching.

### Flow

1. **Coordinator creates a Phone Bank session** — `MeetingProvider = "twilio-voice"`. Targets are pre-loaded from the campaign's `CampaignTargets`.
2. **Conference created** — When the coordinator starts the session, `IConferenceProvider.CreateConferenceAsync()` creates a Twilio Voice Conference. The conference SID is stored in `MeetingProviderMetadata`.
3. **Participants dial in** — Coordinator and volunteers join via browser (Twilio Device with `@twilio/voice-sdk`) or by calling a Twilio phone number. Each participant gets a capability token from `GenerateVoiceTokenAsync()`.
4. **Outbound calls to targets** — The coordinator triggers `DialOutAsync()` for the current target. Twilio places an outbound call from a Twilio number (or a verified caller ID) and bridges it into the conference. The volunteer talks; the coordinator can coach, mute, or whisper.
5. **Call completes** — The outbound leg ends. The coordinator logs the outcome in an `EngagementRecord`. The next target is queued.
6. **Session ends** — Coordinator ends the conference. All legs disconnect.

### Conference Configuration

| Setting | Value | Rationale |
|---|---|---|
| Conference Name | `phonebank-{sessionId}` | Unique per session |
| Max Participants | 20 | Coordinator + volunteers + outbound legs |
| Record | Optional (coordinator toggle) | Compliance + quality review |
| Coach Mode | Enabled | Coordinator can whisper to volunteer without target hearing |
| Wait URL | Hold music / silence | While waiting for outbound call to connect |
| Status Callback URL | `{baseUrl}/api/webhooks/twilio/voice` | Conference and call lifecycle events |
| Caller ID | Org-configured Twilio number | Consistent outbound identity per chapter |

### Outbound Dialing Details

```
Conference: phonebank-{sessionId}
  ├── Coordinator (browser, via @twilio/voice-sdk)
  ├── Volunteer A (browser, via @twilio/voice-sdk)
  └── Outbound leg → +1-202-555-0100 (target's office)
       └── Caller ID: +1-555-PAUSE-AI (chapter's Twilio number)
```

The coordinator can:
- **Mute/unmute** any participant via the API
- **Whisper** to the volunteer (coach mode — target doesn't hear)
- **End the outbound leg** without ending the conference
- **Dial the next target** immediately after hanging up the previous call

---

## Access Tokens

All client connections use **short-lived JWTs** generated server-side. Tokens are never stored in the database — they're minted on demand when a participant joins.

### Video Token

```csharp
// TwilioMeetingProvider.GenerateParticipantTokenAsync()
var grant = new VideoGrant { Room = roomName };
var token = new Token(
    accountSid,
    apiKeySid,
    apiKeySecret,
    identity: $"{userId}",
    expiration: DateTime.UtcNow.AddHours(4),
    grants: new HashSet<IGrant> { grant }
);
return token.ToJwt();
```

### Voice Token

```csharp
// TwilioConferenceProvider.GenerateVoiceTokenAsync()
var grant = new VoiceGrant { OutgoingApplicationSid = twimlAppSid };
var token = new Token(
    accountSid,
    apiKeySid,
    apiKeySecret,
    identity: $"{userId}",
    expiration: DateTime.UtcNow.AddHours(4),
    grants: new HashSet<IGrant> { grant }
);
return token.ToJwt();
```

Token generation uses **API Key + Secret** (not the Account Auth Token). API Keys are scoped and rotatable.

---

## Webhooks

Twilio sends status callbacks to the API for room, participant, and call lifecycle events.

### Video Webhooks (`POST /api/webhooks/twilio/video`)

| Event | Action |
|---|---|
| `room-created` | Log; update Session status |
| `participant-connected` | Upsert `SessionParticipant.JoinedAt` |
| `participant-disconnected` | Set `SessionParticipant.LeftAt` |
| `room-ended` | Update Session status; trigger recording composition if enabled |
| `recording-completed` | Store recording URL in `MeetingProviderMetadata` |
| `composition-completed` | Store composed recording URL; notify coordinator |

### Voice Webhooks (`POST /api/webhooks/twilio/voice`)

| Event | Action |
|---|---|
| `conference-start` | Log; update Session status |
| `conference-end` | Update Session status; finalize engagement records |
| `participant-join` | Update `SessionParticipant.JoinedAt` |
| `participant-leave` | Update `SessionParticipant.LeftAt` |
| `call-completed` | Log call duration and status on the `EngagementRecord` |
| `recording-completed` | Store recording URL |

### Webhook Security

All incoming webhooks are validated using Twilio's **request signature validation** (`X-Twilio-Signature` header). The API middleware:

1. Computes the expected signature from the request URL, POST body, and Auth Token
2. Compares it to the `X-Twilio-Signature` header
3. Rejects requests that don't match (returns `403`)

```csharp
// Middleware or action filter
var validator = new RequestValidator(authToken);
bool isValid = validator.Validate(requestUrl, parameters, signature);
```

---

## Recording & Compliance

| Feature | Video | Voice |
|---|---|---|
| Per-session toggle | ✓ | ✓ |
| Automatic consent prompt | Client shows "This session is being recorded" banner | IVR prompt: "This call may be recorded" |
| Storage | Twilio cloud (default 30-day retention) → download to IStorageProvider | Same |
| Composition | Multi-track → single composed MP4 | Single mixed audio file |
| Access control | Only host + OrgAdmin can access recordings | Same |
| Retention policy | Configurable per org (default: 90 days, then auto-delete from Twilio) | Same |

Recordings are **not** stored in the Manhandling database. The recording SID and a signed download URL are stored in `MeetingProviderMetadata`. The Workers project runs a background job to download recordings to the configured `IStorageProvider` before Twilio's retention window expires, then deletes them from Twilio.

---

## Configuration

All Twilio settings are injected via configuration (appsettings / environment variables / Aspire parameters):

```json
{
  "Twilio": {
    "AccountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "ApiKeySid": "SKxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "ApiKeySecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "VideoStatusCallbackUrl": "https://{host}/api/webhooks/twilio/video",
    "VoiceStatusCallbackUrl": "https://{host}/api/webhooks/twilio/voice",
    "TwimlAppSid": "APxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "DefaultCallerIds": {
      "US": "+15551234567",
      "UK": "+441234567890"
    }
  }
}
```

In development, use **Twilio test credentials** (free, no real calls/rooms) or the `StubMeetingProvider` / `StubConferenceProvider` that return fake data.

---

## Cost Considerations

| Resource | Twilio Pricing (approx.) | Notes |
|---|---|---|
| Video — Group Room | ~$0.004 / participant / minute | 10-person session × 60 min ≈ $2.40 |
| Video — Recording | ~$0.004 / participant / minute | Same rate as room |
| Video — Composition | ~$0.035 / composed minute | Only for multi-track → single file |
| Voice — Conference | ~$0.004 / participant / minute | Per leg (coordinator + volunteer + outbound) |
| Voice — Outbound PSTN | ~$0.014 / minute (US) | Varies by country |
| Voice — Phone Number | ~$1.15 / month (US local) | One per chapter recommended |
| Voice — Recording | ~$0.0025 / minute | Lower than video |

**Cost controls:**
- Empty room timeout (5 min) prevents orphaned rooms
- Max session duration (4 hours) hard cap
- Per-chapter monthly spend alerts via Twilio usage triggers
- Recording is opt-in, not default
- Background job cleans up stale rooms nightly

---

## Development & Testing

### Local Development

| Approach | Description |
|---|---|
| **Stub providers** | `StubMeetingProvider` and `StubConferenceProvider` return fake SIDs and tokens. No Twilio account needed. UI shows a mock video/audio interface. |
| **Twilio test credentials** | Free. Creates rooms and conferences that behave like real ones but don't charge. No actual media flows. |
| **ngrok / Twilio CLI** | For webhook testing. `twilio phone-numbers:update +15551234567 --voice-url=https://{ngrok-url}/api/webhooks/twilio/voice` |

### Integration Tests

```csharp
// Register stub in test DI container
services.AddSingleton<IMeetingProvider, StubMeetingProvider>();
services.AddSingleton<IConferenceProvider, StubConferenceProvider>();
```

### Environment Parity

| Environment | Provider | Twilio Account |
|---|---|---|
| Local (default) | Stub | None |
| Local (opt-in) | Twilio | Test credentials |
| Staging | Twilio | Test credentials |
| Production | Twilio | Live credentials |

---

## NuGet Packages

| Package | Purpose |
|---|---|
| `Twilio` | Server-side .NET SDK — REST API client, token generation |
| `Twilio.AspNet.Core` | ASP.NET Core helpers — request validation middleware, TwiML result types |

Client-side packages are loaded via npm/CDN in the Blazor Web app and bundled in the MAUI app:

| Package | Purpose |
|---|---|
| `twilio-video` | Browser-based video room connection |
| `@twilio/voice-sdk` | Browser-based voice dialing (Twilio Device) |