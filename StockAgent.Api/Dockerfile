FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY ["StockAgent.Api/StockAgent.Api.csproj", "StockAgent.Api/"]
COPY ["StockAgent.Core/StockAgent.Core.csproj", "StockAgent.Core/"]
RUN dotnet restore "StockAgent.Api/StockAgent.Api.csproj"

# Copy the remaining source code
COPY . .
WORKDIR "/src/StockAgent.Api"

# Build and publish the application
RUN dotnet publish "StockAgent.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final stage/image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
COPY --from=build /app/publish .

# Expose port 8080 (Cloud Run default)
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false
EXPOSE 8080

ENTRYPOINT ["dotnet", "StockAgent.Api.dll"]
