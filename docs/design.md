# GeoIP: design

Status: phase G1 (this repository's first feature). Decision Q21 (2026-12-08): the Platform core owns languages; the
GeoIP module owns countries and cities.

## What this phase does

1. **IP address to location.** `IGeoIpResolver` (Core) is the port; Infrastructure has two implementations:
   - `MmdbGeoIpResolver`: a MaxMind-format database file read with
     [MaxMind.Db](https://github.com/maxmind/MaxMind-DB-Reader-dotnet) (Apache-2.0, managed code, memory-mapped). One
     reader serves DB-IP Lite (country or city), MaxMind GeoLite2 and GeoIP2 (Country or City): they share the GeoIP2
     record layout (`country.iso_code`, `registered_country`, `continent.code`, `subdivisions[0].iso_code`,
     `city.names.en`), which is all it reads. A code that is not an ISO 3166-1 country (`ZZ`, `EU`, `AP`) is unknown.
   - `NullGeoIpResolver`: no database configured (or the file is missing or damaged): every address is unknown. The
     module still loads, the lookup still works, nothing is guessed.

   Private, loopback, carrier-grade NAT (100.64/10), link-local, documentation, multicast and unique-local addresses
   are unknown without a lookup (`IpAddresses.IsPublic`); an IPv4-mapped IPv6 address is looked up as IPv4. A
   resolver never throws for an address.
2. **Endpoints** (`/api/geo`):
   - `GET /ip/me`: anonymous and tenant-optional. It only tells callers about themselves, and readers need it before
     they sign in. The address is `HttpContext.Connection.RemoteIpAddress` after the platform's forwarded-headers
     middleware: the module never reads `X-Forwarded-For` itself, so it trusts exactly the proxies the platform trusts.
   - `GET /ip?address=`: needs `geoip.locate`, because it tells where someone else is.
   - The answer never contains the address. Callers keep the country, not the IP.
3. **The `geo.countries` lookup** (`Web/Lookups/GeoLookups.cs`), built with the platform's `ILookupModule` builder:
   - Source: the static ISO 3166-1 list in Core (`IsoCountries`, 249 entries), through
     `Source(_ => IsoCountries.All.AsQueryable())`.
   - Key: the alpha-2 code (`EG`). Text: Arabic by default, English for an English request (`Text("en", ...)`).
   - Search: both names, the alpha-2 and the alpha-3 code. Columns: alpha-3, numeric code, both names.
   - No permission (the user's decision: public, non-personal lists need none). The host's lookup routes still need a
     signed-in caller (`RequireAuthorization` on `/lookups`) and a tenant, like every lookup.
   - **A non-EF source works.** The engine (`Platform/src/WebApi/WebApi/Lookups/LookupDefinition.cs`) builds plain
     LINQ expressions and runs them with `ToListAsync`/`CountAsync` only when the provider is EF Core's
     (`IAsyncQueryProvider`); otherwise with `ToList()`/`Count()`. Its search is `x.Field != null &&
     x.Field.ToLower().Contains(q.ToLowerInvariant())`, which LINQ to Objects runs as is; its tree `hasChildren`
     (`Queryable.Any` over the source) would too. Nothing failed. Two in-memory differences to know about:
     `ToLower()` and the text order use the request's culture instead of the database collation (fine for Arabic and
     English names), and Arabic spelling variants are not folded (searching `السعوديه` with `ه` does not find
     `السعودية`); the same holds for EF sources, so it is the engine's behaviour, not this module's.

The tests run the lookup through `tests/.../Support/LookupHarness.cs`, which builds the host's expressions (the host's
`LookupSet` is internal to the WebApi, not a package), and the resolver over small `.mmdb` files the tests write
(`Support/MmdbWriter.cs`): no downloaded database, no network.

## The countries list

Unicode CLDR 46 (`cldr-json` tag 46.1.0): names from `cldr-localenames-full/main/ar` and `main/en`
(`territories.json`), alpha-3 and numeric codes from `cldr-core/supplemental/codeMappings.json`. Every two-letter
CLDR territory except the ones ISO 3166-1 does not assign: AC, CP, CQ, DG, EA, EU, EZ, IC, QO, TA, UN, XA, XB, XK, ZZ
(249 left, the ISO 3166-1 count). The names are CLDR's standard ones (e.g. "Hong Kong SAR China",
"Palestinian Territories" / "الأراضي الفلسطينية"); a deployment that needs other wording changes them in its own
fork of the list, not in the lookup. Attribution: THIRD-PARTY-NOTICES.md.

