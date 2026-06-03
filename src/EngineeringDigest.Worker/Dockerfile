FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# ── Layer 1: project manifests only ──────────────────────────────────────────
# Copied before the source so Docker caches this layer until a .csproj or
# global.json changes.  dotnet restore only re-runs when dependencies change.
COPY global.json Directory.Build.props Directory.Packages.props EngineeringDigest.sln ./
COPY src/EngineeringDigest.Domain/EngineeringDigest.Domain.csproj                 src/EngineeringDigest.Domain/
COPY src/EngineeringDigest.Application/EngineeringDigest.Application.csproj       src/EngineeringDigest.Application/
COPY src/EngineeringDigest.Infrastructure/EngineeringDigest.Infrastructure.csproj src/EngineeringDigest.Infrastructure/
COPY src/EngineeringDigest.Worker/EngineeringDigest.Worker.csproj                 src/EngineeringDigest.Worker/

RUN dotnet restore src/EngineeringDigest.Worker/EngineeringDigest.Worker.csproj --disable-parallel

# ── Layer 2: full source ──────────────────────────────────────────────────────
# Invalidated by any source change, but restore above stays cached.
COPY src/ src/
RUN dotnet publish src/EngineeringDigest.Worker/EngineeringDigest.Worker.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "EngineeringDigest.Worker.dll"]
