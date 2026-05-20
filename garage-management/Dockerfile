FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/GarageManagement.API/GarageManagement.API.csproj", "src/GarageManagement.API/"]
COPY ["src/GarageManagement.Application/GarageManagement.Application.csproj", "src/GarageManagement.Application/"]
COPY ["src/GarageManagement.Domain/GarageManagement.Domain.csproj", "src/GarageManagement.Domain/"]
COPY ["src/GarageManagement.Infrastructure/GarageManagement.Infrastructure.csproj", "src/GarageManagement.Infrastructure/"]
RUN dotnet restore "src/GarageManagement.API/GarageManagement.API.csproj"
COPY . .
WORKDIR "/src/src/GarageManagement.API"
RUN dotnet build "GarageManagement.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "GarageManagement.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GarageManagement.API.dll"]
