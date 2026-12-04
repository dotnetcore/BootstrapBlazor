#! /bin/bash

cd ~/BootstrapBlazor
git pull

curl https://www.blazor.zone/api/dispatch?token=BootstrapBlazor-Publish
dotnet clean src/BootstrapBlazor
rm src/BootstrapBlazor/bin -rf
rm src/BootstrapBlazor/obj -rf

dotnet clean src/BootstrapBlazor.Server
rm src/BootstrapBlazor.Server/bin -rf
rm src/BootstrapBlazor.Server/obj -rf

curl https://www.blazor.zone/api/dispatch?token=BootstrapBlazor-Reboot
dotnet publish src/BootstrapBlazor.Server -c Release

systemctl stop ba.blazor
\cp -fr ~/BootstrapBlazor/src/BootstrapBlazor.Server/bin/Release/net11.0/publish/* /usr/local/ba/blazor
systemctl start ba.blazor
systemctl status ba.blazor -l --no-pager
