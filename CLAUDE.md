# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Fantasy Critic (fantasycritic.games) — fantasy football, but for video games. Players draft upcoming games and score based on OpenCritic review scores. ASP.NET Core (.NET 10) backend + Vue 3 SPA, backed by MySQL.

Detailed conventions live in `.cursor/rules/*.mdc` and `.cursor/skills/` — they apply here too. This file summarizes the essentials.

## Environment

Development happens on Windows; the shell is PowerShell, not bash. Use PowerShell syntax for interactive commands (`$env:FOO = "bar"`, `;` not `&&`, `.\script.ps1`). Cross-platform `.sh` scripts are fine as committed source files.

## Commands

```powershell
# Start MySQL (port 3307) + run DbUp migrations + seed game data — safe to re-run anytime
docker compose -f infrastructure/docker-compose-mysql.yaml up

# Run the web app (https://localhost:44477); starts the Vite client automatically in dev
dotnet run --project src/FantasyCritic.Web/FantasyCritic.Web.csproj

# Build everything
dotnet build src/FantasyCritic.slnx

# Unit tests (no DB required). FantasyCritic.Test covers Lib and references only it
# and FakeRepo; each other project's tests are in FantasyCritic.<Project>Tests (HostingTests,
# WebTests, WorkerTests, DiscordBotTests, RdsSnapshotManagerTests). ConfigurationTests binds and
# validates every host's shipped appsettings, so it references every host.
dotnet test src/FantasyCritic.Test/FantasyCritic.Test.csproj
dotnet test src/FantasyCritic.ConfigurationTests/FantasyCritic.ConfigurationTests.csproj

# Single test / fixture
dotnet test src/FantasyCritic.Test/FantasyCritic.Test.csproj --filter "FullyQualifiedName~EligibilityTests"

# Integration tests (Docker MySQL must be up; use -c Release if the dev web server is
# running, since the dev server holds Debug DLL locks)
dotnet test src/FantasyCritic.IntegrationTests/FantasyCritic.IntegrationTests.csproj -c Release

# UI tests (Playwright on the installed Chrome; Docker MySQL must be up). Regenerates the API clients
# and builds the client app for production first; failures leave traces in src/FantasyCritic.UiTests/TestResults/ui
scripts/Run-UiTests.ps1
scripts/Run-UiTests.ps1 -Filter "FullyQualifiedName~HarnessTests" -Headed -SkipClientBuild

# Screenshot every page and modal from the client at a base commit (HEAD by default) and from the working tree,
# and report what changed, with an axe scan; results in src/FantasyCritic.UiTests/TestResults/screenshots
scripts/Compare-Screenshots.ps1
scripts/Compare-Screenshots.ps1 -Base HEAD~1 -Filter "FullyQualifiedName~league" -SkipClientBuild

# Regenerate NSwag API clients — required after ANY API surface change, before integration tests
dotnet build src/FantasyCritic.Web/FantasyCritic.Web.csproj
scripts/Regenerate-ApiClient.ps1

# Container images. Build from the REPOSITORY ROOT — the web image runs NSwag during the
# build and the tool manifest lives in .config/, above src/.
docker build -f src/FantasyCritic.Web/Dockerfile -t fantasycritic-web .

# Full local stack (MySQL + migrator + seed + web); add --profile bot for the Discord bot
docker compose -f infrastructure/docker-compose-complete.yaml up

# Format everything (C# editorconfig + NUnit analyzer + client app Prettier/ESLint)
scripts/Format.ps1          # apply
scripts/Format.ps1 -Check   # verify only (CI-style)
```

Client app (`src/FantasyCritic.VueClientApp`): `npm install` first; `npm test` runs the Vitest unit tests in `tests/` (`npm run test:watch` to watch; they need the regenerated TypeScript client); `npm run type-check` runs vue-tsc over the `.ts` files and `<script lang="ts">` components (CI runs it too); `npm run lint` / `npm run format` for JS-only passes; `npm run client` runs the SPA standalone against the production API, and `npm run preview` serves the last `npm run build` the same way. Stop the Vite dev server before `npm ci`, which can't replace the `esbuild.exe` it holds open.

## Signing in locally

To act as a user locally, visit `/dev/sign-in-as?userId=<guid>&returnUrl=<local path>` on the web app. It signs in as that user with no password. Use it instead of typing a password into the login page. The route exists only when all four of these hold:

- the environment is Development;
- the database server is `localhost`, `127.0.0.1` or `::1`;
- the request comes from this machine;
- `AllowSignInAs` is `1` in `tbl_meta_systemwidesettings`. Only LocalDatabaseTool and the snapshot manager's local import and clean set it; production and beta leave it `0`.

So it works under `dotnet run`, not in the `docker-compose-complete` stack. Otherwise the request gets a 404, and the web log says why.

