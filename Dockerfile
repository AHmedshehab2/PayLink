
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files
COPY src/PayLink.Domain/PayLink.Domain.csproj src/PayLink.Domain/
COPY src/PayLink.Application/PayLink.Application.csproj src/PayLink.Application/
COPY src/PayLink.Infrastructure/PayLink.Infrastructure.csproj src/PayLink.Infrastructure/
COPY src/PayLink.API/PayLink.csproj src/PayLink.API/

# Restore dependencies
RUN dotnet restore src/PayLink.API/PayLink.csproj

# Copy the remaining source code
COPY . .

# Publish API
RUN dotnet publish src/PayLink.API/PayLink.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "PayLink.dll"]
