[![Build Status](https://dev.azure.com/suhasmv-practice/learn-az-devops/_apis/build/status%2FSuhasmv1998.pipelines-dotnet-core?branchName=master)](https://dev.azure.com/suhasmv-practice/learn-az-devops/_build/latest?definitionId=1&branchName=master)

# Azure DevOps Pipelines: visual revision guide

**This repo in one sentence:** GitHub stores the code; Azure Pipelines tests
and packages a .NET 10 app; Azure App Service runs the deployed ZIP.
The source of truth is [azure-pipelines.yml](azure-pipelines.yml).

## The whole pipeline at a glance

[![Azure Pipelines revision map: PR and push triggers, stages, jobs, ordered tasks, deployment decision, ZIP artifact, variables, authentication, and optional environments.](docs/azure-pipelines-overview.svg)](docs/azure-pipelines-overview.svg)

Click the image to enlarge it. Nested boxes show **stage -> job -> steps**;
arrows show flow; the diamond is a deployment decision. Dashed boxes describe
optional extensions, **not features already configured**.

## 1. The vocabulary, mapped to this YAML

**Azure DevOps (ADO)** is the platform: Boards tracks work, Repos hosts Git,
Pipelines automates CI/CD, Test Plans manages testing, and Artifacts hosts
package feeds. Here the source is **GitHub**, not Azure Repos; only Pipelines
is needed for this workflow.

| Concept | Meaning | In this repo |
| --- | --- | --- |
| CI: continuous integration | Automatically build and test changes to catch integration failures. | `BuildAndTest`: tests, coverage, and a deployable ZIP. |
| CD: delivery / deployment | Delivery keeps a release ready, possibly awaiting approval; deployment releases it automatically. | Successful `master` runs proceed to `Deploy`; YAML adds no approval. |
| Pipeline / run | The automation definition / one execution for a revision. | One YAML file, two stages per run. |
| Trigger | What starts a run; separate from permission to deploy. | `trigger: [master]`; PR behavior is explained below. |
| Stage | A major phase; stages are sequential by default. | `BuildAndTest`, then `Deploy`. |
| Job | A unit of work assigned to an agent. Independent jobs can run in parallel if capacity allows. | `UnitTests` in the first stage; `Deploy` in the second. |
| Pool / agent | The selected machine group / machine executing a job. | `vmImage: ubuntu-latest`; each hosted job gets a fresh machine, not the App Service host. |
| Step / task / script | A step is one ordered operation: a reusable task or a command script. | This YAML uses tasks. `UseDotNet@2` installs the SDK; `@2` is the task's major version, not the .NET version. |
| Inputs / display name | Task parameters / the label displayed in run logs. | `version: '10.0.x'` is an input; `Install .NET 10 SDK` is a display name. |
| Dependency / condition | What must finish first / whether work may run. | `dependsOn: BuildAndTest` plus the success-and-branch guard below. |
| Pipeline artifact | Saved output passed between jobs or stages. | `drop` contains the ZIP; it is not an Azure Artifacts package feed. |

YAML uses **indentation for nesting** and `-` for list items. For example,
this excerpt shows a task inside a job inside a stage:

```yaml
stages:
- stage: BuildAndTest
  jobs:
  - job: UnitTests
    steps:
    - task: UseDotNet@2
      displayName: 'Install .NET 10 SDK'
      inputs:
        packageType: 'sdk'
        version: '10.0.x'
```

## 2. Follow a change: PR -> merge -> deployment

1. **Create or update a pull request (PR).** Validation builds and tests the
   proposed change. GitHub PR runs use a merge ref such as
   `refs/pull/123/merge`, so they do **not** pass this pipeline's deployment guard.
2. **Review and merge into `master`.** The merge is a push to `master`, starting
   a **new run**. Passing validation does not merge the PR; configure a required
   GitHub status check if passing CI must be a condition of merging.
3. **Build once, deploy the ZIP from that run.** After `BuildAndTest` succeeds,
   `Deploy` downloads `drop` and sends it to App Service without rebuilding.

There is **no explicit `pr:` block** in this YAML. For GitHub, the default is
validation for PRs targeting any branch, unless pipeline settings override it.
An optional `pr: [master]` would restrict PR validation to that **target**
branch; it is not currently configured. Azure Repos Git instead uses build
validation branch policies.

The actual deployment guard is:

```yaml
dependsOn: BuildAndTest
condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/master'))
```

`and` requires both checks; `eq` compares the full branch ref. A custom
condition replaces the default success check, so `succeeded()` is explicit.

| Run | Build / test / package | Deploy |
| --- | --- | --- |
| GitHub PR validation | Yes | Skipped: PR ref is not `master`. |
| Push or manual run on `master` | Yes | Yes, if the build stage succeeds and resource checks permit it. |
| Manual run on another branch or tag | Yes | Skipped: branch guard fails. |
| Failed tests or missing coverage report | Stage fails | Skipped: success guard fails. |

## 3. What each job actually does

Steps execute **top to bottom**; normally a failure prevents subsequent steps.
The coverage step explicitly runs on success or failure, but not cancellation.

| Stage / job | Task, in execution order | Purpose |
| --- | --- | --- |
| `BuildAndTest` / `UnitTests` | 1. `UseDotNet@2` | Install the .NET 10 SDK on the build agent. |
| | 2. `DotNetCoreCLI@2`: restore | Download dependencies for the test project and its referenced app. |
| | 3. `DotNetCoreCLI@2`: test | Build in Release, reuse restore (`--no-restore`), run xUnit and Coverlet, publish test results. |
| | 4. `PublishCodeCoverageResults@2` | Publish `coverage.cobertura.xml` from the agent's temp directory, even after test failure (`succeededOrFailed()`). |
| | 5. `DotNetCoreCLI@2`: publish | Prepare the app and ZIP it (`zipAfterPublish: true`). This is packaging, **not deployment**. |
| | 6. `PublishPipelineArtifact@1` | Upload the staging directory as the current run's `drop` artifact. |
| `Deploy` / `Deploy` | 1. `DownloadPipelineArtifact@2` | Download `drop` from the **current run**, not an arbitrary earlier build. |
| | 2. `AzureWebApp@1` | Deploy `$(Pipeline.Workspace)/drop/*.zip` to the Linux web app. |

**Tests, coverage, and artifacts are different outputs.** Tests report
pass/fail; coverage reports exercised code; the artifact contains runnable app
files. `failIfCoverageEmpty: true` requires a coverage report, **not a minimum
coverage percentage**. Neither passing tests nor deployment success proves the
live site is healthy; this YAML has no automated HTTP smoke test.

### Variables and the artifact hand-off

`$(Name)` expands an Azure Pipelines variable before a task runs. These are
built-in locations on the **current agent**, not shared storage:

| Variable / path | Used for |
| --- | --- |
| `$(Build.SourcesDirectory)` | Checked-out source; checkout is implicit in these regular jobs. |
| `$(Agent.TempDirectory)` | Temporary test output; coverage lookup is `*/coverage.cobertura.xml` underneath it. |
| `$(Build.ArtifactStagingDirectory)` | Published app files ready to upload. |
| `$(Pipeline.Workspace)/drop` | Downloaded artifact on the deployment agent. |

**Separate agents do not share disks.** Uploading and downloading the pipeline
artifact transfers the ZIP; `dependsOn` only orders work. `drop` is a chosen
artifact name that must match at upload and download. The deployment path must
match the download folder and contain the expected ZIP.

## 4. How Azure App Service is connected

| YAML input to `AzureWebApp@1` | Actual value | Meaning |
| --- | --- | --- |
| `azureSubscription` | `AzureAppServiceConnection2` | Azure DevOps **service connection name**, not a subscription ID. Supplies the identity used to authenticate to Azure. |
| `appType` | `webAppLinux` | Deploy to a Linux App Service. |
| `appName` | `az-devops-suhasmv` | The existing Azure web app to update. |
| `package` | `$(Pipeline.Workspace)/drop/*.zip` | The downloaded deployment package. |

For setup: connect this GitHub repo under **Pipelines > New pipeline** and
select the existing [YAML file](azure-pipelines.yml); ensure hosted-agent
capacity is available. Create the Azure web app with **Code / Linux / .NET 10
(LTS)**. Under **Project settings > Service connections**, create or verify the
named Azure Resource Manager connection, preferably with workload identity
federation. Grant its identity the required Azure deployment permissions and
authorize this pipeline to use it. YAML deploys to the app; it does not provision
these resources or store their credentials.

## 5. Environments and release controls: what is NOT configured

An **Azure DevOps environment** is a logical deployment target such as `dev`,
`test`, or `prod`, with deployment history and access controls. It is **not**
an agent, service connection, App Service runtime, or application setting.
This YAML uses a regular `job: Deploy`, **not** a `deployment:` job, and has
**no `environment:` binding**.

| Optional extension | How it fits |
| --- | --- |
| Dev -> Test -> Prod | Add deployment stages/jobs targeting named environments; promote the **same ZIP** rather than rebuilding for each target. |
| Approvals and checks | Configure on environments or other protected resources in ADO, outside YAML. A stage name such as `Prod` alone adds no approval. |
| Deployment strategy | A deployment job can use `runOnce`; rolling and canary need supported targets. App Service blue-green typically uses deployment slots and a swap. None is configured here. |
| Shared configuration / secrets | Variable groups share settings; secret variables or Key Vault hold secrets. Do not commit credentials. |
| Rollback | Retain and explicitly redeploy a known-good artifact. This pipeline only downloads its current run's artifact; it has no rollback automation. |

## 6. Check a run and revise

- **Run summary:** inspect stage/job/task logs, **Tests**, **Code Coverage**, and
  the `drop` artifact. Failed CI must prevent deployment.
- **Skipped deployment:** compare `Build.SourceBranch` and the build result;
  skipping a PR deployment is expected.
- **Missing ZIP / authorization failure:** check artifact names and paths, or
  the service connection's name, pipeline authorization, and Azure permissions.
- **After deployment:** browse the App Service, check HTTP 200 and the expected
  page for that commit. If startup fails, check **Log stream**, the .NET runtime,
  and that the app DLL is at the ZIP root. This verification is currently manual.

For a local check, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
and run from the repo root:

```powershell
dotnet run
# Stop with Ctrl+C, then run tests:
dotnet test .\tests\pipelines-dotnet-core.Tests\pipelines-dotnet-core.Tests.csproj --configuration Release --collect:"XPlat Code Coverage"
```

**Revision shortcut:** event -> run -> stage -> job -> steps; build -> test ->
ZIP -> artifact -> deployment guard -> download -> authenticated App Service
deployment. Environment approvals are an optional extra, not implicit.

### Further reading

[ADO overview](https://learn.microsoft.com/en-us/azure/devops/user-guide/what-is-azure-devops?view=azure-devops) |
[Azure Pipelines](https://learn.microsoft.com/en-us/azure/devops/pipelines/get-started/what-is-azure-pipelines?view=azure-devops) |
[PR triggers](https://learn.microsoft.com/en-us/azure/devops/pipelines/yaml-schema/pr?view=azure-pipelines) |
[Tasks](https://learn.microsoft.com/en-us/azure/devops/pipelines/tasks/reference/) |
[Variables](https://learn.microsoft.com/en-us/azure/devops/pipelines/build/variables?view=azure-devops) |
[Environments](https://learn.microsoft.com/en-us/azure/devops/pipelines/process/environments?view=azure-devops)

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
