import argparse
import os

try:
    from colorama import Fore, Style, init
except Exception:  # pragma: no cover
    class _NoAnsi:
        def __getattr__(self, _name: str) -> str:
            return ""

    Fore = _NoAnsi()  # type: ignore
    Style = _NoAnsi()  # type: ignore

    def init(*_args: object, **_kwargs: object) -> None:
        return None
try:
    from dotenv import load_dotenv
except Exception:  # pragma: no cover
    def load_dotenv(*_args: object, **_kwargs: object) -> bool:
        return False

def _try_load_streamlit_secrets() -> dict[str, object] | None:
    try:
        import streamlit as st  # type: ignore
    except Exception:
        return None

    try:
        return dict(st.secrets)
    except Exception:
        return None


def _get_setting(
    key: str,
    *,
    secrets: dict[str, object] | None,
    required: bool = False,
    default: str | None = None,
) -> str | None:
    value = os.getenv(key)
    if value is not None and value != "":
        return value

    if secrets is not None and key in secrets:
        secret_value = secrets[key]
        if secret_value is None:
            return default
        return str(secret_value)

    if required:
        raise RuntimeError(
            f"Missing required setting '{key}'. Set it as an environment variable, put it in a .env file, "
            "or define it in .streamlit/secrets.toml."
        )

    return default


def main() -> None:
    parser = argparse.ArgumentParser(description="Integration Workflow Automation Agent (console runner)")
    parser.add_argument(
        "--source-name",
        "--provider",
        dest="source_name",
        default=os.getenv("SOURCE_NAME") or "Provider3",
        help="source_name (e.g., Provider3). Knowledge is loaded from knowledge/sources/<source_name.lower()>.",
    )
    parser.add_argument(
        "--solution",
        "--solution-folder-path",
        dest="solution_folder_path",
        default=os.getenv("SOLUTION_PATH"),
        help="Absolute path to the target .NET solution folder (same as SOLUTION_PATH env var).",
    )
    parser.add_argument(
        "--with-youth-optimization",
        action="store_true",
        help="Enable youth-optimization conventions (if supported by your flow).",
    )

    args = parser.parse_args()

    init(autoreset=True)

    load_dotenv()
    secrets = _try_load_streamlit_secrets()

    from Agent import Agent
    from common_types import Config

    os.environ["OPENAI_API_KEY"] = _get_setting(
        "OPENAI_API_KEY", secrets=secrets, required=True
    )

    # Optional settings (only set if present)
    for optional_key in [
        "LANGSMITH_TRACING",
        "LANGSMITH_ENDPOINT",
        "LANGSMITH_API_KEY",
        "LANGSMITH_PROJECT",
        "DB_NAME",
        "COMMON_MASTER_DB_NAME",
        "DB_HOST",
        "DB_USER",
        "DB_PASS",
        "DB_PORT",
    ]:
        optional_value = _get_setting(optional_key, secrets=secrets, required=False)
        if optional_value is not None:
            os.environ[optional_key] = optional_value

    solution_folder_path = (
        args.solution_folder_path
        or _get_setting("SOLUTION_PATH", secrets=secrets, required=True)
    )

    knowledge_folder = os.path.join("knowledge", "sources", args.source_name.lower())
    if not os.path.isdir(knowledge_folder):
        print(
            Fore.YELLOW
            + f"Warning: source knowledge folder not found: {knowledge_folder}"
            + Style.RESET_ALL
        )

    print(Fore.GREEN + f"Source: {args.source_name} (knowledge: {knowledge_folder})" + Style.RESET_ALL)
    print(
        Fore.GREEN
        + "Ask to generate code and press Enter. Type 'exit' to quit."
        + Style.RESET_ALL
    )

    config = Config(
        source_name=args.source_name,
        with_youth_optimization=args.with_youth_optimization,
        solution_folder_path=solution_folder_path,
    )

    agent = Agent(config=config)

    interrupt = False

    while True:
        user_input = input("You: ")
        if user_input.lower() == "exit":
            break

        if interrupt:
            results = agent.resume(user_input)
        else:
            results = agent.run(user_input)

        if results.get("__interrupt__", None):
            interrupt = True
            print("-" * 20)
            print(Fore.GREEN + "Interrupt occurred:" + Style.RESET_ALL)
            response = results["__interrupt__"][0].value
            print(response["message"])
            print()
            print(response["reason"].replace("\\n", "\n"))
        else:
            print("-" * 20)
            print(Fore.GREEN + "Agent completed" + Style.RESET_ALL)


if __name__ == "__main__":
    main()