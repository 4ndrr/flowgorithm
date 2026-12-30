#!/bin/bash
export DOTNET_CLI_HOME="$PWD/localdot" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet "$@"
