FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY StudyPulse.slnx ./
COPY src/StudyPulse.Domain/StudyPulse.Domain.csproj src/StudyPulse.Domain/
COPY src/StudyPulse.Application/StudyPulse.Application.csproj src/StudyPulse.Application/
COPY src/StudyPulse.Infrastructure/StudyPulse.Infrastructure.csproj src/StudyPulse.Infrastructure/
COPY src/StudyPulse.Api/StudyPulse.Api.csproj src/StudyPulse.Api/

RUN dotnet restore src/StudyPulse.Api/StudyPulse.Api.csproj

COPY src/ src/
RUN dotnet publish src/StudyPulse.Api/StudyPulse.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StudyPulse.Api.dll"]
