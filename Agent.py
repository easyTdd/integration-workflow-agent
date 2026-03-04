from langchain_openai import ChatOpenAI
from langchain_core.messages import HumanMessage, SystemMessage, AnyMessage
from langchain_core.documents import Document
from langchain_core.runnables import RunnableConfig
from langgraph.graph import START, END, StateGraph
from langgraph.prebuilt import ToolNode, tools_condition
from langgraph.checkpoint.memory import MemorySaver
from langgraph.types import Send, Overwrite, interrupt, Command
from langgraph.graph.message import REMOVE_ALL_MESSAGES
from typing import Literal, Optional, TypedDict, Any, Dict, Iterable
import operator
from dotnet_types_explorer_mcp import get_dotnet_types_explorer_tools_sync
from common_types import State, Config
from helpers import draw_graph
    
from step_1_skeleton_subgraph import build_skeleton_subgraph
from step_2_all_offers_response_converter_subgraph import build_all_offers_response_converter_subgraph
from step_3_all_offers_parameter_converter_subgraph import build_all_offers_parameter_converter_subgraph
from step_4_all_offers_flow_subgraph import build_all_offers_flow_subgraph
from step_5_itinerary_offer_container_converter_subgraph import build_itinerary_offer_container_converter_subgraph
from step_6_offer_details_flow_subgraph import build_offer_details_flow_subgraph

class Agent:
    def __init__(self, config: Config):
        self.config = config
        self.dotnet_mcp_tools = get_dotnet_types_explorer_tools_sync()
        self.model = ChatOpenAI(
            model="gpt-5.2", 
            reasoning={"effort":"medium"},
            use_responses_api=True,
            output_version="responses/v1"
        )
        
        self.graph = self.__build_graph()
    
    def __build_graph(self):

        skeleton_subgraph = build_skeleton_subgraph(
            self.config, 
            self.model
        )

        all_offers_response_converter_subgraph = build_all_offers_response_converter_subgraph(
            self.config, 
            self.model, 
            self.dotnet_mcp_tools
        )

        all_offers_parameter_converter_subgraph = build_all_offers_parameter_converter_subgraph(
            self.config,
            self.model,
            self.dotnet_mcp_tools,
        )

        all_offers_flow_subgraph = build_all_offers_flow_subgraph(
            self.config,
            self.model,
            self.dotnet_mcp_tools,
        )
        
        itinerary_offer_container_converter_subgraph = build_itinerary_offer_container_converter_subgraph(
            self.config,
            self.model,
            self.dotnet_mcp_tools,
        )
        
        offer_details_flow_subgraph = build_offer_details_flow_subgraph(
            self.config,
            self.model,
            self.dotnet_mcp_tools
        )

        builder = StateGraph(State)

        builder.add_node("skeleton", skeleton_subgraph)

        builder.add_node(
            "all_offers_response_converter",
            all_offers_response_converter_subgraph
        )
        
        builder.add_node(
            "all_offers_flow",
            all_offers_flow_subgraph
        )

        builder.add_node(
            "all_offers_parameter_converter",
            all_offers_parameter_converter_subgraph
        )

        builder.add_node(
            "itinerary_offer_container_converter",
            itinerary_offer_container_converter_subgraph
        )

        builder.add_node(
            "offer_details_flow",
            offer_details_flow_subgraph
        )

        # Define edges: these determine how the control flow moves
        
        builder.add_edge(START, "skeleton")
        builder.add_edge("skeleton", "all_offers_response_converter")
        builder.add_edge("all_offers_response_converter", "all_offers_flow")
        builder.add_edge("all_offers_flow", "all_offers_parameter_converter")
        builder.add_edge("all_offers_parameter_converter", "itinerary_offer_container_converter")
        builder.add_edge("itinerary_offer_container_converter", "offer_details_flow")
        builder.add_edge("offer_details_flow", END)

        draw_graph(builder, "main_graph")

        builder2 = StateGraph(State)
        builder2.add_node("offer_details_flow", skeleton_subgraph)
        builder2.add_edge(START, "offer_details_flow")
        builder2.add_edge("offer_details_flow", END)

        graph = builder.compile(checkpointer=MemorySaver())

        return graph

    def run(
            self, 
            user_input: str, 
            thread_id: str = "1"):
        
        config = RunnableConfig(configurable={
            "thread_id": thread_id,
            "app_config": self.config
        })

        return self.graph.invoke({"messages": [HumanMessage(content=user_input)]}, config)

    def resume(self, user_input: str, thread_id: str = "1"):
        config = RunnableConfig(configurable={
            "thread_id": thread_id,
            "app_config": self.config
        })

        return self.graph.invoke(
            Command(resume=user_input), config)

