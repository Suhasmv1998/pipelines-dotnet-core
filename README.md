[![Build Status](https://dev.azure.com/suhasmv-practice/learn-az-devops/_apis/build/status%2FSuhasmv1998.pipelines-dotnet-core?branchName=master)](https://dev.azure.com/suhasmv-practice/learn-az-devops/_build/latest?definitionId=1&branchName=master)

# Sample ASP.NET Core application for Azure Pipelines docs

For information on how to set up a pipeline for this repository, see [Create your first pipeline](https://docs.microsoft.com/azure/devops/pipelines/get-started-yaml?view=azure-devops).
For more information on building .NET Core applications, see [.NET Core](https://docs.microsoft.com/azure/devops/pipelines/languages/dotnet-core?view=azure-devops).

## Running and publishing the app

With the .NET 10 SDK installed, run `dotnet run` and open `/` at the URL
printed in the console. The home page displays "Welcome to Suhas's app".

For Azure App Service, select **Code**, **Linux**, and **.NET 10 (LTS)**.
Publish a framework-dependent build that uses the App Service runtime:

```powershell
dotnet publish .\pipelines-dotnet-core.csproj -c Release --no-self-contained -p:UseAppHost=false
```

Deploy the contents of `bin/Release/net10.0/publish/` with the application
DLL at the package root. No container is required.

## Running tests

Run:

```powershell
dotnet test .\tests\pipelines-dotnet-core.Tests\pipelines-dotnet-core.Tests.csproj --configuration Release --collect:"XPlat Code Coverage"
```

The xUnit tests cover the Home controller's views and error request-ID handling.
Coverlet writes `coverage.cobertura.xml` under the test project's `TestResults`
directory. Azure Pipelines publishes the test results and coverage report in the
run's **Tests** and **Code Coverage** tabs. Failed tests or a missing coverage
report fail the pipeline.

# Contributing

This project welcomes contributions and suggestions.  Most contributions require you to agree to a
Contributor License Agreement (CLA) declaring that you have the right to, and actually do, grant us
the rights to use your contribution. For details, visit https://cla.microsoft.com.

When you submit a pull request, a CLA-bot will automatically determine whether you need to provide
a CLA and decorate the PR appropriately (e.g., label, comment). Simply follow the instructions
provided by the bot. You will only need to do this once across all repos using our CLA.

This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/).
For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or
contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments.

# Legal Notices

Microsoft and any contributors grant you a license to the Microsoft documentation and other content
in this repository under the [Creative Commons Attribution 4.0 International Public License](https://creativecommons.org/licenses/by/4.0/legalcode),
see the [LICENSE](LICENSE) file, and grant you a license to any code in the repository under the [MIT License](https://opensource.org/licenses/MIT), see the
[LICENSE-CODE](LICENSE-CODE) file.

Microsoft, Windows, Microsoft Azure and/or other Microsoft products and services referenced in the documentation
may be either trademarks or registered trademarks of Microsoft in the United States and/or other countries.
The licenses for this project do not grant you rights to use any Microsoft names, logos, or trademarks.
Microsoft's general trademark guidelines can be found at http://go.microsoft.com/fwlink/?LinkID=254653.

Privacy information can be found at https://privacy.microsoft.com/en-us/

Microsoft and any contributors reserve all others rights, whether under their respective copyrights, patents,
or trademarks, whether by implication, estoppel or otherwise.
