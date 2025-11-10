# ============================
# Stage 1: Build and Publish
# ============================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy the project file and restore dependencies
COPY ./MonetizationGateway.Api.csproj ./
RUN dotnet restore "MonetizationGateway.Api.csproj"

# Copy all remaining source files
COPY . .

# Clean Windows build leftovers
RUN rm -rf bin obj

# ? Run publish (with restore included to ensure assets file is generated)
RUN dotnet publish "MonetizationGateway.Api.csproj" -c Release -o /app/publish


# ============================
# Stage 2: Runtime
# ============================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "MonetizationGateway.Api.dll"]
