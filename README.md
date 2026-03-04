
# Integration Workflow Automation Agent

A **LangGraph-based AI agent** that generates **compilable and testable C# integration code** for external sources.

The agent reads curated knowledge (implementation guidelines, XML examples, reference implementations) and produces source-specific integration components inside an existing .NET solution.

Instead of manually implementing the same architectural pattern for every source, the agent reproduces the implementation workflow automatically.

The generated code:

- follows predefined architectural conventions
- compiles with `dotnet build`
- runs unit tests with `dotnet test`

In the experiment that motivated this project, a feature that normally requires **2–3 weeks of manual development** could be reproduced after **a few days of preparing curated knowledge and tests**, followed by **a 30–40 minute agent run**.

> This repository demonstrates the **architecture and automation approach**. The proprietary production codebase used during development is not included.

---

# What problem this solves

In many integration-heavy systems, external source integrations follow a **stable architectural pattern**:

- request converters
- response converters
- orchestration flows
- test cases
- configuration wiring

Even when the external API differs slightly, the **structure of the implementation stays largely the same**.

This project explores whether that repeatable structure can be **captured as knowledge and executed by an AI agent**.

Instead of generating arbitrary code, the agent:

1. Reads curated implementation knowledge
2. Follows a structured multi-step workflow
3. Writes code into an existing solution
4. Compiles and runs tests
5. Iteratively fixes errors until the build succeeds

---

# How the agent works

The automation pipeline is intentionally staged.

## 1. Skeleton generation

Create the required file and class structure so the solution compiles.

## 2. Bottom-up implementation

Implement components starting from low-level converters and building up to orchestration flows.

## 3. Self-correcting build loop

The agent:

- builds the solution
- runs tests
- applies minimal fixes
- repeats until tests pass

## 4. Refactoring

Once tests are green, the agent improves readability without changing behaviour.

---

# Architecture

The agent is implemented using **LangGraph** and structured as a multi-step pipeline.

Example high-level flow:

Skeleton generation  
↓  
Response converter  
↓  
Parameter converter  
↓  
Integration flow  
↓  
Tests + fixes  
↓  
Refactor  

The repository also includes generated graph diagrams describing the pipeline.

---

# Example workflow

1. Prepare curated knowledge

- implementation guidelines
- XML request/response examples
- reference implementations
- prepared unit tests

2. Run the agent

The agent:

- reads knowledge
- writes source implementation
- compiles the project
- runs tests
- fixes issues automatically

Typical agent runtime:

~30–40 minutes

---

# Repository structure

```
Agent.py                      # LangGraph pipeline
console-app.py                # interactive console runner

step_*_subgraph.py            # pipeline nodes

tools.py                      # file/build/test tools
helpers.py                    # helper utilities

knowledge/
  optimization_flow.md        # implementation guidelines
  implementation_examples/    # reference implementations
  sources/                    # source examples

docs/
  documentation.md            # full project documentation
  *.png                       # pipeline diagrams
```

---

# Setup

Python:

```
python -m venv .venv
.\.venv\Scripts\activate
pip install -r requirements.txt
```

.NET SDK is required because the agent compiles the generated code.

```
dotnet build
dotnet test
```

More detailed configuration instructions are available in:

```
docs/documentation.md
```

---

# Example use

1. Prepare source knowledge

Place the prepared/curated source knowledge under:

```
knowledge\sources\<sourceName>\
```

Notes:
- The agent resolves this folder as `knowledge/sources/{source_name.lower()}`.
  So if you run with `--source-name Provider3`, the folder must be `knowledge/sources/provider3/`.
- At minimum you typically want `knowledge/sources/<sourceName>/specifics.yaml`, plus any `examples/` and `test/` assets your flow expects.

2. Run the console application

```
python console-app.py --source-name <sourceName> --solution "C:\Path\To\Your\DotNetSolutionFolder"
```

Example prompt:

```
Generate
```

The agent will generate the implementation and attempt to build and test it.

---

# Limitations

This project focuses on **automating the implementation stage**.

Preparing curated knowledge (XML examples, source specifics, reference implementations) still requires manual work.

Exploring automation of that preparation stage is a possible future direction.

---

# Full documentation

Detailed architecture, pipeline explanation, and configuration instructions are available in:

```
docs/documentation.md
```

---

# Technologies used

- Python
- LangGraph
- OpenAI models
- .NET build and test tooling
- MCP type exploration

---

# Project origin

This project was developed as part of the **Turing College AI Engineering Capstone**.

It explores how AI agents can automate structured implementation workflows in real-world software systems.