To regenerate (a newer CLDR): read the three files, keep the codes above, write one
`new("EG", "EGY", "818", "Egypt", "مصر"),` line per code, ordered by code, into `IsoCountries.cs`, and run the tests
(count, codes, names).

## Getting a database

No database file is ever committed or shipped in the module package. Each deployment downloads its own and sets
`GeoIP:DatabasePath` to it (an absolute path on the WebApi's disk, or a volume mounted on every pool that loads the
module).

| | DB-IP Lite | MaxMind GeoLite2 |
| --- | --- | --- |
| Get it | https://db-ip.com/db/lite.php: "IP to Country Lite" or "IP to City Lite", MMDB format, monthly | https://www.maxmind.com/en/geolite2/signup: free account, a licence key, then `GeoLite2-Country` or `GeoLite2-City` (`.tar.gz` holding the `.mmdb`) |
| Key | none | the deployment's own licence key: keep it in the deployment's secrets, never in this repository or in module settings committed anywhere |
| Licence | CC BY 4.0: link "IP Geolocation by DB-IP" (https://db-ip.com) where its data is shown | GeoLite2 EULA: attribution; refresh regularly and delete outdated copies; no redistribution |
| Updates | monthly | twice a week |

Example (DB-IP country, a month at a time):

```powershell
$month = Get-Date -Format 'yyyy-MM'
Invoke-WebRequest "https://download.db-ip.com/free/dbip-country-lite-$month.mmdb.gz" -OutFile "dbip-country-lite-$month.mmdb.gz"
# decompress, put it on the volume (e.g. /data/geoip/dbip-country-lite-2026-12.mmdb), then set GeoIP:DatabasePath to it
```

Use a new file name for every version: the module memory-maps the file it has open, so replace it by switching the
setting (the module reloads), not by overwriting it in place. Delete the old file afterwards.

Country accuracy is good in all of them; city level in the Middle East and North Africa is weak in free data (mobile
carriers and CGNAT concentrate traffic at a few hubs). Do not promise city-level features before a spot check with
known Egyptian and Gulf addresses.

## Not in this phase (next)

1. **`geo.cities`.** A `City` row (id, `CountryCode`, Arabic and English names, optional subdivision) with
   `ParentField("CountryCode")` and the parent lookup `geo.countries`, so a picker cascades country → city. The source
   needs Arabic city names, which neither DB-IP Lite nor GeoLite2 has: candidates are GeoNames `cities15000` (CC BY 4.0,
   alternate names include Arabic) or a curated list for the MENA editions. Large lists need an index-friendly source
   (a table in the module's own schema, or a sorted in-memory array with a prefix search).
2. **Database updates.** A hosted updater (leader-elected on the worker pool): download, check (opens; 8.8.8.8 → US;
   a known Egyptian address → EG), write to a shared volume as `geoip/{provider}/{edition}/{version}.mmdb`, publish
   `geoip.database-updated.v1`, swap readers without a reload, keep two versions. An admin status page (database type,
   build date, "update now").
3. **The edition banner** (Module.Seo, `docs/site-and-crawl.md`): no redirect by IP, since Googlebot crawls from the US
   and would never see other editions; the site asks `/api/geo/ip/me` and shows a dismissible banner suggesting the
   reader's regional edition (for example Egypt or Gulf). The page itself never changes by IP.
4. **Readers targeting.** The Readers service and the Flutter app take the country from `/ip/me` (or, as a library,
   from the same resolver) for the default language and edition, regional news and per-country analytics. Readers
   is a separate service, not a module host: the resolver would move into a small library package both reference.
5. **Platform side** (from the November plan draft): explicit `ForwardedHeadersOptions` per hop instead of the
   `ASPNETCORE_FORWARDEDHEADERS_ENABLED` variable, a host facade (`IGeoLocator`) and a lazy per-request geo feature,
   per-tenant switches (`Enabled`, precision `Country|City`), and attribution in the site footer driven by the active
   database.
6. **Unload test.** Prove with a collectible load context that MaxMind.Db keeps nothing of the module after unload
   (the module decodes into plain dictionaries for that reason).

## Privacy

Look up in memory; keep the result, never the raw address. The module logs no addresses. Country-level defaults are a
legitimate interest; city-level personalisation on the public site needs the reader's consent.
