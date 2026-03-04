import os
import sys
import subprocess
import xml.etree.ElementTree as ET
from typing import Optional


def _trace(line: str) -> None:
    out = sys.__stdout__ or sys.stdout
    out.write(f"{line}\n")
    out.flush()


def read_file(path: str) -> Optional[str]:
    """Read the full text content of a file at the given path.

    - Returns the file content as a string if the file exists and can be read.
    - Returns None if the file does not exist, is not a regular file, or cannot be read for any reason.
    - Never raises exceptions; always safe for the LLM to call on any path.
    """
    _trace(f"read_file invoked: {path}")
    if not os.path.exists(path) or not os.path.isfile(path):
        return None

    try:
        with open(path, "r", encoding="utf-8") as f:
            return f.read()
    except Exception:
        return None


def write_file(path: str, content: str) -> str:
    """Create or overwrite a text file at the given path.

    - Automatically creates any missing parent directories in the path.
    - Works for both new files and existing files (existing files are overwritten).
    """
    _trace(f"write_file invoked: {path}")
    dir_path = os.path.dirname(path)
    if dir_path:
        os.makedirs(dir_path, exist_ok=True)

    # newline="" ensures we write the content's newlines as-is
    # (avoids Windows "\r\r\n" issues when content already uses "\r\n").
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(content)

    return f"File created at {path}"


def copy_file(source_path: str, destination_path: str) -> str:
    """Copy a file from source_path to destination_path.

    - Automatically creates any missing parent directories in the destination path.
    - Overwrites the destination file if it already exists.
    - Never raises exceptions; all errors are reported in the returned string.
    """
    _trace(f"copy_file invoked: {source_path} -> {destination_path}")
    try:
        dir_path = os.path.dirname(destination_path)
        if dir_path:
            os.makedirs(dir_path, exist_ok=True)

        with open(source_path, "rb") as src_file:
            with open(destination_path, "wb") as dest_file:
                dest_file.write(src_file.read())

        return f"File copied from {source_path} to {destination_path}"
    except Exception as e:
        return f"Error copying file from {source_path} to {destination_path}: {e}"


def compile_source_project(project_path: str) -> str:
    """Build the C# source project at the provided project path.

    Behavior:
    - Uses the `project_path` argument directly (no path resolution or configuration lookup).
    - Runs `dotnet build` for that project.
    - Returns a short text summary stating whether the build succeeded or failed,
        followed by the compiler output.
    - Never raises exceptions; all errors are reported in the returned text.
    """
    _trace(f"compile_source_project invoked: {project_path}")
    try:
        result = subprocess.run(
            ["dotnet", "build", project_path, "-clp:ErrorsOnly"],
            capture_output=True,
            text=True,
        )

        success = result.returncode == 0
        status = "SUCCEEDED" if success else "FAILED"

        return (
            f"Build {status} for: {project_path}\n\n"
            f"STDOUT:\n{result.stdout}\n\nSTDERR:\n{result.stderr}"
        )
    except Exception as e:
        return f"Build FAILED. Project {project_path})\n\nError running dotnet build: {e}"


def run_project_tests(project_path: str) -> str:
    """Run C# project tests at the provided project path.

    Behavior:
    - Uses the `project_path` argument directly (no path resolution or configuration lookup).
    - Runs `dotnet test` for that project.
    - Uses `--no-build` to avoid rebuild noise (call compile_source_project first).
    - Writes a TRX report and returns only failed tests and reasons.
    - Returns a short text summary stating whether the test run succeeded or failed,
        followed by the test runner output.
    - Never raises exceptions; all errors are reported in the returned text.
    """
    _trace(f"run_project_tests invoked: {project_path}")
    try:
        results_dir = os.path.join(os.getcwd(), "TestResults")
        os.makedirs(results_dir, exist_ok=True)
        trx_file = os.path.join(results_dir, "last-test-results.trx")

        result = subprocess.run(
            [
                "dotnet",
                "test",
                project_path,
                "--no-build",
                "-v",
                "q",
                "--logger",
                f"trx;LogFileName={trx_file}",
                "--nologo",
            ],
            capture_output=True,
            text=True,
        )

        success = result.returncode == 0
        status = "SUCCEEDED" if success else "FAILED"

        if success:
            return (
                f"Test run {status} for: {project_path}\n\n"
                f"STDOUT:\n{result.stdout}\n\nSTDERR:\n{result.stderr}"
            )

        if os.path.exists(trx_file):
            try:
                tree = ET.parse(trx_file)
                root = tree.getroot()

                def _strip_ns(tag: str) -> str:
                    return tag.split("}", 1)[-1] if "}" in tag else tag

                failed_entries = []
                for elem in root.iter():
                    if _strip_ns(elem.tag) == "UnitTestResult" and elem.attrib.get("outcome") == "Failed":
                        test_name = elem.attrib.get("testName", "<unknown>")
                        message = None
                        stack = None

                        for child in elem.iter():
                            tag = _strip_ns(child.tag)
                            if tag == "Message" and child.text:
                                message = child.text.strip()
                            elif tag == "StackTrace" and child.text:
                                stack = child.text.strip()

                        failed_entries.append((test_name, message, stack))

                if failed_entries:
                    lines = [f"Test run {status} for: {project_path}", "", "Failures:"]
                    for name, message, stack in failed_entries:
                        lines.append(f"- {name}")
                        if message:
                            lines.append(f"  Message: {message}")
                        if stack:
                            lines.append("  StackTrace:")
                            lines.append(f"    {stack.replace(os.linesep, os.linesep + '    ')}")
                        lines.append("")
                    return "\n".join(lines).rstrip()
            except Exception:
                pass

        return (
            f"Test run {status} for: {project_path}\n\n"
            f"STDOUT:\n{result.stdout}\n\nSTDERR:\n{result.stderr}"
        )
    except Exception as e:
        return f"Test run FAILED. Project {project_path})\n\nError running dotnet test: {e}"
