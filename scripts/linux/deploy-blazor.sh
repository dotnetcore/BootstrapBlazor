#! /bin/bash

cd ~/BootstrapBlazor
git pull

curl https://www.blazor.zone/api/dispatch?token=BootstrapBlazor-Publish

curl https://www.blazor.zone/api/dispatch?token=BootstrapBlazor-Reboot
dotnet clean src/BootstrapBlazor.Server -c Release
dotnet publish src/BootstrapBlazor.Server -c Release

systemctl stop ba.blazor
\cp -fr ~/BootstrapBlazor/src/BootstrapBlazor.Server/bin/Release/net11.0/publish/* /usr/local/ba/blazor
systemctl start ba.blazor
systemctl status ba.blazor -l --no-pager
