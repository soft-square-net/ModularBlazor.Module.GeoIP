# Third-party notices

## Unicode CLDR (country names and codes)

`src/WebApi.Modules.GeoIP.Core/Countries/IsoCountries.cs` holds the Arabic and English territory names of Unicode CLDR 46
(`cldr-json`: `cldr-localenames-full/main/{ar,en}/territories.json`) and the alpha-3 and numeric codes of
`cldr-core/supplemental/codeMappings.json`.

Copyright © 1991-2024 Unicode, Inc. Used under the Unicode License v3: https://www.unicode.org/license.txt
(source: https://github.com/unicode-org/cldr-json, tag 46.1.0).

## MaxMind.Db

The module reads MaxMind-format databases with [MaxMind.Db](https://github.com/maxmind/MaxMind-DB-Reader-dotnet)
(Apache License 2.0), restored from nuget.org and copied into the module's build output.

## IP databases (not included)

No IP database is part of this repository or of the module's build output. The operator downloads one:

- **DB-IP Lite** (https://db-ip.com/db/lite.php), CC BY 4.0. Pages that show data from it must link to DB-IP:
  `<a href="https://db-ip.com">IP Geolocation by DB-IP</a>`.
- **MaxMind GeoLite2** (https://www.maxmind.com/en/geolite2/eula), under MaxMind's GeoLite2 EULA, with a MaxMind
  account and licence key that each deployment keeps to itself.
