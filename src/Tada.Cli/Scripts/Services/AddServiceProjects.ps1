dotnet new classlib -n "$SOLUTION_NAME.Services" -o "./src/3.Services/$SOLUTION_NAME.Services";
dotnet new xunit3 -n "$SOLUTION_NAME.Services.Tests" -o "./src/3.Services/$SOLUTION_NAME.Services.Tests" -f net10.0;

dotnet add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj" reference "./src/1.Domain/$SOLUTION_NAME.Domain.Core/$SOLUTION_NAME.Domain.Core.csproj";
dotnet add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj" reference "./src/1.Domain/$SOLUTION_NAME.Domain.Services/$SOLUTION_NAME.Domain.Services.csproj";
dotnet add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj" reference "./src/2.Infrastructure/Database/$SOLUTION_NAME.Infrastructure.Database/$SOLUTION_NAME.Infrastructure.Database.csproj";
dotnet add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj" reference "./src/2.Infrastructure/Database/$SOLUTION_NAME.Infrastructure.Database.Repositories/$SOLUTION_NAME.Infrastructure.Database.Repositories.csproj";

dotnet add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj" package FluentValidation;

dotnet add "./src/3.Services/$SOLUTION_NAME.Services.Tests/$SOLUTION_NAME.Services.Tests.csproj" reference "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj";
dotnet add "./src/3.Services/$SOLUTION_NAME.Services.Tests/$SOLUTION_NAME.Services.Tests.csproj" reference "./src/2.Infrastructure/Database/$SOLUTION_NAME.Infrastructure.Database.Tests/$SOLUTION_NAME.Infrastructure.Database.Tests.csproj";
dotnet add "./src/3.Services/$SOLUTION_NAME.Services.Tests/$SOLUTION_NAME.Services.Tests.csproj" package xunit.v3.mtp-v2;
dotnet add "./src/3.Services/$SOLUTION_NAME.Services.Tests/$SOLUTION_NAME.Services.Tests.csproj" package Moq;
dotnet add "./src/3.Services/$SOLUTION_NAME.Services.Tests/$SOLUTION_NAME.Services.Tests.csproj" package Bogus;

dotnet sln add "./src/3.Services/$SOLUTION_NAME.Services/$SOLUTION_NAME.Services.csproj";
dotnet sln add "./src/3.Services/$SOLUTION_NAME.Services.Tests/$SOLUTION_NAME.Services.Tests.csproj";