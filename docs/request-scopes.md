# Series request scopes

Search results display existing requests for the title, including season-only requests. A request for season 1 does not imply a request for season 2 or the entire series. Each scope retains its own status and interested users.

The details dialog offers an explicit entire-series request when no episodes are in the user's catalog. Missing seasons and episodes can be requested separately. For an ongoing series already in the catalog, the monitoring action remains available.

An existing series request can be supported from its missing seasons; an existing season request can be supported from its missing episodes. These actions explicitly name the scope receiving support. An exact existing request takes precedence. Declined or canceled requests retain the reopening confirmation.

The confirmation dialog names the scope and only shows the necessary season/episode fields. Creating or supporting a request refreshes the details in place. Closing details refreshes the cached search presentation without discarding the search filters.

`GET /WUN/v1/request-scopes?kind=Series&tmdbId=…` validates identifiers and metadata visibility for the authenticated user. It returns scope IDs, season/episode numbers, status, support count and that user's participation; it does not expose identities or internal notes. Responses are not cached.

Existing exact-scope identities and request records remain unchanged. An additive index on `(kind,tmdb)` supports title lookups.

Regression coverage: API visibility, privacy, scope isolation and duplicate support; browser tests for PT/EN, mobile, whole-series requests, scoped support and retained modal state.
