# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
ARG CONTINUOUS_INTEGRATION_BUILD=true
ENV CI=true
ENV ContinuousIntegrationBuild=$CONTINUOUS_INTEGRATION_BUILD
WORKDIR /src
COPY ["Directory.Build.props", "./"]
COPY ["src/Krakenar.Contracts/Krakenar.Contracts.csproj", "src/Krakenar.Contracts/"]
COPY ["src/Krakenar.Contracts/packages.lock.json", "src/Krakenar.Contracts/"]
COPY ["src/Krakenar.Core/Krakenar.Core.csproj", "src/Krakenar.Core/"]
COPY ["src/Krakenar.Core/packages.lock.json", "src/Krakenar.Core/"]
COPY ["src/Krakenar.Infrastructure/Krakenar.Infrastructure.csproj", "src/Krakenar.Infrastructure/"]
COPY ["src/Krakenar.Infrastructure/packages.lock.json", "src/Krakenar.Infrastructure/"]
COPY ["src/Krakenar.EntityFrameworkCore/Krakenar.EntityFrameworkCore.csproj", "src/Krakenar.EntityFrameworkCore/"]
COPY ["src/Krakenar.EntityFrameworkCore/packages.lock.json", "src/Krakenar.EntityFrameworkCore/"]
COPY ["src/Krakenar.EntityFrameworkCore.PostgreSQL/Krakenar.EntityFrameworkCore.PostgreSQL.csproj", "src/Krakenar.EntityFrameworkCore.PostgreSQL/"]
COPY ["src/Krakenar.EntityFrameworkCore.PostgreSQL/packages.lock.json", "src/Krakenar.EntityFrameworkCore.PostgreSQL/"]
COPY ["src/Krakenar.OpenTelemetry/Krakenar.OpenTelemetry.csproj", "src/Krakenar.OpenTelemetry/"]
COPY ["src/Krakenar.OpenTelemetry/packages.lock.json", "src/Krakenar.OpenTelemetry/"]
COPY ["src/Krakenar.Web/Krakenar.Web.csproj", "src/Krakenar.Web/"]
COPY ["src/Krakenar.Web/packages.lock.json", "src/Krakenar.Web/"]
COPY ["src/Krakenar.Host/Krakenar.Host.csproj", "src/Krakenar.Host/"]
COPY ["src/Krakenar.Host/packages.lock.json", "src/Krakenar.Host/"]
RUN dotnet restore "./src/Krakenar.Host/Krakenar.Host.csproj" --locked-mode
COPY . .
WORKDIR "/src/src/Krakenar.Host"
RUN dotnet build "./Krakenar.Host.csproj" -c $BUILD_CONFIGURATION -o /app/build -p:ContinuousIntegrationBuild=$CONTINUOUS_INTEGRATION_BUILD

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG CONTINUOUS_INTEGRATION_BUILD=true
RUN dotnet publish "./Krakenar.Host.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false -p:ContinuousIntegrationBuild=$CONTINUOUS_INTEGRATION_BUILD

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Krakenar.Host.dll"]
