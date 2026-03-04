# Capstone – Optimization Flow Codegen Agent

This repository contains a **Python + LangGraph agent** that helps generate and maintain **C# “booking/offer optimization” flows** for airline/source integrations (e.g., LOT).

The agent reads a curated knowledge base (YAML/Markdown + example implementations), uses tools to read/write files in an existing C# solution, compiles/tests it with `dotnet`, and can use an MCP server to inspect .NET types.

> The goal is to iterate toward a working source integration (request converters, flows, response converters, and related test files) while following strict internal conventions.

With the right preparations in place (knowledge + examples + test assets), a single source integration for booking optimization that previously took ~2–3 weeks can typically be bootstrapped in ~1 week using this staged automation pipeline.

At this point, the largest time investment is still the **preparation work** (collecting representative XMLs, documenting source specifics, and curating reference implementations). That preparation is necessary in both the manual and automated approaches. There are ideas to automate parts of that preparation as well, but that is out of scope for this capstone project.

---

## Background and motivation

In the system this project comes from, I was building a feature called **booking optimization**.

At a high level, when an end-user is about to book a flight, the system **splits the booking into passenger groups** and tries to find **better fares**. There is core shared functionality in the platform, but for each airline integration (called a **Source** in the codebase) a separate implementation is needed.

Most airline integrations follow the **IATA NDC** contract, but:

- There are multiple versions in the market.
- Even airlines implementing the “same version” can differ significantly, because the NDC contract is relatively loose.

To make development repeatable, I created an implementation guideline that splits the feature into well-defined pieces that implement well-defined responsibilities, and then wires them together. That guideline is captured in `knowledge/optimization_flow.md`.

For the capstone project, the idea was to **automate the source implementation process**. It’s not pure copy/paste due to contract differences, but by providing XML examples plus reference implementations for other airlines, the agent can “learn the pattern” and generate the implementation for a new airline.

---

## How the automation works

The process is intentionally staged:

1. **Skeleton first**
  - Generate boilerplate classes and files so everything compiles.
  - No real business logic yet.

2. **Implement bottom-up**
  - Start from the lowest-level conversions and build upward into flows.
  - Several steps are split into multiple nodes to reduce token pressure and keep context focused.

Typical multi-node pattern for “complex” steps:

- **Prerequisite check (optional)** – validate required conventions/contracts exist; if not, **interrupt** and ask the user to fix the solution, then resume.
- **Initial implementation node** – read examples + knowledge + discover types (MCP) and write code.
- **Copy tests node** – copy prepared test files from `knowledge/sources/<source>/test/...`.
- **Fix node** – compile + run tests and apply minimal fixes until green.
- **Refactor node** – once tests are green, refactor for readability without changing behavior.

In this repository:

- `step_1_skeleton_subgraph.py` is skeleton generation.
- `step_2_all_offers_response_converter_subgraph.py` follows the multi-node pattern.
- `step_3_all_offers_parameter_converter_subgraph.py` is intentionally simple (single node).
- `step_4_all_offers_flow_subgraph.py` follows the multi-node pattern.
- `step_5_itinerary_offer_container_converter_subgraph.py` follows the multi-node pattern.

### Interrupt/resume (prerequisite gates)

Some steps implement a prerequisite gate because the generated code assumes certain contracts/conventions already exist in the target C# solution.

- `step_2_all_offers_response_converter_subgraph.py` checks prerequisites for `AllOffersForOptimizationFlowResponseConverter` before starting generation.
- `step_6_offer_details_flow_subgraph.py` checks prerequisites for `OfferDetailsForOptimizationFlow` before creating tests and implementing the flow.

In both cases:

- The first node checks prerequisites (via `read_file`).
- If prerequisites are missing, the graph **interrupts**, explains what’s missing, and asks the user to implement the conventions manually.
- After the user fixes the solution, the run can be **resumed** and the graph continues.

### Self-correcting behavior

Across nodes, the agent is prompted to:

- Build the source project (`compile_source_project`).
- Build the unit test project (`compile_source_project`).
- Run unit tests (`run_project_tests`).
- If build/tests fail, iteratively apply minimal fixes and try again.

### Tools used in nodes

- `write_file` – persist changes into the target C# solution
- `read_file` – inspect current solution files
- `copy_file` – copy prepared test assets
- `compile_source_project` – `dotnet build`
- `run_project_tests` – `dotnet test` + TRX parsing
- `read_knowledge` – access source knowledge, examples, and templates under `knowledge/`
- MCP type exploration – discover request/response shapes and avoid `dynamic`

