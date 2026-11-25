FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Chikado.sln ./
COPY src/Chikado.Domain/Chikado.Domain.csproj src/Chikado.Domain/
COPY src/Chikado.Application/Chikado.Application.csproj src/Chikado.Application/
COPY src/Chikado.Infrastructure/Chikado.Infrastructure.csproj src/Chikado.Infrastructure/
COPY src/Chikado.Api/Chikado.Api.csproj src/Chikado.Api/
COPY tests/Chikado.UnitTests/Chikado.UnitTests.csproj tests/Chikado.UnitTests/
COPY tests/Chikado.IntegrationTests/Chikado.IntegrationTests.csproj tests/Chikado.IntegrationTests/

RUN dotnet restore

COPY . .
RUN dotnet publish src/Chikado.Api/Chikado.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/uploads
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Chikado.Api.dll"]
