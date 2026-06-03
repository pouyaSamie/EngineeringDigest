FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# ── Layer 1: project manifests only ──────────────────────────────────────────
# Copied before the source so Docker caches this layer until a .csproj or
# global.json changes.  dotnet restore only re-runs when dependencies change.
COPY global.json Directory.Build.props Directory.Packages.props EngineeringDigest.sln ./
COPY src/EngineeringDigest.Domain/EngineeringDigest.Domain.csproj                 src/EngineeringDigest.Domain/
COPY src/EngineeringDigest.Application/EngineeringDigest.Application.csproj       src/EngineeringDigest.Application/
COPY src/EngineeringDigest.Infrastructure/EngineeringDigest.Infrastructure.csproj src/EngineeringDigest.Infrastructure/
COPY src/EngineeringDigest.Admin/EngineeringDigest.Admin.csproj                   src/EngineeringDigest.Admin/

RUN dotnet restore src/EngineeringDigest.Admin/EngineeringDigest.Admin.csproj --disable-parallel

# ── Layer 2: full source ──────────────────────────────────────────────────────
# Invalidated by any source change, but restore above stays cached.
COPY src/ src/
RUN dotnet publish src/EngineeringDigest.Admin/EngineeringDigest.Admin.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN if [ -f /etc/apt/sources.list.d/ubuntu.sources ]; then \
        sed -i \
            -e 's|http://archive.ubuntu.com/ubuntu|http://mirror.arvancloud.ir/ubuntu|g' \
            -e 's|http://security.ubuntu.com/ubuntu|http://mirror.arvancloud.ir/ubuntu|g' \
            /etc/apt/sources.list.d/ubuntu.sources; \
    elif [ -f /etc/apt/sources.list ]; then \
        sed -i \
            -e 's|http://archive.ubuntu.com/ubuntu|http://mirror.arvancloud.ir/ubuntu|g' \
            -e 's|http://security.ubuntu.com/ubuntu|http://mirror.arvancloud.ir/ubuntu|g' \
            /etc/apt/sources.list; \
    fi \
    && apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "EngineeringDigest.Admin.dll"]