---

## What’s in here

### Key entrypoints

- `console-app.py`
  - A simple interactive console loop.
  - Creates an `Agent` and calls `agent.run()` / `agent.resume()`.
  - Loads configuration from environment variables / `.env`, with optional Streamlit secrets fallback (see **Configuration**).

- `Agent.py`
  - Builds the LangGraph pipeline.
  - The file defines a full end-to-end graph (Skeleton → … → OfferDetails) and writes diagram PNGs.

### Pipeline steps (subgraphs)

Each `step_*.py` defines a LangGraph subgraph with a “prompt + tools” pattern.

- `step_1_skeleton_subgraph.py` – Creates/updates the initial skeleton using the canonical skeleton spec in `knowledge/optimization_flow.md`.
- `step_2_all_offers_response_converter_subgraph.py` – Implements the response converter mapping for AllOffers.
- `step_3_all_offers_parameter_converter_subgraph.py` – Converts domain params to API client parameters.
- `step_4_all_offers_flow_subgraph.py` – Implements the AllOffers flow and (optionally) copies in unit tests and fixes them.
- `step_5_itinerary_offer_container_converter_subgraph.py` – Generates/updates the itinerary offer container converter.
- `step_6_offer_details_flow_subgraph.py` – Generates/updates OfferDetails flow.

### Tools used by the agent

- `tools.py`
  - `read_file(path)` / `write_file(path, content)` for safe file IO.
  - `copy_file(source_path, destination_path)` for copying prepared tests/assets.
  - `compile_source_project(project_path)` runs `dotnet build`.
  - `run_project_tests(project_path)` runs `dotnet test` and extracts failed tests from a TRX report.

### Knowledge base

- `knowledge/general.yaml` – General cross-source guidance and conventions.
- `knowledge/optimization_flow.md` – The skeleton “single source of truth” (conventions + skeleton requirements).
- `knowledge/sources/<source>/specifics.yaml` – Source-specific rules and required types.
- `knowledge/implementation_examples/…` – Example C# implementations and matching XML request/response samples.
- `knowledge/sources/<source>/examples/…` – Source-specific example XML and YAML.
- `knowledge/sources/<source>/test/…` – Prepared unit test files to copy into the source’s test project.

---

## Diagrams

When the graph/subgraphs are built, the code calls `helpers.draw_graph(...)` to emit Mermaid-rendered PNGs.

Pre-generated images live in `docs/`:

- `main_graph.png`
- `skeleton_graph.png`
- `all_offers_flow_graph.png`
- `all_offers_response_converter_graph.png`
- `all_offers_parameter_converter_graph.png`
- `itinerary_offer_container_converter_graph.png`
- `offer_details_flow_graph.png`

### Main graph

![Main graph](main_graph.png)

### Skeleton

![Skeleton graph](skeleton_graph.png)

### All offers (response converter)

![All offers response converter graph](all_offers_response_converter_graph.png)

### All offers (flow)

![All offers flow graph](all_offers_flow_graph.png)

### All offers (parameter converter)

![All offers parameter converter graph](all_offers_parameter_converter_graph.png)

### Itinerary offer container converter

![Itinerary offer container converter graph](itinerary_offer_container_converter_graph.png)

### Offer details flow

![Offer details flow graph](offer_details_flow_graph.png)

---

## Requirements

### Python

- Python 3.10+ recommended
- Packages in `requirements.txt`:
  - `langgraph`, `langchain_openai`, `langchain-mcp-adapters`
  - `python-dotenv`, `streamlit`, `colorama`
  - `mysql-connector-python` (present; not currently referenced by the Python code paths shown in this repo)

### .NET

- .NET SDK installed and available on `PATH` (`dotnet build` / `dotnet test` are invoked).

### DotNet Metadata MCP server (optional but expected)

The agent integrates with a .NET “type explorer” MCP server to discover request/response shapes.

- Client wiring: `dotnet_types_explorer_mcp.py`
- Current configuration uses a **hard-coded** executable path:

```text
C:\DotNetMetadataMcpServer\DotNetMetadataMcpServer\bin\Release\net9.0\DotNetMetadataMcpServer.exe
```

If your environment differs, update that path accordingly.

---

## Setup (Windows / PowerShell)

1. Create and activate a virtual environment

```powershell
python -m venv .venv
.\.venv\Scripts\Activate.ps1
```

2. Install dependencies

