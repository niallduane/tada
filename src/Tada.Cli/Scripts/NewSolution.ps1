dotnet new install xunit.v3.templates;

dotnet new editorconfig;
dotnet new gitignore;
dotnet new gitattributes;
dotnet new nugetconfig;
dotnet new tool-manifest;

dotnet new globaljson --roll-forward feature;

dotnet tool install dotnet-ef;
dotnet tool install dotnet-format;
dotnet tool install dotnet-outdated-tool;
dotnet tool install husky;
dotnet tool install Tada;

dotnet new sln -n "$SOLUTION_NAME";

$SCRIPTS

dotnet new tada-sln -n $SOLUTION_NAME -o ./;

dotnet restore;