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
    compile_source_project,
)


init(autoreset=True)


def log_node(message: str):
    print()
    print(f"{Fore.BLUE}{'-' * 20}")
    print(f"{Fore.BLUE}{message}")
    print(f"{Fore.BLUE}{'-' * 20}")


def build_all_offers_parameter_converter_subgraph(config, model, dotnet_mcp_tools):
    def all_offers_parameter_converter(state: State):
        log_node("all_offers_parameter_converter node invoked")

        general_optimization_knowledge = extract_general_optimization_sections(
            [
                "Conventions",
                "AllOffersForOptimizationParameterConverter implementation"
            ])

        source_knowledge = load_source_knowledge(
            config.source_name,
            [
                "general",
                "all_offers_for_optimization_parameter_converter"
            ])

        general_knowledge = load_general_knowledge(
            [
                "general",
                "all_offers_for_optimization_parameter_converter"
            ])

        sys_msg = SystemMessage(content=f"""
You are an assistant that generates and maintains C# code files.

Your task is to implement the AllOffersForOptimizationParameterConverter for the current source/provider.

Goals:
- Produce a correct AllOffersForOptimizationParameterConverter implementation that maps the flow input into AllOffersForOptimizationParameter.
- Follow the examples in the knowledge base for structure, naming, and mapping logic.

What you must do:
1. Read examples first:
    - Use read_knowledge to load current provider examples relevant to AllOffersForOptimizationParameterConverter.
    - Use read_knowledge to open example implementations and corresponding files.
2. Read and follow the implementation guidance from the knowledge base section “AllOffersForOptimizationParameterConverter implementation”.
3. Use read_file to inspect the current converter and AllOffersForOptimizationParameter class.
4. Implement or update the converter:
    - Map properties from AllOffersForOptimizationRaw into AllOffersForOptimizationParameter.
    - If any required data is missing, add it to SourceConfiguration (if allowed by guidance) and use it here.
    - If new properties were added to AllOffersForOptimizationParameter in previous steps and are not initialized via the constructor, initialize them in this step.
5. Persist changes with write_file; in-memory edits are not sufficient.

Code rules (must follow):
- Do not use dynamic or untyped collections.
- Use explicit contract types for response-model conversions; use var only when the concrete type is obvious from the right-hand side.
- Preserve existing formatting and conventions (file-scoped namespaces, tabs vs spaces).
3. Run compile_source_project, it must succeed. Fix any build issues before proceeding.
                                    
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

    all_offers_parameter_converter_builder = StateGraph(State)
    all_offers_parameter_converter_builder.add_node(
        "all_offers_parameter_converter",
        all_offers_parameter_converter
    )
    all_offers_parameter_converter_builder.add_node(
        "all_offers_parameter_converter_tools",
        ToolNode([
            read_file,
            write_file,
            compile_source_project,
            read_knowledge
        ])
    )
    all_offers_parameter_converter_builder.add_edge(START, "all_offers_parameter_converter")
    all_offers_parameter_converter_builder.add_conditional_edges(
        "all_offers_parameter_converter",
        tools_condition,
        {
            "tools": "all_offers_parameter_converter_tools",
            "__end__": END,
        },
    )
    all_offers_parameter_converter_builder.add_edge(
        "all_offers_parameter_converter_tools",
        "all_offers_parameter_converter"
    )    

    draw_graph(all_offers_parameter_converter_builder, "all_offers_parameter_converter_graph")

    return all_offers_parameter_converter_builder.compile()
