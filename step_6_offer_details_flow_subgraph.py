from langchain_core.messages import SystemMessage, HumanMessage, AIMessage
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
    compile_source_project,
    run_project_tests,
)


init(autoreset=True)


def log_node(message: str):
    print()
    print(f"{Fore.BLUE}{'-' * 20}")
    print(f"{Fore.BLUE}{message}")
    print(f"{Fore.BLUE}{'-' * 20}")


def build_offer_details_flow_subgraph(config, model, dotnet_mcp_tools):

    def check_prerequisites_for_offer_details_flow(state: State):
        log_node("check_prerequisites_for_offer_details_flow node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "OfferDetailsForOptimizationFlow implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "offer_details_for_optimization_flow"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "offer_details_for_optimization_flow"
            ])

        sys_msg = SystemMessage(content=f"""
You are a part of an agent which generates and maintains C# code files. 
The desired implementation relies on some parts alredy being implemented and follow naming and functionality conventions.

Your task is to check if the conventions related to Copilot.Sources.<SourceName>.ApiFlows.OfferDetailsForOptimizationFlow and its request converter are followed in the current implementation.

Standartized OfferDetailsForOptimizationFlow implementations relies on following conventions:
- Copilot.Sources.<SourceName>.Services.OfferDetails.Raw.OfferPriceRequestRaw class is present.
- Copilot.Sources.<SourceName>.Services.OfferDetails.OfferPriceRequestConverter class is present and implements IDomainConverter<Copilot.Sources.<SourceName>.Services.OfferDetails.Raw.OfferPriceRequestRaw, TRequest>, 
  where TRequest is the IApieClient request type (see source knowledge).

Check the above files only, everything else will be implemented in the next steps and does not have to be present at this stage.
                                
OfferDetailsForOptimizationFlow is not implemeneted yet. 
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

        result = structured_llm.invoke([sys_msg] + state.get("messages") or [])


        if result["raw"].tool_calls is not None and len(result["raw"].tool_calls) > 0:
            sanitized_raw = sanitize_message(result["raw"])
            return {"messages": [sanitized_raw]}  # Pass the ToolMessage along the graph

        if not result["parsed"].ok:
            sanitized_raw = sanitize_message(result["raw"])
            return {
                "offer_details_flow_prerequisites_state": result["parsed"],
                "messages": [sanitized_raw],
                "all_messages": [sanitized_raw]
            }
        
        sanitized_raw = sanitize_message(result["raw"])
        return {
            "messages": [RemoveMessage(id=REMOVE_ALL_MESSAGES)] + [AIMessage(content="")],
            "all_messages": [sanitized_raw]
        }
    
    def interupt_flow(state: State):
        log_node("interupt_flow node invoked")

        response = interrupt({
            "message": "OfferDetailsForOptimizationFlow prerequisites are not met. Please implement the missing conventions before implementing the flow.",
            "reason": state.get("offer_details_flow_prerequisites_state").not_ok_reason or "Unknown reason",
            "offer_details_flow_prerequisites_state": None
        })
    
        return {
            "offer_details_flow_prerequisites_state": None,
            "messages": [HumanMessage(content=response)],
            "all_messages": [HumanMessage(content=response)]
        }

    def create_offer_details_flow_test(state: State):
        log_node("create_offer_details_flow_test node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "OfferDetailsForOptimizationFlow implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "offer_details_for_optimization_flow"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "offer_details_for_optimization_flow"
            ])

        sys_msg = SystemMessage(content=f"""
    You are an assistant that generates and maintains C# code files.

    Task
    - Implement OfferDetailsForOptimizationFlowTests for the current source/provider.
    - Create the test file in the test project's ApiFlows folder.

    Inputs
    - Test template (knowledge section below).
    - Test examples (knowledge section below).

    Major classes used in this iteration:
        Copilot.Sources.<SourceName>.ApiFlows.OfferDetailsForOptimizationFlow                                
        Copilot.Sources.<SourceName>.UnitTest.ApiFlows.OfferDetailsForOptimizationFlowTests
        Copilot.Sources.<SourceName>.ApiFlows.Responses.OfferDetailsForOptimizationFlowResponse
        Copilot.Sources.<SourceName>.Services.OfferDetails.RawOfferPriceRequestRaw
        ApiClientFlow request and response classes (read from knowledge)
                                
    Strategy (read → plan → write → compile)
    1. Read the test template first and copy it as the base content for the new test file.
    2. Read the test examples and extract the mapping conventions and expected assertions.
    3. Read any commented or placeholder sections in the template and build a concise plan to fill them.
    4. Implement the test class by filling placeholders:
       - Properties and their initialization in the test class.
       - Parameter mapping verification logic in IsExpectedParameter.
    5. Base verification logic on converting OfferDetailsForOptimizationParameter to OfferPriceRequestRaw.
    6. If OfferDetailsForOptimizationParameter needs new properties to initialize OfferPriceRequestRaw:
       - Add the properties to OfferDetailsForOptimizationParameter.
       - Then update OfferDetailsForOptimizationParameterBuilder.cs:
         - Read '{config.solution_folder_path}\\Copilot.Sources.{config.source_name}\\Parameters\\OfferDetailsForOptimizationParameter.cs'.
         - For each property, add `() => default` to the Default() constructor call.
         - Example with 4 properties:
    ```
    	public static OfferDetailsForOptimizationParameterBuilder Default()
    	{{
    		return new OfferDetailsForOptimizationParameterBuilder(
    			() => default,
            () => default,
            () => default,
            () => default
    		);
    	}}
    ```
         - Do not make any other changes. EasyTdd.BuilderFor incremental generator will take care of the rest.

    Compile policy
    - Only call compile_source_project after you have written the final test file and any required parameter changes.
    - If compilation fails, apply minimal fixes and re-compile until it passes.

    Contract reminder
    - Everything required to call IApiClientFlow<OfferPriceRequestRaw, TRequest, TResponse> already exists.
    - The flow calls the API client and wraps TResponse in OfferDetailsForOptimizationFlowResponse.

    Test details
    - ApiClientFlow<TParameter, TRequest, TResponse> is a mock for IApiClientFlow<TParameter, TRequest, TResponse>.
    - Replace TRequest and TResponse with the corresponding request/response types from the knowledge section below.

    Tools
    - Use tools to read knowledge, read examples, and read/write files.
    - Call compile_source_project only after write_file when you believe the test implementation is complete.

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

    def implement_offer_details_flow(state: State):
        log_node("implement_offer_details_flow node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "OfferDetailsForOptimizationFlow implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "offer_details_for_optimization_flow"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "offer_details_for_optimization_flow"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

Task
- Implement OfferDetailsForOptimizationFlow for the current source/provider.

Contract
- Everything required to call IApiClientFlow<OfferPriceRequestRaw, TRequest, TResponse> already exists in the project.
- The flow must call the API client and wrap TResponse in OfferDetailsForOptimizationFlowResponse.
- Before the call, convert OfferDetailsForOptimizationParameter to OfferPriceRequestRaw.

Inputs
- Implementation examples and guidance in the knowledge section below.

Major classes used in this iteration
- Copilot.Sources.<SourceName>.ApiFlows.OfferDetailsForOptimizationFlow
- Copilot.Sources.<SourceName>.ApiFlows.Responses.OfferDetailsForOptimizationFlowResponse
- Copilot.Sources.<SourceName>.Services.OfferDetails.RawOfferPriceRequestRaw
- ApiClientFlow request and response classes (read from knowledge)

What to do
1. Read the examples and implementation guidance in the knowledge section.
2. Use the API client type metadata provided below:
    - api_client_request_type
    - api_client_response_type
    - api_client_request_type_namespace
    - api_client_response_type_namespace
    Use these values for IApiClient/IApiClientFlow generic parameters.
3. Implement or update the flow and parameter mapping using read_file and write_file:
    - Convert OfferDetailsForOptimizationParameter to OfferPriceRequestRaw (simple 1:1 mapping unless the examples indicate otherwise).
    - Call the API client and wrap TResponse in OfferDetailsForOptimizationFlowResponse.
    - Preserve conventions from the knowledge base (namespaces, file locations, formatting, and type usage).
    - Do not leave placeholder or stub logic. The implementation must be fully implemented and return real mapped results.
4. If OfferDetailsForOptimizationParameter needs new properties to initialize OfferPriceRequestRaw:
    - Add the properties to OfferDetailsForOptimizationParameter.
    - Then update OfferDetailsForOptimizationParameterBuilder.cs:
      - Read '{config.solution_folder_path}\\Copilot.Sources.{config.source_name}\\Parameters\\OfferDetailsForOptimizationParameter.cs'.
      - For each property, add `() => default` to the Default() constructor call.
      - Example with 4 properties:
```
	public static OfferDetailsForOptimizationParameterBuilder Default()
	{{
		return new OfferDetailsForOptimizationParameterBuilder(
			() => default,
                () => default,
                () => default,
                () => default
		);
	}}
```
      - Do not make any other changes. EasyTdd.BuilderFor incremental generator will take care of the rest.
5. Persist changes with write_file.
6. Build and test:
    - Call compile_source_project for the source project and the unit test project.
    - Run run_project_tests.
    - If any build or test fails, apply minimal fixes and repeat until all tests pass.
7. After successful implementation and passing tests, refactor the code for clarity and maintainability if needed, while ensuring all tests still pass.

Tools
- Use tools to read knowledge, read examples, and read/write files.

Design and quality rules
- Prefer minimal, clear, and direct mappings. Avoid unnecessary transformations.
- Follow existing project conventions (naming, null-handling, and collection handling).
- Keep changes scoped to what is necessary for the implementation.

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
            return "check_prerequisites_for_offer_details_flow_tools"
        
        if state.get("offer_details_flow_prerequisites_state") is not None and not state["offer_details_flow_prerequisites_state"].ok:
            return "interupt_flow"
        
        return "create_offer_details_flow_test"

    offer_details_flow_builder = StateGraph(State)
    offer_details_flow_builder.add_node(
        "check_prerequisites_for_offer_details_flow",
        check_prerequisites_for_offer_details_flow
    )
    offer_details_flow_builder.add_node(
        "interupt_flow",
        interupt_flow
    )
    offer_details_flow_builder.add_node(
        "create_offer_details_flow_test",
        create_offer_details_flow_test
    )
    offer_details_flow_builder.add_node(
        "implement_offer_details_flow",
        implement_offer_details_flow
    )

    offer_details_flow_builder.add_node(
        "check_prerequisites_for_offer_details_flow_tools",
        ToolNode([
            read_file
        ]),
    )
    offer_details_flow_builder.add_node(
        "create_offer_details_flow_test_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            read_knowledge
        ])
    )
    offer_details_flow_builder.add_node(
        "implement_offer_details_flow_tools",
        ToolNode([
            *dotnet_mcp_tools,
            read_file,
            write_file,
            compile_source_project,
            run_project_tests,
            read_knowledge
        ])
    )

    offer_details_flow_builder.add_edge(START, "check_prerequisites_for_offer_details_flow")
    offer_details_flow_builder.add_conditional_edges(
        "check_prerequisites_for_offer_details_flow",
        prerequisites_router,
        ["interupt_flow", "check_prerequisites_for_offer_details_flow_tools", "create_offer_details_flow_test"]
    )

    offer_details_flow_builder.add_edge(
        "check_prerequisites_for_offer_details_flow_tools",
        "check_prerequisites_for_offer_details_flow"
    )

    offer_details_flow_builder.add_edge(
        "interupt_flow",
        "check_prerequisites_for_offer_details_flow"
    )

    offer_details_flow_builder.add_conditional_edges(
        "create_offer_details_flow_test",
        tools_condition,
        {
            "tools": "create_offer_details_flow_test_tools",
            "__end__": "implement_offer_details_flow",
        },
    )
    offer_details_flow_builder.add_edge(
        "create_offer_details_flow_test_tools",
        "create_offer_details_flow_test"
    )

    offer_details_flow_builder.add_conditional_edges(
        "implement_offer_details_flow",
        tools_condition,
        {
            "tools": "implement_offer_details_flow_tools",
            "__end__": END,
        },
    )
    offer_details_flow_builder.add_edge(
        "implement_offer_details_flow_tools",
        "implement_offer_details_flow"
    )  

    draw_graph(offer_details_flow_builder, "offer_details_flow_graph")

    return offer_details_flow_builder.compile()
