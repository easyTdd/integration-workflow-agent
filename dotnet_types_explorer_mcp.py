import asyncio
import os
import sys
from typing import Any, Iterable, List

from langchain_mcp_adapters.client import MultiServerMCPClient
from langchain_core.tools import StructuredTool


def create_dotnet_types_explorer_mcp_client():
    return MultiServerMCPClient(
        {
            "dotnet": {
                "transport": "stdio",
                "command": r"C:\DotNetMetadataMcpServer\DotNetMetadataMcpServer\bin\Release\net9.0\DotNetMetadataMcpServer.exe",
                "args": [
                    "--homeEnvVariable",
                    "USERPROFILE"
                ]
            }
        }
    )


def get_dotnet_types_explorer_tools_sync():
    client = create_dotnet_types_explorer_mcp_client()

    async def _impl():
        return await client.get_tools()

    try:
        asyncio.get_running_loop()
        raise RuntimeError(
            "Cannot call get_tools synchronously from a running event loop."
        )
    except RuntimeError as ex:
        if "Cannot call" in str(ex):
            raise

    async_tools = asyncio.run(_impl())
    return _wrap_async_tools_sync(async_tools)


def _wrap_async_tools_sync(async_tools: Iterable[Any]) -> List[StructuredTool]:
    wrapped: List[StructuredTool] = []

    for async_tool in async_tools:
        name = getattr(async_tool, "name", "mcp_tool")
        description = getattr(async_tool, "description", "") or ""
        args_schema = getattr(async_tool, "args_schema", None)

        def _make_sync_fn(tool, tool_name: str):

            def _sync_fn(**kwargs):
                try:
                    asyncio.get_running_loop()
                    raise RuntimeError(
                        "Cannot run MCP tool synchronously from a running event loop."
                    )
                except RuntimeError as ex:
                    if "Cannot run" in str(ex):
                        raise
                try:
                    
                    out = sys.__stdout__ or sys.stdout
                    out.write(f"{tool_name} call. args: {kwargs}\n")
                    out.flush()
                    return asyncio.run(tool.ainvoke(kwargs))
                except Exception as exc:
                    return f"ERROR invoking {tool_name}: {exc}"

            return _sync_fn

        sync_fn = _make_sync_fn(async_tool, name)

        wrapped.append(
            StructuredTool.from_function(
                name=name,
                description=description,
                func=sync_fn,
                args_schema=args_schema,
            )
        )

    return wrapped