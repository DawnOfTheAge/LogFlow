#!/bin/bash
dotnet publish src/LogFlow.Server -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -o dist/linux-x64
