# Xbox UWP client authentication

## Decision

The Xbox client is a UWP application. It does not need Xbox Live identity verification merely to connect to Studworks services.

The initial supported authentication path is **Studworks account authentication**. Xbox identity linking is a separate, optional integration and must remain unavailable until the server can validate an Xbox-issued signed identity token using an approved Xbox authentication flow.

## UWP sign-in flow

1. The UWP client presents the player's Studworks username and password.
2. It sends an HTTPS `POST /login/v1` request using JSON:
   ```json
   {
     "username": "player-name",
     "password": "player-password"
   }
   ```
3. The API verifies the credentials against the account database and creates a database-backed session.
4. The API returns the authenticated `userId` and sets the `.ROBLOSECURITY` session cookie.
5. The UWP client retains the session cookie using its platform-supported secure HTTP cookie handling and sends it on subsequent API requests.
6. The API validates the cookie against the session store. The client must not invent or submit a user ID/XUID as proof of identity.

The client must use HTTPS, must not log passwords or session-cookie values, and should clear its locally retained session when the player signs out. Session cookies must not be embedded in the application package.

## Existing API behavior

- `POST /login/v1`: username/password sign-in and session-cookie issuance.
- `xbox/*`: Xbox-oriented data endpoints require a valid Studworks session cookie; they do not prove Xbox identity.
- `xboxlive/connect`: requires an existing valid Studworks session and issues a session cookie. It is not Xbox Live authentication.
- `xboxlive/has-linked-account`: currently reports whether a valid Studworks session is present; it must not be interpreted as proof of a linked Xbox identity.
- `xboxlive/link-existing-user`: legacy account-login/linking route. Do not use it as the primary UWP sign-in path.
- `xboxlive/disconnect`: legacy account-link management route. Do not expose Xbox identity-link controls in the UWP client until verified Xbox identity support is implemented.

## Future optional Xbox identity integration

When supported by the approved Xbox platform flow, the server may accept an Xbox-issued signed identity token and validate its signature, issuer, audience, expiration, and required claims before extracting the XUID. Only that verified XUID may be linked to a Studworks account.

A raw XUID, client-supplied header, device platform label, or UWP package identity is not sufficient proof of the player's Xbox account.

## Security boundary

Studworks account authentication proves ownership of a Studworks account. It does **not** prove ownership of an Xbox account, grant Xbox platform permissions, or establish Xbox certification/distribution approval. These are separate concerns.
