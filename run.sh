#!/usr/bin/env bash
# Starts Campus Library on http://localhost:5080 (needs the .NET 8 SDK or newer: https://dotnet.microsoft.com/download)
cd "$(dirname "$0")"
dotnet run --project src/CampusLibrary --launch-profile CampusLibrary
