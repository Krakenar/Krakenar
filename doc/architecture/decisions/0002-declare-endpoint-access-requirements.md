# 2. Declare endpoint access requirements

Date: 2026-12-28

## Status

Accepted

## Context

Most administration controllers already require an authenticated user. Public routes were reachable only because they had no authorization attribute. A later omission would publish an API that nobody meant to expose.

## Decision

Authorization is deny-by-default. `AddKrakenarAuthorization` sets a fallback policy that requires an authenticated user. Every controller declares `[Authorize]` or `[AllowAnonymous]`. Endpoints that are not controllers opt out of the fallback policy explicitly.

The following routes stay public on purpose:

- Published content (`/api/contents/.../published` and `/api/contents/published`) is the read API that client applications consume without credentials.
- `/health` is probed by orchestrators and load balancers that do not hold API credentials.
- `/admin` serves the administration SPA, including the sign-in screen, before a session exists.

Token issuance, sign-in, and API version discovery are also anonymous. Static files are served before authorization so the SPA assets can load. Swagger remains public when it is enabled.

## Consequences

A new controller or mapped endpoint that forgets to declare access requirements is rejected for anonymous callers. Public routes stay public only when they opt in with `[AllowAnonymous]` or an equivalent endpoint convention.

The fallback policy also challenges requests that match no endpoint. `RestoreUnmatchedNotFound` restores those unmatched requests to `404 Not Found` so unknown URLs keep the existing not-found and admin redirect behaviour.
