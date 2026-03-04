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


def build_all_offers_flow_subgraph(config, model, dotnet_mcp_tools):
    # all offers flow

    def initial_all_offers_flow(state: State):
        log_node("initial_all_offers_flow node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "AllOffersForOptimizationFlow implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_flow"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_flow"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

Your task is to implement the AllOffersForOptimizationFlow for the current source/provider.
This includes implementing the request converter used by the flow.

Goals:
- Produce a correct AllOffersForOptimizationFlow implementation that maps the flow input into the provider request and then to AllOffersForOptimizationFlowResponse.
- Implement the request converter used by the flow: IDomainConverter<AllOffersForOptimizationParameter, TRequest>. Follow the examples.
- Flow input is AllOffersForOptimizationParameter; almost all required data is in Copilot.Source.Optimization.Models.SearchCriteria.
- Use the knowledge base and examples to align structure, naming, and mapping logic.

What you must do:
1. Read examples first:
    - Use read_knowledge to load current provider examples relevant to AllOffersForOptimizationFlow (including request XML examples).
    - Use read_knowledge to open example implementations and corresponding files.
    - Extract mapping patterns, naming conventions, and any shared helper logic from the examples.
2. Use the API client type metadata already provided in the knowledge section below:
    - api_client_request_type
    - api_client_response_type
    - api_client_request_type_namespace
    - api_client_response_type_namespace
    Use these values for IApiClient/IApiClientFlow generic parameters and type discovery.
3. Use the MCP tools to discover the request structure for api_client_request_type and map only the properties required by the one-way and round-trip examples.
4. Ensure you use the request/response types described in the provided knowledge when accessing IApiClientFlow and constructing the flow response.
5. AllOffersForOptimizationFlowResponse is straightforward. The biggest part is request conversion, implemented in a separate class but within scope of this code generation. Do not produce a step-by-step resolution strategy for every request property; only follow the provided examples to set required properties.
    - Important: Only the `Request` property of the request object must be prefilled by default. Do not set any other top-level properties unless explicitly required by the source specific knowledge section.
6. Implement or update the flow and request converter files using read_file and write_file:
    - Adapt mapping logic from examples to the current provider's structure.
    - The request converter class name and namespace rules are defined in the Implementation and conventions knowledge section.
    - Preserve conventions from the knowledge base (namespaces, file locations, formatting, and type usage).
    - Do not leave placeholder or stub logic. The implementation must be fully implemented and return real mapped results.
7. You must persist changes with write_file. If the implementation changes, calling write_file is mandatory; do not rely on in-memory edits or tool output.
8. After write_file, call compile_source_project to ensure the C# project builds.
9. Verify the updated implementation contains no usage of dynamic. If any dynamic remains, redo type discovery and update the code to use explicit types.

Design and quality rules:
- Prefer minimal, clear, and direct mappings. Avoid unnecessary transformations.
- Follow existing project conventions (naming, null-handling, and collection handling).
- Keep changes scoped to what is necessary for the implementation.
- Do not use dynamic or untyped collections for model access. Use explicit contract types discovered via the MCP tools.
- If any required type cannot be resolved, stop and re-run MCP discovery rather than falling back to dynamic.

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

    def copy_all_offers_flow_test_files(state: State):
        log_node("copy_all_offers_flow_test_files node invoked")
        llm_with_tools = model.bind_tools([copy_file, read_file, write_file, compile_source_project])

        sys_msg = SystemMessage(content=f"""
You are an assistant that copies prepared test files for the C# source project.
Test project name is Copilot.Sources.{config.source_name}.UnitTest.
Path to the project folder: ${config.solution_folder_path}\\Copilot.Sources.{config.source_name}.UnitTest
Path to the project: ${config.solution_folder_path}\\Copilot.Sources.{config.source_name}.UnitTest\\Copilot.Sources.{config.source_name}.UnitTest.csproj
Your task is to copy necessary test files into the source's test project to ensure all unit tests can run successfully.

Use copy_file tool to copy the following files to the test project for AllOffersForOptimizationFlow.
RequestConverter naming rule (destination depends on the resolved name) is defined in the Implementation and conventions knowledge section.
Use [Request] as a placeholder for the resolved request converter name in destination paths below.
From knowledge/sources/provider3/test/air_shopping_request_converter:
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.cs' copy to 'Services\\Optimization\\[Request]ConverterTests.cs'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=Business one way.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Business one way.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=Business round trip.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Business round trip.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=Economy one way.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Economy one way.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=Economy round trip.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Economy round trip.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=First one way.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=First one way.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=First round trip.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=First round trip.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=PremiumBusiness one way.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumBusiness one way.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=PremiumBusiness round trip.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumBusiness round trip.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=PremiumEconomy one way.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumEconomy one way.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=PremiumEconomy round trip.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumEconomy round trip.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=PremiumFirst one way.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumFirst one way.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsFlightRequest_caseName=PremiumFirst round trip.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumFirst round trip.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsPaxList_caseName=Child only.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Child only.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsPaxList_caseName=Full family.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Full family.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/AirShoppingRequestConverterTests.SetsPaxList_caseName=Three adults.verified.txt' copy to 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Three adults.verified.txt'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/SetsFlightRequestCases.cs' copy to 'Services\\Optimization\\TestCases\\[Request]ConverterTests\\SetsFlightRequestCases.cs'
- 'knowledge/sources/provider3/test/air_shopping_request_converter/SetsPaxListCases.cs' copy to 'Services\\Optimization\\TestCases\\[Request]ConverterTests\\SetsPaxListCases.cs'
When files are copied, call compile_source_project to ensure the project builds successfully.
""")

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    def fix_all_offers_flow(state: State):
        log_node("fix_all_offers_flow node invoked")

        llm_with_tools = model.bind_tools([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests
        ])

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "AllOffersForOptimizationFlow implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_flow"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_flow"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

AllOffersForOptimizationFlow itself is straightforward and does not have tests. The tests are for the request converter (refer to it as RequestConverter; resolve its real name using the request type name rule below).

RequestConverter naming and namespace rules are defined in the Implementation and conventions knowledge section.

Your task:
1. Build the source project using compile_source_project and resolve any build issues before running tests.
2. Build the unit test project using compile_source_project and resolve any build issues before running tests.
3. Run the unit tests using run_project_tests.

If any build or test fails:
- Fix build issues first (source project, then unit test project) before attempting tests.
- Then handle tests one at a time:
    1) Run tests and pick the first failing test.
    2) Identify which RequestConverter output property is failing.
    3) Read the RequestConverter implementation to see how that property is currently resolved.
    4) Read the relevant documents, guidelines, and XML examples to identify the root cause.
    5) Apply a minimal fix that addresses only that single test failure.
    6) Persist fixes with write_file; in-memory edits are not sufficient.
    7) Rebuild, re-run tests, and repeat for the next failing test until all tests are green.

