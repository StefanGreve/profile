SOLUTION = PowerPrompt.slnx
POWERPROMPT_PROJECT = ./src/PowerPrompt
COMPONENTS = powerprompt powertools
PWSH = pwsh -NoProfile -NonInteractive -File
ANALYZER = PSScriptAnalyzer

# A 32-bit make sees x86 and finds the host architecture in PROCESSOR_ARCHITEW6432.
ifeq ($(OS),Windows_NT)
PLATFORM = win
ifneq ($(filter ARM64,$(PROCESSOR_ARCHITECTURE) $(PROCESSOR_ARCHITEW6432)),)
ARCHITECTURE = arm64
else
ARCHITECTURE = x64
endif
else
UNAME_S = $(shell uname -s)
UNAME_M = $(shell uname -m)

ifeq ($(UNAME_S),Darwin)
PLATFORM = osx
else ifeq ($(UNAME_S),Linux)
PLATFORM = linux
else
PLATFORM = win
endif

ifneq ($(filter $(UNAME_M),arm64 aarch64),)
ARCHITECTURE = arm64
else
ARCHITECTURE = x64
endif
endif

# Without SHELL, make on Windows runs recipes with any sh.exe on PATH, such as Git's.
ifeq ($(PLATFORM),win)
SHELL := cmd.exe
endif

# Native AOT cannot cross-compile between operating systems, so the host decides the runtime.
RID ?= $(PLATFORM)-$(ARCHITECTURE)

# The words after a command pick the components, as in `make test powertools`. None, or all, picks both.
SELECTED = $(or $(filter $(COMPONENTS),$(MAKECMDGOALS)),$(COMPONENTS))

# The PowerTools version that build and test write into the manifest.
version ?= 0.0.0

# Higher than any release, so PowerShell loads the local build until `make clean` removes it.
POWERTOOLS_DEV_VERSION = 9999.0.0

# Both PowerPrompt packages must carry the same version, so it is fixed once per run, and only when needed. Without
# quotes, because make 3.81 on Windows runs no quoted $(shell) command under -n.
ifneq ($(filter install install-powerprompt,$(MAKECMDGOALS)),)
POWERPROMPT_DEV_VERSION := 0.0.0-dev.$(shell pwsh -NoProfile -Command Get-Date -AsUTC -Format yyyyMMddHHmmss)
endif

# Comma-separated test categories of PowerPrompt to run, such as integration,regression; all when unset.
COMMA := ,
CATEGORY_SEPARATOR := )|(Category=
TEST_FILTER = $(if $(categories),--treenode-filter "/*/*/*/*[(Category=$(subst $(COMMA),$(CATEGORY_SEPARATOR),$(categories)))]")

.DEFAULT_GOAL := help

help:
	echo Usage: make COMMAND [powerprompt or powertools]
	echo   setup     restores the tools and packages, installs the git hooks and enables signing
	echo   build     builds PowerPrompt, or the PowerTools manifest as version=$(version)
	echo   test      builds, then runs the tests, PowerPrompt filtered by categories=a,b
	echo   install   installs the local build: PowerPrompt as a global tool, PowerTools as $(POWERTOOLS_DEV_VERSION)
	echo   uninstall removes the global PowerPrompt tool and the local PowerTools install
	echo   lint      verifies the C# formatting and fails on PSScriptAnalyzer warnings in PowerTools
	echo   clean     removes the build output and the local PowerTools install

setup:
	: local tools, and the git hooks one of them installs
	dotnet tool restore
	dotnet tool run husky install

	: restore project packages
	dotnet restore $(SOLUTION)

	: the analyzer behind make lint
	pwsh -NoProfile -Command "if (!(Get-Module -ListAvailable $(ANALYZER))) { Install-Module $(ANALYZER) -Force }"

	: enforced git settings
	git config --local commit.gpgsign true
	git config --local tag.gpgsign true
	git config --local fetch.prune true

build: $(addprefix build-,$(SELECTED))

test: $(addprefix test-,$(SELECTED))

install: $(addprefix install-,$(SELECTED))

uninstall: $(addprefix uninstall-,$(SELECTED))

build-powerprompt:
	dotnet build $(SOLUTION) --configuration Release

build-powertools:
	$(PWSH) scripts/build.ps1 -Version $(version)

test-powerprompt: build-powerprompt
	dotnet test --solution $(SOLUTION) --configuration Release --no-build $(TEST_FILTER)

test-powertools: build-powertools
	$(PWSH) scripts/test.ps1 -Version $(version)

install-powerprompt:
	: the pointer package and the one for RID
	dotnet pack $(POWERPROMPT_PROJECT) --configuration Release -p:Version=$(POWERPROMPT_DEV_VERSION)
	dotnet pack $(POWERPROMPT_PROJECT) --configuration Release --runtime $(RID) -p:Version=$(POWERPROMPT_DEV_VERSION)

	: the nuget.config of this repository resolves PowerPrompt from artifacts/nupkg
	dotnet tool uninstall --global PowerPrompt >$(if $(filter win,$(PLATFORM)),nul,/dev/null) 2>&1 || exit 0
	dotnet tool install --global PowerPrompt --version $(POWERPROMPT_DEV_VERSION)

install-powertools:
	$(PWSH) scripts/build.ps1 -Version $(POWERTOOLS_DEV_VERSION) -Install

uninstall-powerprompt:
	dotnet tool uninstall --global PowerPrompt || exit 0

uninstall-powertools:
	$(PWSH) scripts/build.ps1 -Version $(POWERTOOLS_DEV_VERSION) -Uninstall

lint:
	dotnet format $(SOLUTION) --verify-no-changes
	pwsh -NoProfile -Command Invoke-ScriptAnalyzer -Path src/PowerTools -Recurse -Severity Warning -EnableExit

clean: uninstall-powertools
	dotnet clean $(SOLUTION)
	dotnet clean $(SOLUTION) --configuration Release

$(COMPONENTS) all:
	:

.PHONY: help setup build test install uninstall lint clean $(COMPONENTS) all
.PHONY: $(foreach Command,build test install uninstall,$(addprefix $(Command)-,$(COMPONENTS)))

$(V).SILENT:
