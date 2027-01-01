FROM mcr.microsoft.com/devcontainers/base:2-noble

SHELL ["/bin/bash", "-o", "pipefail", "-c"]

# clang links the Native AOT binary, make runs the Makefile, and neovim edits the copied profile.config.json.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends clang make neovim \
    && rm -rf /var/lib/apt/lists/*

# Copied alone, so that this layer rebuilds exactly when the SDK pin moves.
COPY global.json /tmp/global.json

RUN curl -fsSL https://dot.net/v1/dotnet-install.sh \
    | bash /dev/stdin --jsonfile /tmp/global.json --install-dir /usr/share/dotnet --no-path \
    && ln -s /usr/share/dotnet/dotnet /usr/local/bin/dotnet \
    && rm /tmp/global.json

# The release archive covers x64 and Arm64 alike, and unlike the apt package it registers no Microsoft package
# repository. A build resolves the latest stable release, so only a build without cache picks up a newer one.
RUN version="$(curl -fsSLI -o /dev/null -w '%{url_effective}' https://github.com/PowerShell/PowerShell/releases/latest)" \
    && version="${version##*/v}" \
    && architecture="$(dpkg --print-architecture | sed 's/^amd64$/x64/')" \
    && mkdir -p /opt/microsoft/powershell/7 \
    && curl -fsSL "https://github.com/PowerShell/PowerShell/releases/download/v${version}/powershell-${version}-linux-${architecture}.tar.gz" \
    | tar -xz -C /opt/microsoft/powershell/7 \
    && chmod +x /opt/microsoft/powershell/7/pwsh \
    && ln -s /opt/microsoft/powershell/7/pwsh /usr/bin/pwsh

ENV DOTNET_ROOT=/usr/share/dotnet
ENV PATH="${PATH}:/home/vscode/.dotnet/tools"
