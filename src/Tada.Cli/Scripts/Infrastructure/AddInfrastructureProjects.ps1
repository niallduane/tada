dotnet new install xunit.v3.templates;
dotnet new classlib -n "$SOLUTION_NAME.Infrastructure.$INFRA_NAME" -o "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME";
dotnet new xunit3 -n "$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests" -o "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests";

dotnet add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.csproj" package Microsoft.Extensions.DependencyInjection.Abstractions;
dotnet add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.csproj" package Microsoft.Extensions.Configuration.Abstractions;

dotnet add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests.csproj" reference "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.csproj";
dotnet add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests.csproj" package Bogus;
dotnet add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests.csproj" package Moq;

dotnet add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj" reference "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.csproj";
dotnet add "./src/4.Presentation/$SOLUTION_NAME.Presentation.Api/$SOLUTION_NAME.Presentation.Api.csproj" reference "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.csproj";

dotnet sln add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.csproj";
dotnet sln add "./src/2.Infrastructure/$INFRA_NAME/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests/$SOLUTION_NAME.Infrastructure.$INFRA_NAME.Tests.csproj";

dotnet new tada-infra -n "$INFRA_NAME" --nameSpace "$SOLUTION_NAME";
