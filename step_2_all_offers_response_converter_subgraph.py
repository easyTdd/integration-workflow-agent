from langchain_core.messages import SystemMessage, AIMessage, HumanMessage
from langgraph.graph import START, END, StateGraph
from langgraph.prebuilt import ToolNode, tools_condition
from langgraph.types import interrupt
from langchain.messages import RemoveMessage
from langgraph.graph.message import REMOVE_ALL_MESSAGES
from colorama import Fore, init

from common_types import State, PrerequisitesState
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


def build_all_offers_response_converter_subgraph(config, model, dotnet_mcp_tools):
    # all offers response converter

    def check_prerequisites_for_all_offers_response_converter(state: State):
        log_node("check_prerequisites_for_offer_details_flow node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general"
            ])

        sys_msg = SystemMessage(content=f"""
You are a part of an agent which generates and maintains C# code files. 
The desired implementation relies on some parts alredy being implemented and follow naming and functionality conventions.

Your task is to check if the conventions related to Copilot.Sources.<SourceName>.Services.Optimization.AllOffersForOptimizationFlowResponseConverter and its request converter are followed in the current implementation.

Standartized AllOffersForOptimizationFlowResponseConverter implementations relies on following conventions:
- Copilot.Sources.<SourceName>.Services.Common.Models.CabinTypeRaw class is present.
- Copilot.Sources.<SourceName>.Services.Common.CabinTypeResolver class is present and implements Copilot.CommonDataHolders.IResolver<Copilot.Sources.<SourceName>.Services.Common.Models.CabinTypeRaw, Copilot.CommonDataHolders.Results.TransportEvent.CabinType> interface.

Check above files only, everything else will be implemented in the next steps and does not have to be present at this stage.
                                
AllOffersForOptimizationFlowResponseConverter is not implemeneted yet. 
This step is to check if the prerequisites for its implementation are met, and if not, 
which ones are not met and what exactly is missing in the implementation.

Follow the guilelines below to determine the classes file paths, use read_file tool to check if the files exist and contain the required classes with correct structure and naming. 

Return result in a form wheather the conventions are followed, and if not, which ones are not followed and what is missing in the implementation. 
Be specific and refer to the exact missing classes, interfaces, or implementations. 
Be short and concise, use bullet points if there are multiple missing implementations.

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
        structured_llm = model.with_structured_output(
            PrerequisitesState,
            tools=[
                read_file
            ],
            strict=True,
            include_raw=True,
        )

        def deep_remove_parsed_arguments(value):
            if isinstance(value, dict):
                return {
                    key: deep_remove_parsed_arguments(val)
                    for key, val in value.items()
                    if key != "parsed_arguments"
                }
            if isinstance(value, list):
                return [deep_remove_parsed_arguments(item) for item in value]
            return value

        def sanitize_tool_calls(tool_calls):
            sanitized_calls = []

            for tool_call in tool_calls:
                if isinstance(tool_call, dict):
                    sanitized_calls.append(deep_remove_parsed_arguments(tool_call))
                    continue

                if hasattr(tool_call, "model_dump"):
                    sanitized = deep_remove_parsed_arguments(tool_call.model_dump())
                    sanitized_calls.append(sanitized)
                    continue

                sanitized_calls.append(tool_call)

            return sanitized_calls

        def sanitize_message(message):
            if not hasattr(message, "model_dump"):
                return message

            data = deep_remove_parsed_arguments(message.model_dump())
            message_cls = message.__class__
            return message_cls(**data)

        def sanitize_messages(messages):
            sanitized = []
            for message in messages:
                sanitized.append(sanitize_message(message))
            return sanitized

        prior_messages = sanitize_messages(state.get("messages") or [])
        result = structured_llm.invoke([sys_msg] + prior_messages)

        if result["raw"].tool_calls is not None and len(result["raw"].tool_calls) > 0:         
            return {"messages": [result["raw"]]}  # Pass the ToolMessage along the graph

        if not result["parsed"].ok:
            return {
                "all_offers_flow_response_converter_prerequisites_state": result["parsed"],
                "messages": [result["raw"]],
                "all_messages":[result["raw"]]
            }
        
        return {
            "messages": [RemoveMessage(id=REMOVE_ALL_MESSAGES)] + [AIMessage(content="")],
            "all_messages": [result["raw"]]
        }
    
    def interupt_flow(state: State):
        log_node("interupt_flow node invoked")

        response = interrupt({
            "message": "AllOffersForOptimizationFlowResponseConverter prerequisites are not met. Please implement the missing conventions before implementing the flow.",
            "reason": state.get("all_offers_flow_response_converter_prerequisites_state").not_ok_reason or "Unknown reason",
            "all_offers_flow_response_converter_prerequisites_state": None
        })
    
        return {
            "all_offers_flow_response_converter_prerequisites_state": None,
            "messages": [HumanMessage(content=response)],
            "all_messages": [HumanMessage(content=response)]
        }


    def initial_all_offers_response_converter(state: State):
        log_node("initial_all_offers_response_converter node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "AllOffersForOptimizationFlowResponseConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_flow_response_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_flow_response_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

Your task is to implement the AllOffersForOptimizationFlowResponseConverter for the current source/provider.

Goals:
- Produce a correct AllOffersForOptimizationFlowResponseConverter implementation that maps the provider's AirShopping response into the optimization flow models.
- The response XML is already deserialized into C# objects; your code must work with those objects, not raw XML.
- Use the knowledge base and examples to align structure, naming, and mapping logic.

What you must do:
1. Read examples first:
    - Use read_knowledge to load current provider response examples (e.g., examples/air_shopping_one_way_response.xml, examples/air_shopping_round_trip_response.xml).
    - Use read_knowledge to open example converter implementations and corresponding files.
    - Extract mapping patterns, naming conventions, and any IMappedAncillaries logic from the examples.
2. Read the OfferForOptimization structure and constructor details from the knowledge base section “AllOffersForOptimizationFlowResponseConverter implementation”.
3. Use the response root type metadata already provided in the knowledge section below:
    - contract_project_path
    - response_root_type
    - response_root_type_namespace
    Use these values to guide type discovery.
4. Use the MCP tools to discover the deserialized response model structure using the contract project specified by contract_project_path. Start from response_root_type in response_root_type_namespace and explore offers, offer items, data lists, journeys, segments, fare/price classes, baggage allowances, and any ancillary-related lists.
5. Ensure you use the response model type described in the provided knowledge when accessing the Response property on Copilot.Sources.<SourceName>.ApiFlows.Responses.AllOffersForOptimizationFlowResponse.
6. Produce a step-by-step resolution strategy for each OfferForOptimization constructor parameter, driven by the provider response examples:
    - For each parameter, describe exactly where the data comes from in the response objects and how it maps to the parameter.
    - Use the examples as the model for structure and clarity. The tone and layout should mirror the provided examples for maintainability.
    - Pay extreme attention to IMappedAncillaries resolution. Apply all baggage allowance rules from the knowledge base (all-passenger coverage, quantity/weight non-zero checks, segment coverage, mapping to alternative ancillary product keys, and resolver usage) and align with example logic.
7. Implement or update the converter file using read_file and write_file:
    - Adapt mapping logic from examples to the current provider's response structure.
    - Map offers, offer items, segments, prices, fares, cabin types, baggage allowances, and mapped ancillaries as required by the optimization flow models.
    - Preserve conventions from the knowledge base (namespaces, file locations, formatting, and type usage).
    - Do not leave placeholder or stub logic. The converter must be fully implemented and return real mapped results; returning `Array.Empty<OfferForOptimization<ExternalPricingReference>>()` or similar placeholder output is not acceptable.
8. You must persist converter changes with write_file. If the converter implementation changes, calling write_file is mandatory; do not rely on in-memory edits or tool output.
9. After write_file, call compile_source_project to ensure the C# project builds.
10. Verify the updated converter file contains no usage of dynamic. If any dynamic remains, redo type discovery and update the code to use explicit types.

Design and quality rules:
- Do not parse raw XML; use the deserialized response object model.
- Prefer minimal, clear, and direct mappings. Avoid unnecessary transformations.
- Follow existing project conventions (naming, null-handling, and collection handling).
- Keep changes scoped to what is necessary for the converter implementation.
- Do not use dynamic or untyped collections for response model access. Use explicit contract types discovered via the MCP tools.
- If any required type cannot be resolved, stop and re-run MCP discovery rather than falling back to dynamic.
- Pay extreme attention to IMappedAncillaries resolution; the mapping must conform to all rules from the knowledge base and examples.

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

    def copy_all_offers_response_converter_test_files(state: State):
        log_node("copy_all_offers_response_converter_test_files node invoked")
        llm_with_tools = model.bind_tools([copy_file, read_file, write_file, compile_source_project])

        sys_msg = SystemMessage(content=f"""
You are an assistant that copies prepared test files for the C# source project.
Test project name is Copilot.Sources.{config.source_name}.UnitTest.
Path to the project folder: ${config.solution_folder_path}\\Copilot.Sources.{config.source_name}.UnitTest
Path to the project: ${config.solution_folder_path}\\Copilot.Sources.{config.source_name}.UnitTest\\Copilot.Sources.{config.source_name}.UnitTest.csproj
Your task is to copy necessary test files into the source's test project to ensure all unit tests can run successfully.

Use copy_file tool to copy the following files to the test project:
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/AirShopping.AllOffers.Empty.xml' copy to 'Services\\Optimization\\TestCases\\AirShopping.AllOffers.Empty.xml'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/AirShopping.AllOffers.RoundTrip.xml' copy to 'Services\\Optimization\\TestCases\\AirShopping.AllOffers.RoundTrip.xml'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/AllOffersForOptimizationResponseFlowConverterIntegratedTests.cs' copy to 'Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.cs'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTrip.verified.txt' copy to 'Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTrip.verified.txt'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTripWithEurCurrency.verified.txt' copy to 'Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTripWithEurCurrency.verified.txt'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/ResultWithMappedAncillariesCoveringExpectedAncillariesCases.cs' copy to 'Services\\Optimization\\TestCases\\AllOffersForOptimizationResponseFlowConverterIntegratedTests\\ResultWithMappedAncillariesCoveringExpectedAncillariesCases.cs'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases.cs' copy to 'Services\\Optimization\\TestCases\\AllOffersForOptimizationResponseFlowConverterIntegratedTests\\ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases.cs'
'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/TestCaseHelper.cs' copy to 'Services\\Optimization\\TestCases\\TestCaseHelper.cs'

For AllOffersForOptimizationParameterBuilder:
- 'knowledge/sources/provider3/test/all_offers_for_optimization_flow_response_converter/AllOffersForOptimizationParameterBuilder.cs' copy to '${config.solution_folder_path}\\Copilot.Test\\Builders\\Sources\\{config.source_name}\\Parameters\\AllOffersForOptimizationParameterBuilder.cs'
- read '${config.solution_folder_path}\\Copilot.Sources.{config.source_name}\\Parameters\\AllOffersForOptimizationParameter.cs' and update AllOffersForOptimizationParameterBuilder.cs. For each property in AllOffersForOptimizationParameter.cs update `Default` method by addint `() => default` as a parameter to constuctor. For example if AllOffersForOptimizationParameter has 4 properties the Default method will look like this:
```
\tpublic static AllOffersForOptimizationParameterBuilder Default()
\t{{
\t\treturn new AllOffersForOptimizationParameterBuilder(
\t\t\t() => default,
            () => default,
            () => default,
            () => default
\t\t);
\t}}
```
- do not do any other changes. EasyTdd.BuilderFor incremental generator will take care of the rest.

When files are copied, call compile_source_project to ensure the project builds successfully.
""")

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    def fix_all_offers_response_converter(state: State):
        log_node("fix_all_offers_response_converter node invoked")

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
                "AllOffersForOptimizationFlowResponseConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_flow_response_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_flow_response_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

The code and tests for AllOffersForOptimizationFlowResponseConverter.cs were generated in previous steps.

Your task:
1. Build the source project using compile_source_project and resolve any build issues before running tests.
2. Build the unit test project using compile_source_project and resolve any build issues before running tests.
3. Run the unit tests using run_project_tests.

If any build or test fails:
- Fix build issues first (source project, then unit test project) before attempting tests.
- Then handle tests one at a time:
    1) Run tests and pick the first failing test.
    2) Identify which `OfferForOptimization` property is failing.
    3) Read AllOffersForOptimizationFlowResponseConverter implementation to see how that property is currently resolved.
    4) Read the relevant documents, guidelines, and XML examples to identify the root cause.
    5) Apply a minimal fix that addresses only that single test failure.
    6) Persist fixes with write_file; in-memory edits are not sufficient.
    7) Rebuild, re-run tests, and repeat for the next failing test until all tests are green.
- Use the contract_project_path, response_root_type, and response_root_type_namespace already provided in the knowledge section below.
- Ensure the Response property type in Copilot.Sources.<SourceName>.ApiFlows.Responses.AllOffersForOptimizationFlowResponse matches the response_root_type (from response_root_type_namespace) provided in the knowledge section, and use the contract_project_path for MCP type discovery.
- You are allowed to update the snapshot files only if failures are caused by property name differences in generated classes or ordering differences:
    - Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTrip.verified.txt
    - Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTripWithEurCurrency.verified.txt
    Values must not change; only property names and order may be adjusted.

Here is a list of files used in the test:
- 'Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.cs'
- 'Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTrip.verified.txt'
- 'Services\\Optimization\\AllOffersForOptimizationResponseFlowConverterIntegratedTests.ReturnsExpectedResultForRoundTripWithEurCurrency.verified.txt'
- 'Services\\Optimization\\TestCases\\AllOffersForOptimizationResponseFlowConverterIntegratedTests\\ResultWithMappedAncillariesCoveringExpectedAncillariesCases.cs'
- 'Services\\Optimization\\TestCases\\AllOffersForOptimizationResponseFlowConverterIntegratedTests\\ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases.cs'
- 'Services\\Optimization\\TestCases\\TestCaseHelper.cs'
                                    
Constraints:
- Keep changes scoped to the converter implementation and its direct helpers.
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

    def refactor_all_offers_response_converter(state: State):
        log_node("refactor_all_offers_response_converter node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "AllOffersForOptimizationFlowResponseConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_flow_response_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_flow_response_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant proficiant in C# development and refactoring.
                                    
Your task is to refactor the AllOffersForOptimizationFlowResponseConverter implementation for the current source/provider.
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

    def prerequisites_router(state: State):
        messages = state.get("messages", [])

        ai_message = messages[-1]
        
        if hasattr(ai_message, "tool_calls") and len(ai_message.tool_calls) > 0:
            return "check_prerequisites_for_all_offers_response_converter_tools"
        
        if state.get("all_offers_flow_response_converter_prerequisites_state") is not None and not state["all_offers_flow_response_converter_prerequisites_state"].ok:
            return "interupt_flow"
        
        return "initial_all_offers_response_converter"


    all_offers_response_converter_builder = StateGraph(State)

    all_offers_response_converter_builder.add_node(
        "check_prerequisites_for_all_offers_response_converter",
        check_prerequisites_for_all_offers_response_converter
    )
    all_offers_response_converter_builder.add_node(
        "interupt_flow",
        interupt_flow
    )
    all_offers_response_converter_builder.add_node(
        "initial_all_offers_response_converter",
        initial_all_offers_response_converter
    )
    all_offers_response_converter_builder.add_node(
        "copy_all_offers_response_converter_test_files",
        copy_all_offers_response_converter_test_files
    )
    all_offers_response_converter_builder.add_node(
        "fix_all_offers_response_converter",
        fix_all_offers_response_converter
    )
    all_offers_response_converter_builder.add_node(
        "refactor_all_offers_response_converter",
        refactor_all_offers_response_converter
    )

    all_offers_response_converter_builder.add_node(
        "check_prerequisites_for_all_offers_response_converter_tools",
        ToolNode([
            read_file
        ]),
    )
    all_offers_response_converter_builder.add_node(
        "all_offers_response_converter_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            read_knowledge
        ]),
    )
    all_offers_response_converter_builder.add_node(
        "copy_all_offers_response_converter_test_files_tools",
        ToolNode([
            copy_file,
            read_file,
            write_file,
            compile_source_project
        ])
    )
    all_offers_response_converter_builder.add_node(
        "fix_all_offers_response_converter_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )
    all_offers_response_converter_builder.add_node(
        "refactor_all_offers_response_converter_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )

    all_offers_response_converter_builder.add_edge(START, "check_prerequisites_for_all_offers_response_converter")
    all_offers_response_converter_builder.add_conditional_edges(
        "check_prerequisites_for_all_offers_response_converter",
        prerequisites_router,
        ["interupt_flow", "check_prerequisites_for_all_offers_response_converter_tools", "initial_all_offers_response_converter"]
    )

    all_offers_response_converter_builder.add_edge(
        "check_prerequisites_for_all_offers_response_converter_tools",
        "check_prerequisites_for_all_offers_response_converter"
    )

    all_offers_response_converter_builder.add_edge(
        "interupt_flow",
        "check_prerequisites_for_all_offers_response_converter"
    )

    all_offers_response_converter_builder.add_conditional_edges(
        "initial_all_offers_response_converter",
        tools_condition,
        {
            "tools": "all_offers_response_converter_tools",
            "__end__": "copy_all_offers_response_converter_test_files",
        },
    )
    all_offers_response_converter_builder.add_edge(
        "all_offers_response_converter_tools",
        "initial_all_offers_response_converter"
    )

    all_offers_response_converter_builder.add_conditional_edges(
        "copy_all_offers_response_converter_test_files",
        tools_condition,
        {
            "tools": "copy_all_offers_response_converter_test_files_tools",
            "__end__": "fix_all_offers_response_converter",
        },
    )
    all_offers_response_converter_builder.add_edge(
        "copy_all_offers_response_converter_test_files_tools",
        "copy_all_offers_response_converter_test_files"
    )

    all_offers_response_converter_builder.add_conditional_edges(
        "fix_all_offers_response_converter",
        tools_condition,
        {
            "tools": "fix_all_offers_response_converter_tools",
            "__end__": "refactor_all_offers_response_converter",
        },
    )
    all_offers_response_converter_builder.add_edge(
        "fix_all_offers_response_converter_tools",
        "fix_all_offers_response_converter"
    )

    all_offers_response_converter_builder.add_conditional_edges(
        "refactor_all_offers_response_converter",
        tools_condition,
        {
            "tools": "refactor_all_offers_response_converter_tools",
            "__end__": END,
        },
    )
    all_offers_response_converter_builder.add_edge(
        "refactor_all_offers_response_converter_tools",
        "refactor_all_offers_response_converter"
    )

    draw_graph(all_offers_response_converter_builder, "all_offers_response_converter_graph")
    
    return all_offers_response_converter_builder.compile()
