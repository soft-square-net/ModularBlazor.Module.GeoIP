# Clean Architecture in this module

This module follows [Ardalis Clean Architecture](https://github.com/ardalis/CleanArchitecture), adapted to what a
ModularBlazor runtime module is: an assembly set that the host loads into a collectible load context, maps under
`/api/geo`, and can unload again. The layout is the `platform-module-ca` template's, without a database.

## The layers

```
src/
  WebApi.Modules.GeoIP.Core/             Core (ModuleLayer Domain)
    Locations/GeoLocation.cs              GeoLocation, GeoPrecision, GeoDatabaseInfo
    Locations/IGeoIpResolver.cs           the port: address -> location, never throws
    Locations/IpAddresses.cs              which addresses can be placed (public unicast)
    Countries/Country.cs IsoCountries.cs  ISO 3166-1, Arabic and English names (CLDR)
  WebApi.Modules.GeoIP.UseCases/         UseCases (ModuleLayer Application)
    GeoIpPermissions.cs GeoIpOptions.cs Behaviors/LoggingBehavior.cs
    Locate/LocateAddress.cs               LocateAddressQuery, LocateCallerQuery, their handlers, GeoLocationDto
  WebApi.Modules.GeoIP.Infrastructure/   Infrastructure (compiled as Application: no EF Core, no WebApi.Data)
    Resolvers/MmdbGeoIpResolver.cs        MaxMind.Db over a .mmdb file
    Resolvers/NullGeoIpResolver.cs        no database
    InfrastructureServiceExtensions.cs    AddInfrastructureServices(), CreateResolver()
  WebApi.Modules.GeoIP.Web/              Web: the entry assembly and composition root (ModuleLayer Module, ModuleUsesData false)
    GeoIpModule.cs                        IRuntimeModule: manifest (id geoip, prefix geo), permissions, settings
    Configurations/                       ServiceConfigs, MediatorConfig
    GeoIpRoutes.cs                        the only ICarterModule: the route table
    Endpoints/                            one endpoint class per route (REPR)
    Lookups/GeoLookups.cs                 ILookupModule: geo.countries
tests/
  WebApi.Modules.GeoIP.UnitTests/        resolvers, use cases, the lookup (Support/: MmdbWriter, LookupHarness)
```

## Dependency rules

```
Core  <-  UseCases  <-  Web
  ^                      |
  +---  Infrastructure <-+
```

- Core references nothing of the module. UseCases references Core. Infrastructure references Core and UseCases (for
  the settings type).
- Web wires them together (`ServiceConfigs`); endpoints bind the request, `ISender.Send` a query, map the `Result`.
- Nothing static holds a module type outside the module: the resolver is a singleton in the module's container,
  disposed on unload; loggers come from `ILoggerFactory`, never `ILogger<T>`; MaxMind.Db decodes into plain
  dictionaries.

## Adding a lookup

Add a `lookups.For<T>("name")` to `GeoLookups.Register` (key, text, `Text("en", ...)`, `SearchOn`, and for a
dependent list `ParentField` with the parent lookup's key), then a test through `LookupHarness`. A lookup without a
`Source` reads the module's DbContext, which this module has none of: give every lookup a source.
