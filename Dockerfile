FROM --platform=$BUILDPLATFORM node:22-alpine AS client
WORKDIR /src
RUN corepack enable
COPY client/package.json client/pnpm-lock.yaml client/pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY client/ ./
RUN pnpm run build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS server
ARG TARGETARCH
WORKDIR /src
COPY server/Directory.Build.props ./
COPY server/Damechat.Core/Damechat.Core.csproj Damechat.Core/
COPY server/Damechat.Server/Damechat.Server.csproj Damechat.Server/
RUN dotnet restore Damechat.Server -a $TARGETARCH
COPY server/ ./
# Before publishing, which compresses it.
COPY --from=client /src/dist/damechat/browser Damechat.Server/wwwroot
RUN dotnet publish Damechat.Server -c Release -a $TARGETARCH -o /app --no-restore -p:UseAppHost=false

# Not Alpine: the image codecs need glibc.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled
# Mounted data folders usually belong to root.
USER root
WORKDIR /app
COPY --from=server /app ./
ENV ASPNETCORE_HTTP_PORTS=8080 DatabasePath=/data/damechat.db
VOLUME /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "Damechat.Server.dll"]