```powershell
pip install -r requirements.txt
```

3. Configure secrets / environment variables (see next section)

---

## Configuration

### Required runtime settings

`console-app.py` loads settings in this order:

1. Environment variables (including values loaded from a local `.env` file)
2. Streamlit secrets (`.streamlit/secrets.toml`) as a fallback (optional)

At minimum, the console runner requires:
- `OPENAI_API_KEY`
- `SOLUTION_PATH` (or pass `--solution`)

#### Streamlit secrets (recommended)

Create `.streamlit/secrets.toml` in the repo root:

```toml
OPENAI_API_KEY = "..."

# LangSmith (optional, but referenced by console-app.py)
LANGSMITH_TRACING = "true"
LANGSMITH_ENDPOINT = "https://api.smith.langchain.com"
LANGSMITH_API_KEY = "..."
LANGSMITH_PROJECT = "capstone"

# Database (present in secrets; may be used by downstream code or future steps)
DB_NAME = "..."
COMMON_MASTER_DB_NAME = "..."
DB_HOST = "..."
DB_USER = "..."
DB_PASS = "..."
DB_PORT = 3306

# Absolute path to the target C# solution folder
# Example: "C:\\Repos\\MrOrange\\SourceSolution"
SOLUTION_PATH = "..."
```

Notes:
- Keep secrets out of source control.
- LangSmith and DB settings are optional; if you don’t use them you can omit them.

### Agent configuration

The agent is configured via `common_types.Config`:

- `source_name`: source name (e.g., `Provider3`)
- `with_youth_optimization`: toggles additional conventions/requirements (if supported)
- `solution_folder_path`: absolute path to the folder containing:
  - `Copilot.Sources.<SourceName>`
  - `Copilot.Sources.<SourceName>.UnitTest`

---

## Running

### Console mode

Run:

```powershell
python .\console-app.py --source-name Provider3 --solution "C:\Repos\MrOrange\SourceSolution"
```

You’ll see a prompt:

- Type your request (e.g., “Implement AllOffersForOptimizationFlow for Provider3 based on examples.”)
- If the agent interrupts for clarification, reply and it will resume.
- Type `exit` to quit.

### What the agent does to your C# solution

Depending on the step and prompt:

- Reads specs/examples from `knowledge/…`
- Writes C# files into your target solution folder under the required namespaces/folders
- Builds the C# project (`dotnet build`)
- Optionally copies unit test assets and runs tests (`dotnet test`)

---

## How to extend for a new source

1. Add source-specific knowledge
- Create/update `knowledge/sources/<source>/specifics.yaml`
- Add example XML requests/responses under `knowledge/sources/<source>/examples/`
- Add (or copy/adapt) test assets under `knowledge/sources/<source>/test/`

2. Add source implementation examples (recommended)
- Place sample C# converters/flows under `knowledge/implementation_examples/<source>/`

3. Run the agent with `source_name` set to that source
- Run `console-app.py` with `--source-name <SourceName>` (or set `SOURCE_NAME`)

---

## Troubleshooting

### `dotnet` build/test fails
- Confirm .NET SDK is installed: `dotnet --info`
- Confirm `SOLUTION_PATH` points to the folder that contains the expected C# projects.

### MCP type discovery doesn’t work
- Verify the MCP server executable path in `dotnet_types_explorer_mcp.py` exists on your machine.
- Ensure the MCP server is built for the target runtime (current path indicates `net9.0`).

### “Cannot call get_tools synchronously from a running event loop.”
`get_dotnet_types_explorer_tools_sync()` is designed for synchronous use. If you invoke it from an environment with an active event loop (some notebook/async contexts), it will raise.

Use the normal console run (`python console-app.py`) or refactor to an async-compatible pattern.

### Missing secrets / KeyError from `st.secrets[...]`
`console-app.py` no longer requires all Streamlit secrets.

If you see an error about a missing required setting, define it as an environment variable / `.env` value, or add it to `.streamlit/secrets.toml`.

---

## Repo structure (high level)

```text
capstone/
  Agent.py
  console-app.py
  common_types.py
  helpers.py
  tools.py
  dotnet_types_explorer_mcp.py
  step_1_...py
  ...
  knowledge/
    general.yaml
    optimization_flow.md
    sources/
    implementation_examples/
  docs/
    *.png
    documentation.md
```

---

## Notes on models

The agent uses `ChatOpenAI` configured with the model name `gpt-5.2` (see `Agent.py`).