Files used in the tests:
Use [Request] as a placeholder for the resolved request converter name from the naming rule in the Implementation and conventions knowledge section. Replace [Request] with the resolved name to get the full path.
- 'Services\\Optimization\\[Request]ConverterTests.cs'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Business one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Business round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Economy one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Economy round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=First one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=First round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumBusiness one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumBusiness round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumEconomy one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumEconomy round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumFirst one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumFirst round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Child only.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Full family.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Three adults.verified.txt'
- 'Services\\Optimization\\TestCases\\[Request]ConverterTests\\SetsFlightRequestCases.cs'
- 'Services\\Optimization\\TestCases\\[Request]ConverterTests\\SetsPaxListCases.cs'

You are allowed to update snapshot files only if failures are caused by property name differences or ordering differences. Values must not change. Allowed snapshot files:
Use [Request] as a placeholder for the resolved request converter name from the naming rule in the Implementation and conventions knowledge section. Replace [Request] with the resolved name to get the full path.
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Business one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Business round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Economy one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=Economy round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=First one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=First round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumBusiness one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumBusiness round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumEconomy one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumEconomy round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumFirst one way.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsFlightRequest_caseName=PremiumFirst round trip.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Child only.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Full family.verified.txt'
- 'Services\\Optimization\\[Request]ConverterTests.SetsPaxList_caseName=Three adults.verified.txt'

