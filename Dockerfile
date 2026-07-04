FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/NovaPlatform.API/NovaPlatform.API.csproj", "NovaPlatform.API/"]
COPY ["src/NovaPlatform.Application/NovaPlatform.Application.csproj", "NovaPlatform.Application/"]
COPY ["src/NovaPlatform.Domain/NovaPlatform.Domain.csproj", "NovaPlatform.Domain/"]
COPY ["src/NovaPlatform.Infrastructure/NovaPlatform.Infrastructure.csproj", "NovaPlatform.Infrastructure/"]
COPY ["src/NovaPlatform.Shared/NovaPlatform.Shared.csproj", "NovaPlatform.Shared/"]
RUN dotnet restore "NovaPlatform.API/NovaPlatform.API.csproj"
COPY src/ src/
WORKDIR "/src/NovaPlatform.API"
RUN dotnet build "NovaPlatform.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "NovaPlatform.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:80
ENV ConnectionStrings__DefaultConnection="Host=postgres;Database=novadb;Username=nova;Password=nova123"
ENV Jwt__Key="NovaPlatform-ProdKey-2026-ChangeMe-32chars!!"
ENTRYPOINT ["dotnet", "NovaPlatform.API.dll"]
