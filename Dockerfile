# ShipmentERP API – multi-stage build (context: repository root, so the central Directory.*.props are included).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY src/ShipmentERP.Domain/ShipmentERP.Domain.csproj src/ShipmentERP.Domain/
COPY src/ShipmentERP.Application/ShipmentERP.Application.csproj src/ShipmentERP.Application/
COPY src/ShipmentERP.Infrastructure/ShipmentERP.Infrastructure.csproj src/ShipmentERP.Infrastructure/
COPY src/ShipmentERP.API/ShipmentERP.API.csproj src/ShipmentERP.API/
RUN dotnet restore src/ShipmentERP.API/ShipmentERP.API.csproj
COPY src/ src/
RUN dotnet publish src/ShipmentERP.API/ShipmentERP.API.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ShipmentERP.API.dll"]
