from langgraph.graph import MessagesState
from langgraph.graph.message import add_messages
from pydantic import BaseModel
from typing import Annotated, Any


class PrerequisitesState(BaseModel):
    ok: bool
    not_ok_reason: str | None = None

class State(MessagesState):
    all_messages: Annotated[list[Any], add_messages]
    offer_details_flow_prerequisites_state: PrerequisitesState
    all_offers_flow_response_converter_prerequisites_state: PrerequisitesState

class Config(BaseModel):
    source_name: str
    with_youth_optimization: bool
    solution_folder_path: str
