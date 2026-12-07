FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MDMS.API/MDMS.API.csproj MDMS.API/
COPY MDMS.Application/MDMS.Application.csproj MDMS.Application/
COPY MDMS.Domain/MDMS.Domain.csproj MDMS.Domain/
COPY MDMS.Infrastructure/MDMS.Infrastructure.csproj MDMS.Infrastructure/
RUN dotnet restore MDMS.API/MDMS.API.csproj

COPY MDMS.API/ MDMS.API/
COPY MDMS.Application/ MDMS.Application/
COPY MDMS.Domain/ MDMS.Domain/
COPY MDMS.Infrastructure/ MDMS.Infrastructure/
RUN dotnet publish MDMS.API/MDMS.API.csproj --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "MDMS.API.dll"]
