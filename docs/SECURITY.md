# API security

ChowkBeram.Common.Security is an OAuth 2.0 resource-server library. ChowkBeram delegates identity provider duties to an external OpenID Connect provider. That provider manages passwords, sign-in, MFA, consent, keys, issuance, refresh and revocation. Production projects must never expose token creation endpoints or generate tokens. Only the isolated tests create disposable signing material.

## Configuration and migration

Remove local signing secrets and the old Issuer and RequireHttpsMetadata settings. Retire any previously deployed shared credentials. Change scope requirements from RequiredClaims to Scopes. Use an API audience distinct from the OIDC client ID.

```json
{
    "Security": {
        "Jwt": {
            "Authority": "https://issuer.example.invalid",
            "Audience": "inventory-api",
            "RoleClaim": "roles",
            "ScopeClaim": "scope",
            "ClockSkewSeconds": 30
        },
        "Policies": {
            "Inventory.Read": {
                "Scopes": ["inventory.read"],
                "Roles": ["reader", "admin"],
                "RequiredClaims": ["tenant=example"]
            }
        }
    }
}
```

Set Security**Jwt**Authority to the exact trusted issuer, including any tenant path and trailing slash. Security**Jwt**Audience identifies this API. Optionally set Security**Jwt**MetadataAddress to a trusted HTTPS discovery URL. These URLs must have no credentials, query or fragment. Never derive them from a request. Clock skew is bounded to 0 through 120 seconds. Registration validates local settings at startup. Framework discovery and JWKS retrieval happen on demand. Keep HTTPS egress available for the provider. The framework caches metadata and refreshes on schedule and on unknown signing keys. Allow overlap during rotation. The first request with a new key may receive 401 while refresh completes.

The default requires RFC 9068 access token types at+jwt or application/at+jwt. For a provider that issues generic JWTs with a documented, exclusive purpose claim, set **both** Security**Jwt**AccessTokenClaim and Security**Jwt**AccessTokenValue, for example token_use and access. This replaces the type check with a single exact purpose value. Never choose a claim shared with ID tokens. Providers without an unambiguous access-token convention require a separate review. The API checks signature, exact issuer, audience, lifetime including expiration and any not-before value, and a single nonempty sub. Opaque tokens are unsupported. Offline validation cannot detect every revocation before expiration.

## Request pipeline

Register AddChowkBeramSecurity(builder.Configuration), then call UseChowkBeramWeb(), UseAuthentication() and UseAuthorization() in order. Use RequireAuthorization("Inventory.Read") on protected routes. The fallback requires authentication. Mark public routes explicitly with AllowAnonymous(). Missing or invalid credentials result in 401 on protected endpoints. Valid credentials without permission result in 403.

Inbound mapping is disabled. The stable user key is (iss, sub) from one authenticated identity. Id aliases Subject. Email is optional and unsuitable for authorization. Policies require every listed scope and claim plus any listed role. Scope values are case-sensitive, space-delimited tokens. Role values are individual claims. Policy arrays must be nonempty, indexed from zero and use the documented property casing. RequiredClaims uses one name=value pair per entry. Avoid writing tokens, personal claims or secrets into logs or error responses.

## Servicing

[GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) affects Microsoft.Bcl.Cryptography and .NET runtimes through 10.0.15 on the 10.x line. Central transitive pinning promotes the 10.0.16 dependency into the Security package. Deploy .NET and ASP.NET Core 10.0.16 or a later serviced 10.x patch on every host. Rebuild self-contained applications and container images. SDK selection alone cannot patch independent deployments. CI audits every severity and fails on restore warnings or reported vulnerabilities.

## Development-only HTTP support

HTTP-based OIDC authorities are permitted only when:

- The hosting environment is Development.
- AllowDevelopmentLoopbackHttp is explicitly enabled.
- The authority uses a loopback address.

Production and Staging continue to require HTTPS.
Existing JWT validation requirements remain unchanged.

