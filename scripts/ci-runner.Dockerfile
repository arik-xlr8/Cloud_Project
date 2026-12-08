# Disposable trusted cloud runner. No host credentials, workspace or Docker socket mounts.
FROM ghcr.io/actions/actions-runner@sha256:6d0b2d80d80f143f77dcb676e50920100bbb547e39e883454d57f45ab8c31300
USER root
RUN apt-get update && apt-get install -y --no-install-recommends python3-venv unzip zip jq libicu74 && rm -rf /var/lib/apt/lists/*
RUN python3 -m venv /opt/azure-cli && /opt/azure-cli/bin/pip install --no-cache-dir azure-cli==2.93.0 && ln -s /opt/azure-cli/bin/az /usr/local/bin/az
RUN curl --fail --location --silent --show-error https://awscli.amazonaws.com/awscli-exe-linux-x86_64-2.43.3.zip -o /tmp/aws.zip && unzip -q /tmp/aws.zip -d /tmp/aws-install && /tmp/aws-install/aws/install && rm -rf /tmp/aws.zip /tmp/aws-install
USER runner
ENV DOTNET_INSTALL_DIR=/home/runner/.dotnet
WORKDIR /home/runner
