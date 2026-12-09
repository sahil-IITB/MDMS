FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY MDMS.Worker/MDMS.Worker.csproj MDMS.Worker/
COPY MDMS.Infrastructure/MDMS.Infrastructure.csproj MDMS.Infrastructure/
COPY MDMS.Application/MDMS.Application.csproj MDMS.Application/
COPY MDMS.Domain/MDMS.Domain.csproj MDMS.Domain/
RUN dotnet restore MDMS.Worker/MDMS.Worker.csproj
COPY MDMS.Worker/ MDMS.Worker/
COPY MDMS.Infrastructure/ MDMS.Infrastructure/
COPY MDMS.Application/ MDMS.Application/
COPY MDMS.Domain/ MDMS.Domain/
RUN dotnet publish MDMS.Worker/MDMS.Worker.csproj --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "MDMS.Worker.dll"]