- **Seeded database:** the local admin is `00000000-0000-0000-0000-000000000000` and has every role.
- **Snapshot (`fantasycritic-fromsnapshot`):** find a user ID with a query, for example a league's `LeagueManager`. The cleaner marks every non-beta user deleted, and deleted users can still be signed in as. A snapshot taken before production had the `AllowSignInAs` migration has no such column, so sign-in-as is off for it.
- **Which database Web uses:** check Web's user secrets, which may point at the snapshot rather than the seeded database.
- **Integration tests:** they keep using real login. `ApiSession.SignInAsAsync` is there for new tests that don't care how the user signed in.

See `docs/dev-sign-in-as-plan.md`.

## Architecture

### Solution layering (where code belongs)

| Project | Role |
|---|---|
| **FantasyCritic.Lib** | Domain model (`Domain/`), business services (`Services/`), repository *interfaces* (`Interfaces/`), scheduled task logic (`Scheduling/`), Discord bot logic (`Discord/`). Domain stays pure: no DB column names, no JSON attribute coupling. |
| **FantasyCritic.MySQL** | Dapper repositories (`*Repo`) implementing Lib interfaces. Row types under `Entities/` end in `Entity`. |
| **FantasyCritic.Web** | API controllers (`Controllers/API/`), Web-owned `ViewModel`/`Request`/`Response` models, SignalR `UpdateHub` (live draft updates), and hosts the Vue SPA. Uses System.Text.Json + NodaTime serialization; shared `JsonSerializerOptions` come from `FantasyCriticJsonOptions` in Lib. |
| **FantasyCritic.Lib/SharedSerialization** | The *deliberate* home for Entity/ViewModel shapes shared across projects. Not legacy — but only for types that genuinely cross project boundaries. |
| **FantasyCritic.Hosting** | The DI registrations, configuration chain (appsettings → user secrets → Secrets Manager → env vars) and Serilog setup shared by every host. `AddFantasyCriticRepositories` is where a new repository gets registered and `AddFantasyCriticCore` where a new domain service does — put them there, not in one host's startup, or the hosts drift. References Lib + MySQL + AWS. |
| **FantasyCritic.DiscordBot** | The Discord *command* gateway, its own process and container. The web app keeps `DiscordPushService` (notifications out) on the same bot token. Exactly one container may run the command bot. |
| **FantasyCritic.Worker** | The job system, its own process and container: the `Scheduler` that queues cron jobs and the `Worker` that runs and cancels them. Job types, handlers and the registry live in `Lib/Jobs`. It is a web application only to answer `GET /health`, as the Discord bot is. Setting `WorkerShouldPullNewJobs` off (in `tbl_meta_systemwidesettings`) stops it pulling without stopping the container. |
| **FantasyCritic.CommandLine** | One-off commands for scripts that need the database, shipped as its own image and run by `deploy.sh` via `docker compose run --rm -T command-line <command>`. A command's answer is the only thing on stdout (logs go to stderr) and it exits 0 or 1. A new ops command belongs here, not as an arguments mode on another host. |
| **FantasyCritic.FakeRepo** | In-memory repository doubles for unit tests. |
| **FantasyCritic.IntegrationTestSupport** | The web application factory and test helpers (`ApiSession`, `LeagueFixtureBuilder`, `LeagueScenario`, `MockedLivePlayer`) shared by IntegrationTests and UiTests. |
| **FantasyCritic.UiTests** | Playwright browser tests. Each fixture runs Web on a real Kestrel port serving the client app's production build (`dist/`); a page exception, console error or API 5xx fails the test. Locate elements by role, label, text or existing static ids, never Bootstrap classes, so the same tests run across the Vue 3 migration. Plan: `docs/ui-automation-suite-plan.md`. |
| **FantasyCritic.DatabaseUpdater** | DbUp migrations. Schema changes happen **only** here: new scripts in `Scripts/Sequential/` with the next dated filename. Never hand-edit the DB. Every code migration needs a `Sequential/` prerequisites script sorted just before it that creates the procs/views it uses — see `.cursor/rules/fantasy-critic-architecture.mdc`. |
| **FantasyCritic.ApiClient** | NSwag-generated C# client (gitignored output) used by integration tests. |

Satellite console tools: LocalDatabaseTool (seeds dev DB from prod data), RdsSnapshotManager (import prod snapshots), MasterGameUpdater, BetaSync, DBUtility, TestDataScrubber. Supporting libs: AWS (Secrets Manager/S3), Postmark + EmailTemplates (email), OpenCritic/Patreon/GG clients inside Lib.

### Configuration

Each host binds its configuration into its own options type (`WebOptions`, `WorkerOptions`, `DiscordBotOptions`, `CommandLineOptions`, `DatabaseUpdaterOptions`), made of section records from `Lib/Configuration`, and validates it at startup: a missing key stops the host with a message naming it. Nothing reads configuration by string key; the `Add*` registration methods take sections. Keys are PascalCase with initialisms as words (`Aws`, `ApiKey`, `CampaignId`), and each value lives at one path.

A new key goes in three places: its section record, with the environment it is required from (`MissingConfiguration` treats the `"secret"` placeholder as missing from then on); the `appsettings.json` of every host that reads it, since each file lists every key its host reads; and, if it is a secret, the Secrets Manager blob for beta and production. `HostOptionsTests` binds each host's shipped appsettings in every environment, so it shows what a new key requires. See `docs/typed-configuration-plan.md` for the design.

