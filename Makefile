DB ?= dne.db

.PHONY: all build db import run

## download db + build + import + run
all: db import run

## download DNE data into $(DB) via edne-correios-loader
db:
	uvx edne-correios-loader load --database-url sqlite:///$(DB)

## dotnet build (Release)
build:
	dotnet build --configuration Release

## populate the Lucene index from $(DB)
import: build
	@if [ ! -f "$(DB)" ]; then \
		echo "ERROR: database not found: $(DB)  (run 'make db' first)"; exit 1; \
	fi
	dotnet run --configuration Release --no-build -- import $(DB)

## start the API (index must already exist)
run:
	dotnet run --configuration Release --no-build
