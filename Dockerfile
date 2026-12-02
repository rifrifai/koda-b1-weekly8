FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/KodaEWallet.Api/KodaEWallet.Api.csproj", "src/KodaEWallet.Api/"]
COPY ["src/KodaEWallet.Application/KodaEWallet.Application.csproj", "src/KodaEWallet.Application/"]
COPY ["src/KodaEWallet.Domain/KodaEWallet.Domain.csproj", "src/KodaEWallet.Domain/"]
COPY ["src/KodaEWallet.Infrastructure/KodaEWallet.Infrastructure.csproj", "src/KodaEWallet.Infrastructure/"]

RUN dotnet restore "src/KodaEWallet.Api/KodaEWallet.Api.csproj"

COPY src/ ./src/

# Sesuaikan path .csproj di bawah jika berada di dalam folder src/
RUN dotnet publish "src/KodaEWallet.Api/KodaEWallet.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080

# menjalankan aplikasi sebagai non-root user
USER $APP_UID

# container akan menentukan dan menjalankan
ENTRYPOINT ["dotnet", "KodaEWallet.Api.dll"]