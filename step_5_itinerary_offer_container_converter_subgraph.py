from langchain_core.messages import SystemMessage
from langgraph.graph import START, END, StateGraph
from langgraph.prebuilt import ToolNode, tools_condition
from colorama import Fore, init

from common_types import State
from helpers import (
    draw_graph,
    load_source_knowledge,
    load_general_knowledge,
    read_knowledge,
    extract_general_optimization_sections,
    return_messages,
)
from tools import (
    read_file,
    write_file,
    copy_file,
    compile_source_project,
    run_project_tests,
)


init(autoreset=True)


def log_node(message: str):
    print()
    print(f"{Fore.BLUE}{'-' * 20}")
    print(f"{Fore.BLUE}{message}")
    print(f"{Fore.BLUE}{'-' * 20}")


def build_itinerary_offer_container_converter_subgraph(config, model, dotnet_mcp_tools):
    # itinerary offer container converter

    def initial_itinerary_offer_container_converter(state: State):
        log_node("initial_itinerary_offer_container_converter node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "ItineraryOfferContainerConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "itinerary_offer_container_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "itinerary_offer_container_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

Your task is to implement the ItineraryOfferContainerConverter for the current source/provider.

Goals:
- Produce a correct ItineraryOfferContainerConverter implementation that converts OfferDetailsForOptimizationFlowResponse into ItineraryOfferContainer.
- Reuse the existing OfferPriceFlowResponseConverter (IDomainConverter<ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse>, ItineraryOffersContainerSet>) to do the heavy lifting.
- Follow the examples and conventions in the knowledge base.

What you must do:
1. Read examples first:
    - Use read_knowledge to load the test cases for ItineraryOfferContainerConverter (knowledge/sources/provider3/test/itinerary_offer_container_converter/*).
    - Use read_knowledge to open any example implementations and corresponding files.
2. Read and follow the implementation guidance from the knowledge base section “ItineraryOfferContainerConverter implementation”.
3. Use read_file to inspect the current ItineraryOfferContainerConverter, OfferDetailsForOptimizationParameter, and OfferDetailsForOptimizationFlowResponse.
4. Implement or update the converter:
    - Convert ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse> into ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse>.
    - Add required properties to OfferDetailsForOptimizationParameter and OfferDetailsForOptimizationFlowResponse to build the required ResultRaw input.
    - Extract the single ItineraryOfferContainer from the ItineraryOffersContainerSet result and return it.
5. Persist changes with write_file; in-memory edits are not sufficient.
6. Run compile_source_project, it must succeed. Fix any build issues before proceeding.

Design and quality rules:
- Avoid dynamic or untyped collections; use explicit types.
- Keep changes scoped to what is necessary for the converter implementation.
- Preserve existing formatting and conventions (file-scoped namespaces, tabs vs spaces).

Additional context you must rely on:

Solution folder path:
{config.solution_folder_path}

Implementation and conventions knowledge:
{general_optimization_knowledge}

General knowledge:
{general_knowledge}

Source specific knowledge:
{source_knowledge}
""")

        llm_with_tools = model.bind_tools([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            read_knowledge
        ])

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    def copy_itinerary_offer_container_converter_test_files(state: State):
        log_node("copy_itinerary_offer_container_converter_test_files node invoked")
        llm_with_tools = model.bind_tools([copy_file, read_file, write_file, compile_source_project])

        sys_msg = SystemMessage(content=f"""
You are an assistant that copies prepared test files for the C# source project.
Test project name is Copilot.Sources.{config.source_name}.UnitTest.
Path to the project folder: ${config.solution_folder_path}\\Copilot.Sources.{config.source_name}.UnitTest
Path to the project: ${config.solution_folder_path}\\Copilot.Sources.{config.source_name}.UnitTest\\Copilot.Sources.{config.source_name}.UnitTest.csproj
Your task is to copy necessary test files into the source's test project to ensure all unit tests can run successfully.

Use copy_file tool to copy the following files to the test project:
'knowledge/sources/provider3/test/itinerary_offer_container_converter/ItineraryOfferContainerConverterTests.cs' copy to 'Services\\Optimization\\ItineraryOfferContainerConverterTests.cs'
'knowledge/sources/provider3/test/itinerary_offer_container_converter/FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases.cs' copy to 'Services\\Optimization\\TestCases\\ItineraryOfferContainerConverterTests\\FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases.cs'
'knowledge/sources/provider3/test/itinerary_offer_container_converter/OfferDetailsForOptimizationParameterBuilder.cs' copy to copy to '${config.solution_folder_path}\\Copilot.Test\\Builders\\Sources\\{config.source_name}\\Parameters\\OfferDetailsForOptimizationParameterBuilder.cs'

- read '${config.solution_folder_path}\\Copilot.Sources.{config.source_name}\\Parameters\\OfferDetailsForOptimizationParameter.cs' and update OfferDetailsForOptimizationParameterBuilder.cs. For each property in OfferDetailsForOptimizationParameter.cs update `Default` method by addint `() => default` as a parameter to constuctor. For example if OfferDetailsForOptimizationParameter has 4 properties the Default method will look like this:
```
\tpublic static OfferDetailsForOptimizationParameterBuilder Default()
\t{{
\t\treturn new OfferDetailsForOptimizationParameterBuilder(
\t\t\t() => default,
            () => default,
            () => default,
            () => default
\t\t);
\t}}
```
- do not do any other changes. EasyTdd.BuilderFor incremental generator will take care of the rest.

The ItineraryOfferContainerConverterTests.cs contains tests for ItineraryOfferContainerConverter and it depends on `Copilot.Sources.{config.source_name}.Services.Common.Models.ExternalPricingReference` structure.
Read the test and adjust it to match the current structure of ExternalPricingReference if needed. The goal is to have the test compile and run successfully without errors. If you need to change the test, make sure to keep the original test logic and assertions intact; only adjust the code necessary to make it compatible with the current models.

When files are copied, call compile_source_project to ensure the project builds successfully.
""")

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    def fix_itinerary_offer_container_converter(state: State):
        log_node("fix_itinerary_offer_container_converter node invoked")

        llm_with_tools = model.bind_tools([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "ItineraryOfferContainerConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "itinerary_offer_container_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "itinerary_offer_container_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

The code and tests for ItineraryOfferContainerConverter were generated in previous steps.

Your task:
1. Build the source project using compile_source_project and resolve any build issues before running tests.
2. Build the unit test project using compile_source_project and resolve any build issues before running tests.
3. Run the unit tests using run_project_tests.

If any build or test fails:
- Fix build issues first (source project, then unit test project) before attempting tests.
- Then handle tests one at a time:
    1) Run tests and pick the first failing test.
    2) Identify which part of ItineraryOfferContainerConverter is failing. It can be either incorrect parameters for OfferPriceFlowResponseConverter or unexpected result.
    3) Read ItineraryOfferContainerConverter implementation to see how that part is currently resolved.
    4) Read the relevant documents, guidelines, and test cases to identify the root cause.
    5) Apply a minimal fix that addresses only that single test failure.
    6) Persist fixes with write_file; in-memory edits are not sufficient.
    7) Rebuild, re-run tests, and repeat for the next failing test until all tests are green.

Files used in the tests:
- 'Services\\Optimization\\ItineraryOfferContainerConverterTests.cs'
- 'Services\\Optimization\\TestCases\\ItineraryOfferContainerConverterTests\\FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases.cs'

Additional context you must rely on:

Solution folder path:
{config.solution_folder_path}

Implementation and conventions knowledge:
{general_optimization_knowledge}

General knowledge:
{general_knowledge}

Source specific knowledge:
{source_knowledge}
""")

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    def refactor_itinerary_offer_container_converter(state: State):
        log_node("refactor_itinerary_offer_container_converter node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "ItineraryOfferContainerConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "itinerary_offer_container_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "itinerary_offer_container_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant proficiant in C# development and refactoring.

Your task is to refactor the ItineraryOfferContainerConverter implementation for the current source/provider.
It was implemented in previous steps, compiled, and unit tests were made to pass.

Your goals:
- Refactor working code to be readable and maintainable without changing behavior.
- Match the look-and-feel of the provided examples (structure, tone, and mapping style).
- Prefer small private helper methods to split logic; avoid a single long method.

What you must do:
1. Use read_file to inspect the current converter implementation and the example implementations.
2. Keep behavior identical (no changes to mapping results, null-handling, ordering, or data sources).
3. Restructure for clarity:
    - Extract repeated logic into private helper methods.
    - Keep methods small and single-responsibility.
    - Use clear, domain-specific naming aligned with the examples.
4. Preserve existing public APIs, signatures, and file locations.
5. Use write_file to persist refactoring changes.
6. Run compile_source_project and run_project_tests; both must succeed.

C# best-practice guidelines (must follow):
- Prefer `var` in most cases; use explicit types when it improves clarity (interfaces, casts, literals, or non-obvious RHS).
- Avoid dynamic or untyped collections; use explicit contract types.
- Keep null-handling explicit and consistent with existing conventions.
- Avoid deep nesting; use guard clauses where appropriate.
- Avoid duplicate enumeration; materialize sequences when reused.
- Prefer `IReadOnlyList`/`IReadOnlyDictionary` where returned collections are immutable.
- Keep helper methods private and colocated within the converter class.
- Use file-scoped namespaces and existing formatting (tabs vs spaces) unchanged.
- Do not introduce new dependencies or change project files.

Additional context you must rely on:

Solution folder path:
{config.solution_folder_path}

Implementation and conventions knowledge:
{general_optimization_knowledge}

General knowledge:
{general_knowledge}

Source specific knowledge:
{source_knowledge}
""")

        llm_with_tools = model.bind_tools([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    itinerary_offer_container_builder = StateGraph(State)
    itinerary_offer_container_builder.add_node(
        "initial_itinerary_offer_container_converter",
        initial_itinerary_offer_container_converter
    )
    itinerary_offer_container_builder.add_node(
        "copy_itinerary_offer_container_converter_test_files",
        copy_itinerary_offer_container_converter_test_files
    )
    itinerary_offer_container_builder.add_node(
        "fix_itinerary_offer_container_converter",
        fix_itinerary_offer_container_converter
    )
    itinerary_offer_container_builder.add_node(
        "refactor_itinerary_offer_container_converter",
        refactor_itinerary_offer_container_converter
    )

    itinerary_offer_container_builder.add_node(
        "itinerary_offer_container_converter_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            read_knowledge
        ]),
    )
    itinerary_offer_container_builder.add_node(
        "copy_itinerary_offer_container_converter_test_files_tools",
        ToolNode([
            copy_file,
            read_file,
            write_file,
            compile_source_project
        ])
    )
    itinerary_offer_container_builder.add_node(
        "fix_itinerary_offer_container_converter_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )
    itinerary_offer_container_builder.add_node(
        "refactor_itinerary_offer_container_converter_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )

    itinerary_offer_container_builder.add_edge(START, "initial_itinerary_offer_container_converter")
    itinerary_offer_container_builder.add_conditional_edges(
        "initial_itinerary_offer_container_converter",
        tools_condition,
        {
            "tools": "itinerary_offer_container_converter_tools",
            "__end__": "copy_itinerary_offer_container_converter_test_files",
        },
    )
    itinerary_offer_container_builder.add_edge(
        "itinerary_offer_container_converter_tools",
        "initial_itinerary_offer_container_converter"
    )

    itinerary_offer_container_builder.add_conditional_edges(
        "copy_itinerary_offer_container_converter_test_files",
        tools_condition,
        {
            "tools": "copy_itinerary_offer_container_converter_test_files_tools",
            "__end__": "fix_itinerary_offer_container_converter",
        },
    )
    itinerary_offer_container_builder.add_edge(
        "copy_itinerary_offer_container_converter_test_files_tools",
        "copy_itinerary_offer_container_converter_test_files"
    )

    itinerary_offer_container_builder.add_conditional_edges(
        "fix_itinerary_offer_container_converter",
        tools_condition,
        {
            "tools": "fix_itinerary_offer_container_converter_tools",
            "__end__": "refactor_itinerary_offer_container_converter",
        },
    )
    itinerary_offer_container_builder.add_edge(
        "fix_itinerary_offer_container_converter_tools",
        "fix_itinerary_offer_container_converter"
    )

    itinerary_offer_container_builder.add_conditional_edges(
        "refactor_itinerary_offer_container_converter",
        tools_condition,
        {
            "tools": "refactor_itinerary_offer_container_converter_tools",
            "__end__": END,
        },
    )
    itinerary_offer_container_builder.add_edge(
        "refactor_itinerary_offer_container_converter_tools",
        "refactor_itinerary_offer_container_converter"
    )
 
    draw_graph(itinerary_offer_container_builder, "itinerary_offer_container_converter_graph")

    return itinerary_offer_container_builder.compile()
