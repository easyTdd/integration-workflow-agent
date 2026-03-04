from langchain_core.messages import SystemMessage, ToolMessage
from langgraph.graph import START, END, StateGraph
from langgraph.prebuilt import ToolNode, tools_condition
from colorama import Fore, init

from common_types import State
from helpers import (
    extract_general_optimization_sections,
    load_source_knowledge,
    load_general_knowledge,
    return_messages,
    draw_graph
)
from tools import read_file, write_file, compile_source_project


init(autoreset=True)


def log_node(message: str):
    print()
    print(f"{Fore.BLUE}{'-' * 20}")
    print(f"{Fore.BLUE}{message}")
    print(f"{Fore.BLUE}{'-' * 20}")


def build_skeleton_subgraph(config, model):
    def skeleton(state: State):
        log_node("skeleton node invoked")

        skeleton_doc = extract_general_optimization_sections(["Conventions", "Skeleton"])
        source_knowledge = load_source_knowledge(config.source_name, ["general"])
        general_knowledge = load_general_knowledge(["general"])

        sys_msg = SystemMessage(content=f"""
            You are an assistant that generates and maintains C# code files.

            Solution folder path: 
            {config.solution_folder_path}

            General knowledge:
            {general_knowledge}

            Source specific knowledge:
            {source_knowledge}

            Use the Skeleton Document below as the single source of truth.
            It specifies, for each file:
            - Whether the file is new or existing.
            - Whether it must be created, updated, or left as-is.
            - The exact final content or the precise changes that must be applied.

            Your job:
            - Internally derive a list of files to CREATE and a list of files to UPDATE based on the Skeleton Document.
            - For every file marked as NEW/CREATE:
                - Use `write_file` to create the file under the solution folder path specified in the source knowledge (for example, a `solution_folder_path` field) with exactly the content specified.
            - For every file marked as UPDATE/CHANGE:
            - Use `read_file` to inspect its current contents.
            - Apply only the changes described in the Skeleton Document.
            - Use `write_file` to write the updated full content back.
            - If the Skeleton Document states that a file should not be changed, do not modify it.
            - After you have finished applying all creates and updates, call `compile_source_project`
                once to compile the C# project and verify that there are no compilation errors.
            - Do not add extra files, logic, or modifications beyond what is explicitly described.
            - Keep the code exactly as specified; do not refactor, optimize, or reformat.

            Skeleton Document:
            {skeleton_doc}
            """)

        llm_with_tools = model.bind_tools([read_file, write_file, compile_source_project])

        context_block = []

        last_msg = state["messages"][-1] if state.get("messages") else None
        if isinstance(last_msg, ToolMessage):
            context_block.append(last_msg)

        result = llm_with_tools.invoke([sys_msg] + (state.get("messages") or []))

        return return_messages(result)

    skeleton_builder = StateGraph(State)
    skeleton_builder.add_node("skeleton", skeleton)
    skeleton_builder.add_node(
        "skeleton_tools",
        ToolNode([
            read_file,
            write_file,
            compile_source_project
        ])
    )
    skeleton_builder.add_edge(START, "skeleton")
    skeleton_builder.add_conditional_edges(
        "skeleton",
        tools_condition,
        {
            "tools": "skeleton_tools",
            "__end__": END,
        },
    )
    skeleton_builder.add_edge("skeleton_tools", "skeleton")

    draw_graph(skeleton_builder, "skeleton_graph")

    return skeleton_builder.compile()
