import os
import re
from typing import Iterable, Optional

import yaml
from langchain_core.messages import AIMessage
from langchain.messages import RemoveMessage
from langgraph.graph.message import REMOVE_ALL_MESSAGES


_HEADING_RE = re.compile(r"^(#{1,6})\s+(.*?)\s*(?:#+\s*)?$")


def load_source_knowledge(source_name: str, sections: Iterable[str]) -> str:
    """
    Load only the given top-level sections from a YAML file.

    :param source_name: Source/provider name used to locate the specifics file.
    :param sections: Iterable of section names (top-level keys) to return.
    :return: YAML string containing only the requested sections that exist in the file.
    """
    file_path = os.path.join(
        "knowledge", "sources", source_name.lower(), "specifics.yaml"
    )

    if not os.path.exists(file_path):
        raise FileNotFoundError(f"YAML file not found: {file_path}")

    with open(file_path, "r", encoding="utf-8") as f:
        data = yaml.safe_load(f) or {}

    if not isinstance(data, dict):
        raise ValueError(f"YAML root must be a mapping, got {type(data)}")

    requested = set(sections)
    filtered = {key: value for key, value in data.items() if key in requested}
    return yaml.safe_dump(filtered, sort_keys=False, allow_unicode=True)


def load_general_knowledge(sections: Iterable[str]) -> str:
    """
    Load only the given top-level sections from a YAML file.

    :param sections: Iterable of section names (top-level keys) to return.
    :return: YAML string containing only the requested sections that exist in the file.
    """
    file_path = os.path.join("knowledge", "general.yaml")

    if not os.path.exists(file_path):
        raise FileNotFoundError(f"YAML file not found: {file_path}")

    with open(file_path, "r", encoding="utf-8") as f:
        data = yaml.safe_load(f) or {}

    if not isinstance(data, dict):
        raise ValueError(f"YAML root must be a mapping, got {type(data)}")

    requested = set(sections)
    filtered = {key: value for key, value in data.items() if key in requested}
    return yaml.safe_dump(filtered, sort_keys=False, allow_unicode=True)


def read_knowledge(file: str) -> Optional[str]:
    """
    Read the content of any file from the source's knowledge directory.

    :param file: Relative path to the file within the source knowledge folder.
    :return: Content of the file as a string, or None if the file does not exist.
    """
    file_path = os.path.join("knowledge", file)

    if not os.path.exists(file_path) or not os.path.isfile(file_path):
        return None

    with open(file_path, "r", encoding="utf-8") as f:
        return f.read()


def extract_general_optimization_sections(section_names: Iterable[str]) -> str:
    """
    Read knowledge/optimization_flow.md and return only the requested sections.

    Example:
        extract_general_optimization_sections(["Skeleton"])
        extract_general_optimization_sections(["Intro", "Skeleton"])
    """
    # Adjust base_dir if you run this from a different working directory
    base_dir = os.path.dirname(__file__)
    skeleton_path = os.path.join(base_dir, "knowledge", "optimization_flow.md")

    with open(skeleton_path, "r", encoding="utf-8") as f:
        markdown = f.read()

    requested = {name.strip().lower() for name in section_names}
    lines = markdown.splitlines()
    output_lines: list[str] = []

    current_level: int | None = None
    current_is_selected = False

    for line in lines:
        m = _HEADING_RE.match(line)
        if m:
            level = len(m.group(1))
            heading_text = m.group(2).strip()
            heading_key = heading_text.lower()

            if current_is_selected and current_level is not None and level <= current_level:
                current_is_selected = False
                current_level = None

            if heading_key in requested:
                current_is_selected = True
                current_level = level

            if current_is_selected:
                output_lines.append(line)
        else:
            if current_is_selected:
                output_lines.append(line)

    return "\n".join(output_lines)


def return_messages(result):
    if isinstance(result, AIMessage) and getattr(result, "tool_calls", None):
        return {
            "messages": [result],
            "all_messages": [result]
        }

    return {
        "messages": [RemoveMessage(id=REMOVE_ALL_MESSAGES)] + [AIMessage(content="")],
        "all_messages": [result]
    }

def draw_graph(builder, name: str):
    png_bytes = builder.compile().get_graph().draw_mermaid_png()

    # Write to file
    with open(f"docs/{name}.png", "wb") as f:
        f.write(png_bytes)

