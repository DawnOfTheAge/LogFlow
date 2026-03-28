#!/bin/bash
dotnet publish src/LogFlow.Server -c Release -r win-x64 --self-contained false \
  -p:PublishSingleFile=true -o dist/win-x64
