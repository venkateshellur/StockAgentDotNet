FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY ["StockAgent.UI/StockAgent.UI.csproj", "StockAgent.UI/"]
COPY ["StockAgent.Core/StockAgent.Core.csproj", "StockAgent.Core/"]
# If there are any local project references, they need to be copied. Since GenerativeUI is referenced via NuGet, we just need a nuget config or default nuget feed. 
# Wait, VenEl.DynamicAgents packages are pulled from nuget.org!
RUN dotnet restore "StockAgent.UI/StockAgent.UI.csproj"

# Copy the remaining source code
COPY . .
WORKDIR "/src/StockAgent.UI"

# Build and publish the application
RUN dotnet publish "StockAgent.UI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final stage/image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
COPY --from=build /app/publish .

# Expose port 8080 (Cloud Run default)
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false
EXPOSE 8080

ENTRYPOINT ["dotnet", "StockAgent.UI.dll"]
