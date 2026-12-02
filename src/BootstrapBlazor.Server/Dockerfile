# syntax=docker/dockerfile:1
#Depending on the operating system of the host machines(s) that will build or run the containers, the image specified in the FROM statement may need to be changed.
#For more information, please see https://aka.ms/containercompat

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 8080

RUN apt-get update && apt-get install -y wget
RUN wget https://dl.google.com/linux/direct/google-chrome-stable_current_amd64.deb
RUN apt install -y ./google-chrome-stable_current_amd64.deb
RUN rm ./google-chrome-stable_current_amd64.deb
RUN apt install -y fonts-wqy-microhei

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
# Keep the repository below / so the LLMs generator can resolve parent directories.
WORKDIR /repo
COPY . .
# The documentation generator also analyzes the sibling extensions repository.
ADD https://github.com/BootstrapBlazor/BootstrapBlazor.Extensions.git#8b459306358699f40e338dc0b07ccded51ce83aa /BootstrapBlazor.Extensions

WORKDIR /repo/src/BootstrapBlazor.Server
FROM build AS publish
RUN dotnet tool restore && dotnet bb-mediamtx --download
RUN dotnet build
RUN dotnet publish -c Release -o /repo/publish \
    && test -x /repo/publish/mediamtx-tools/linux-*/mediamtx \
    && test -s /repo/publish/mediamtx-tools/linux-*/LICENSE.MediaMTX

FROM base AS final
ENV LANG=zh_CN.utf8
WORKDIR /app
COPY --from=publish /repo/publish .
ENTRYPOINT ["dotnet", "BootstrapBlazor.Server.dll"]