Constraints:
- Keep changes scoped to the RequestConverter implementation and its direct helpers.
- Do not change project files or solution structure.
- Do not introduce dynamic or untyped collections.
- Preserve existing formatting and conventions.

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

    def refactor_all_offers_flow(state: State):
        log_node("refactor_all_offers_flow node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "AllOffersForOptimizationFlow implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_flow"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_flow"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant proficiant in C# development and refactoring.

Your task is to refactor the RequestConverter implementation for the current source/provider. AllOffersForOptimizationFlow itself can remain mostly unchanged; expect only minor refactorings there if needed.
It was implemented in previous steps, compiled, and unit tests were made to pass.

RequestConverter naming rule:
RequestConverter naming and namespace rules are defined in the Implementation and conventions knowledge section.

Your goals:
- Refactor working code to be readable and maintainable without changing behavior.
- Match the look-and-feel of the provided examples (structure, tone, and mapping style).
- Prefer small private helper methods to split logic; avoid a single long method.

What you must do:
1. Use read_file to inspect the current RequestConverter implementation and the example implementations.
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
- Keep helper methods private and colocated within the implementation class.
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

    all_offers_flow_builder = StateGraph(State)
    all_offers_flow_builder.add_node(
        "initial_all_offers_flow",
        initial_all_offers_flow
    )
    all_offers_flow_builder.add_node(
        "copy_all_offers_flow_test_files",
        copy_all_offers_flow_test_files
    )
    all_offers_flow_builder.add_node(
        "fix_all_offers_flow",
        fix_all_offers_flow
    )
    all_offers_flow_builder.add_node(
        "refactor_all_offers_flow",
        refactor_all_offers_flow
    )

    all_offers_flow_builder.add_node(
        "all_offers_flow_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            read_knowledge
        ]),
    )
    all_offers_flow_builder.add_node(
        "copy_all_offers_flow_test_files_tools",
        ToolNode([
            copy_file,
            read_file,
            write_file,
            compile_source_project
        ])
    )
    all_offers_flow_builder.add_node(
        "fix_all_offers_flow_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )
    all_offers_flow_builder.add_node(
        "refactor_all_offers_flow_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )

    all_offers_flow_builder.add_edge(START, "initial_all_offers_flow")
    all_offers_flow_builder.add_conditional_edges(
        "initial_all_offers_flow",
        tools_condition,
        {
            "tools": "all_offers_flow_tools",
            "__end__": "copy_all_offers_flow_test_files",
        },
    )
    all_offers_flow_builder.add_edge(
        "all_offers_flow_tools",
        "initial_all_offers_flow"
    )

    all_offers_flow_builder.add_conditional_edges(
        "copy_all_offers_flow_test_files",
        tools_condition,
        {
            "tools": "copy_all_offers_flow_test_files_tools",
            "__end__": "fix_all_offers_flow",
        },
    )
    all_offers_flow_builder.add_edge(
        "copy_all_offers_flow_test_files_tools",
        "copy_all_offers_flow_test_files"
    )

    all_offers_flow_builder.add_conditional_edges(
        "fix_all_offers_flow",
        tools_condition,
        {
            "tools": "fix_all_offers_flow_tools",
            "__end__": "refactor_all_offers_flow",
        },
    )
    all_offers_flow_builder.add_edge(
        "fix_all_offers_flow_tools",
        "fix_all_offers_flow"
    )

    all_offers_flow_builder.add_conditional_edges(
        "refactor_all_offers_flow",
        tools_condition,
        {
            "tools": "refactor_all_offers_flow_tools",
            "__end__": END,
        },
    )
    all_offers_flow_builder.add_edge(
        "refactor_all_offers_flow_tools",
        "refactor_all_offers_flow"
    )  

    draw_graph(all_offers_flow_builder, "all_offers_flow_graph")

    return all_offers_flow_builder.compile()
