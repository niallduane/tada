# Import personal justfile if it exists
import? 'justfile.my'

justfile_path := justfile_directory()

current_dir := invocation_directory()

# Default recipe to list all available commands
default:
    @just --list

[group('build')]
build:
    dotnet build

[group('build')]
pack:
    dotnet pack

[group('local-build')]
set-local-source:
    -dotnet nuget remove source "tada_project"
    dotnet nuget add source --name "tada_project" "{{ current_dir }}/output"

[group('build')]
uninstall:
    dotnet tool uninstall Tada --global
    dotnet new uninstall Tada.TemplatePack

[group('build')]
install:
    dotnet tool install Tada --global
    dotnet new install Tada.TemplatePack --force

[group('build')]
clean:
    sh ./lib/clean.sh

[group('local-build')]
publish-locally:
    -@just uninstall
    -@just set-local-source
    -@just pack
    @just install

[group('local-build')]
build-examples:
    @just clean
    @just publish-locally
    cd ./examples/example3 && sh ./postgres-solution.sh

