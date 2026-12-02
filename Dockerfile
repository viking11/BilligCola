# syntax=docker/dockerfile:1

# Build and test on the build machine's own architecture, then publish for the target one.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src

COPY BilligCola.slnx ./
COPY src/BilligCola/BilligCola.csproj src/BilligCola/
COPY tests/BilligCola.Tests/BilligCola.Tests.csproj tests/BilligCola.Tests/
RUN dotnet restore BilligCola.slnx

COPY . .
RUN dotnet test BilligCola.slnx -c Release --no-restore
RUN dotnet publish src/BilligCola/BilligCola.csproj -c Release -a $TARGETARCH --no-self-contained -o /app

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .

ENV DOTNET_ENVIRONMENT=Production \
    TZ=Europe/Copenhagen

USER $APP_UID
ENTRYPOINT ["dotnet", "BilligCola.dll"]