### Typed API contract (NSwag)

Integration tests and the Vue client both consume clients generated from the OpenAPI spec. The whole point is compile-time breakage on contract changes — never use raw URLs, anonymous objects, or hand-rolled request types in tests. If a generated client method returns `Task` instead of `Task<T>`, add `[ProducesResponseType<T>(StatusCodes.Status200OK)]` to the controller action rather than accepting an untyped method. See `.cursor/rules/integration-tests.mdc` for the full test conventions (fixtures, `LeagueFixtureBuilder`, `NewUser()`, etc.).

### Frontend

Vue 3 (Options API with `<script lang="ts">`; stateful helpers as composables called from `setup()`) + Vite + Bootstrap 5/bootstrap-vue-next + Pinia + vue-router + vee-validate + Luxon. Generated TS client at `src/FantasyCritic.VueClientApp/src/api/generated/` with hand-written singletons in `src/FantasyCritic.VueClientApp/src/api/clients.ts`.

Use the Composition API (`<script setup lang="ts">`) only when it does something the Options API truly can't, such as a generic component. `components/generic/multiselect.vue` is the example: its `generic="T"` lets each caller keep its own object type.

Components are filed by where they're used. `components/generic/` holds the ones that know nothing about Fantasy Critic, and `components/shared/` the Fantasy Critic ones used by more than one page group. Each page group (`league/`, `leagueSettings/`, `conference/`, `royale/`, `home/`, ...) has its own folder, with its modals in that folder's `modals/`. Only the app shell (`topNavBar`, `footerModule`, `toastHost`) sits at the top level. When the pages that use a component change, move the component to match. See `docs/client-components-folders-plan.md`.

Routing is file-based (vue-router 5's plugin): each file in `src/pages/` is a route, named in kebab-case after its URL (`league-history.vue`). A page declares its route with `definePage({ name, path, alias, meta, props })` at the top level of its `<script lang="ts">`. Only a page with params sets `path`. `definePage` can use imports but nothing declared in the same script, and its props function types its argument as `RouteLocationNormalized<'routeName'>`. Keep the page's `export default defineComponent(...)` even when it's empty, or the production build fails. The plugin writes the committed `typed-router.d.ts`, which types every `{ name, params }` location. See step 5 of `docs/client-refresh-plan.md`.

## Site text is written by a human

The About page's AI use policy promises that the site's prose and copy are written by a human. So Claude never writes words the site shows to users, visible or not: headings, labels, buttons, table headings, alt text, `aria-label`s, visually hidden text, error and fallback messages (including a `makeRequest` fallback and server messages users see), toasts. Approval of Claude's wording doesn't change that. Three exceptions, which Claude may write: a label that only names what the page already names (the field's visible heading, a column the table already shows, the plain noun for the values a control holds, such as "Year" or "Quarter"), in the site's Title Case; a `makeRequest` fallback message in the form "Something went wrong when ..." ("Something went wrong when fetching your leagues."); and the screen-reader name of a control with no visible words, such as an icon-only button or a dialog with no title, made from words the page already shows (the collapsed sidebar button's "Show Sidebar", after the expanded one's visible "Hide Sidebar"). Buttons, link text, action phrases, alt text and anything with a verb in it are never labels of the first kind; a button with visible words keeps Steve's words. When in doubt, use the marker. List every label and name Claude wrote in the reply, as with the markers. Anywhere else new words are needed, put the marker `STEVEWRITES` in their place, keeping any interpolated value beside it, and list each place in the reply. Fixing obvious typos is fine, and so is reusing or combining words already on the site. Tests locate such elements by role, id or context, not by the marker. Commit messages, code comments, plans and docs are not site text.

## C# conventions

- **No `Async` suffix** on app/repo/service methods (`GetLeague`, not `GetLeagueAsync`).
- **`Result` / `Result<T>`** (CSharpFunctionalExtensions) or domain result types for expected failures — don't throw for control flow. No `out`/`ref` params.
- **Read-only collection surfaces**: `IReadOnlyList<T>` / `IReadOnlyDictionary<,>` on public APIs; build with `List<T>` locally, copy `IEnumerable<T>` ctor params once via `.ToList()`.
- **NodaTime** (`Instant`, `LocalDate`) for all time in domain and persistence — not `DateTime`.
- String-backed domain enums extend `TypeSafeEnum<T>` (`Lib/Enums`), not bare `enum` or raw strings.
- `class` for entities with identity/behavior; `record` for immutable bundles and calculation results.
- No static mutable state.
- **TreatWarningsAsErrors** is on across the main projects — the solution currently builds with zero warnings; keep it that way.

## Plans

Implementation plans are committed to `docs/` as `<topic>-plan.md` (commit the plan file before and after edits so revisions are diffable in history). `.cursor/plans/` is Cursor's.

For multi-step work, write the plan as numbered steps and work through them one at a time: build and test the step, commit it alone, then stop for review before starting the next.
