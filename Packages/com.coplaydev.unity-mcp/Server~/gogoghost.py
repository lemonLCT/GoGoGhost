# /// script
# requires-python = ">=3.11"
# dependencies = ["mcpforunityserver==9.6.8"]
# ///
"""Project-scoped entry point for the embedded GoGoGhost Unity bridge."""

import json
import os
from pathlib import Path
from typing import Literal

ROOT = Path(__file__).resolve().parents[3]
# The upstream server reads settings at import time. Never use the global registry.
os.environ["UNITY_MCP_STATUS_DIR"] = str(ROOT / ".ai-cache" / "unity-mcp")
os.environ["UNITY_MCP_DEFAULT_INSTANCE"] = (ROOT / "Assets").as_posix()
os.environ["UNITY_MCP_DISABLE_TELEMETRY"] = "1"
os.environ["UNITY_MCP_SKIP_STARTUP_CONNECT"] = "true"
os.environ["UNITY_MCP_TRANSPORT"] = "stdio"

from fastmcp import Context
from main import main
from mcp.types import ToolAnnotations
from models import MCPResponse
from services.registry import mcp_for_unity_tool
from services.tools import get_unity_instance_from_context
from transport.legacy.unity_connection import async_send_command_with_retry
from transport.unity_transport import send_with_unity_instance


@mcp_for_unity_tool(
    name="gogoghost_status",
    description="Verify this checkout, Unity session, embedded MCP package, last C# compiler diagnostics and test readiness.",
    annotations=ToolAnnotations(readOnlyHint=True),
)
async def gogoghost_status(ctx: Context) -> MCPResponse:
    instance = await get_unity_instance_from_context(ctx)
    reply = await send_with_unity_instance(
        async_send_command_with_retry, instance, "gogoghost_status", {}
    )
    # Legacy stdio returns an MCPResponse on disconnect and a dict on success.
    if isinstance(reply, MCPResponse):
        reply = reply.model_dump()
    if not reply.get("success"):
        detail = reply.get("error") or reply.get("message") or str(reply)
        return MCPResponse(success=False, error=f"Open {ROOT} in Unity and wait for the bridge. {detail}")
    data = reply["data"]
    if Path(data["projectRoot"]).resolve() != ROOT:
        return MCPResponse(success=False, message=f"Unexpected Unity project: {data['projectRoot']}")
    return MCPResponse(success=True, message="GoGoGhost Editor connected", data=data)


async def _project_command(ctx, name, **args):
    instance = await get_unity_instance_from_context(ctx)
    reply = await send_with_unity_instance(
        async_send_command_with_retry, instance, name, {"root": str(ROOT), **args}
    )
    if isinstance(reply, MCPResponse):
        return reply
    return MCPResponse(**reply)


@mcp_for_unity_tool(
    name="gogoghost_game_state",
    description="Read GoGoGhost scene, game state, player, weapon, waves, upgrades, panels, raycast-tested buttons and playtest errors.",
    annotations=ToolAnnotations(readOnlyHint=True),
)
async def gogoghost_game_state(ctx: Context) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_game_state")


@mcp_for_unity_tool(
    name="gogoghost_play_session",
    description="Start an isolated GoGoGhost playtest at MainMenuScene with a fresh uuid4().hex, or stop only that session. Use the PID from gogoghost_status.",
    annotations=ToolAnnotations(destructiveHint=False, openWorldHint=False),
)
async def gogoghost_play_session(ctx: Context, action: Literal["start", "stop"],
                                 pid: int, session: str) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_play_session", action=action, pid=pid, session=session)


@mcp_for_unity_tool(
    name="gogoghost_input",
    description="Apply one input in an owned session. Use game_state.nextSequence when idle. Move axes [-1,1], look deltas [-90,90], hold 1-60 frames, click by current clickable button ID, preview by generated panel key at the main menu. Verify effect via game_state.",
    annotations=ToolAnnotations(destructiveHint=False, openWorldHint=False),
)
async def gogoghost_input(ctx: Context, pid: int, session: str, sequence: int,
                          action: Literal["move", "look", "jump", "fire", "tab", "escape", "click", "preview"],
                          x: float = 0, y: float = 0, frames: int = 1, sprint: bool = False,
                          target: str = "") -> MCPResponse:
    return await _project_command(ctx, "gogoghost_input", pid=pid, session=session, sequence=sequence,
                               action=action, x=x, y=y, frames=frames, sprint=sprint, target=target)


@mcp_for_unity_tool(
    name="gogoghost_screenshot",
    description="Queue a Game View PNG in this playtest's .ai-cache directory. Verify the file after end of frame.",
    annotations=ToolAnnotations(destructiveHint=False, openWorldHint=False),
)
async def gogoghost_screenshot(ctx: Context, pid: int, session: str) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_screenshot", pid=pid, session=session)


def _payload(value: dict | None) -> str:
    # Preserve the case of the Unity serialized field names across the transport.
    return json.dumps(value or {}, ensure_ascii=False, allow_nan=False, sort_keys=True)


@mcp_for_unity_tool(
    name="gogoghost_ui",
    description="Inspect registered GoGoGhost panels (optional payload.key). Plan a batch of {panels:[{key,title,body,columns?:[{heading,body},{heading,body}],buttons:[{key,label,close}]}]}. Or plan {skin:{key,changes:[{path,color?,sprite?:{path,name?}}]}} on one regular panel. Apply the exact payload and reviewed digest. Recompile new panels, then inspect. Use PID from gogoghost_status.",
    annotations=ToolAnnotations(destructiveHint=True, openWorldHint=False, idempotentHint=False),
)
async def gogoghost_ui(ctx: Context, pid: int, action: Literal["inspect", "plan", "apply"],
                      payload: dict | None = None, digest: str = "") -> MCPResponse:
    return await _project_command(ctx, "gogoghost_ui", pid=pid, action=action,
                                  payload=_payload(payload), digest=digest)


@mcp_for_unity_tool(
    name="gogoghost_data",
    description="Query GoGoGhost item/card data by type, id or name, validate databases, plan {changes:[{type,id,cloneFrom?,set}]} or apply the same payload with its reviewed digest. Use PID from gogoghost_status.",
    annotations=ToolAnnotations(destructiveHint=True, openWorldHint=False, idempotentHint=False),
)
async def gogoghost_data(ctx: Context, pid: int, action: Literal["query", "validate", "plan", "apply"],
                        payload: dict | None = None, digest: str = "") -> MCPResponse:
    return await _project_command(ctx, "gogoghost_data", pid=pid, action=action,
                                  payload=_payload(payload), digest=digest)


@mcp_for_unity_tool(
    name="gogoghost_resources",
    description="Read-only GoGoGhost resource audit for Assets paths. Use dependents=true to include referencing scenes and prefabs. Checks prefab and scene references, shader and importer settings, Resources keys, sizes and duplicates. Use PID from gogoghost_status.",
    annotations=ToolAnnotations(readOnlyHint=True, openWorldHint=False),
)
async def gogoghost_resources(ctx: Context, pid: int, roots: list[str] | None = None,
                              dependents: bool = False) -> MCPResponse:
    payload = {"roots": roots} if roots is not None else {}
    if dependents:
        payload["dependents"] = True
    return await _project_command(ctx, "gogoghost_resources", pid=pid, action="scan", payload=_payload(payload))


@mcp_for_unity_tool(
    name="gogoghost_combat",
    description="Read-only GoGoGhost direct-hit simulation in Edit Mode. Use status PID. Payload: {target:{scene:'Scene_Demo'|'TestScene'} or {health,enemiesPerWave?,waves?,gapSeconds?},build:{weapon,cards?,damageMultiplier?,fireRateMultiplier?},hitChance?,limitSeconds?,trials?,seed?}. Weapon and cards are registered IDs. Simulated time excludes travel and player defense.",
    annotations=ToolAnnotations(readOnlyHint=True, openWorldHint=False),
)
async def gogoghost_combat(ctx: Context, pid: int, payload: dict) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_combat", pid=pid, action="simulate", payload=_payload(payload))


@mcp_for_unity_tool(
    name="gogoghost_balance",
    description="Compare 2-16 GoGoGhost builds under identical combat settings without writing assets. Use the combat payload replacing build with builds:[{label,weapon,cards?,set?},...]. First is baseline. Candidate set can override damage, shotsPerSecond, projectileCount, ammoCapacity, ammoCost. Optional goals:{minClearRate,minMedianSeconds,maxMedianSeconds,maxP95Seconds}.",
    annotations=ToolAnnotations(readOnlyHint=True, openWorldHint=False),
)
async def gogoghost_balance(ctx: Context, pid: int, payload: dict) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_balance", pid=pid, action="compare", payload=_payload(payload))


@mcp_for_unity_tool(
    name="gogoghost_performance",
    description="Profile a live owned GoGoGhost Scene_Demo playtest. Start once with next input sequence, workload idle or fire, 30-300 frames after 5-120 warmup frames. Read with the original sequence until complete. Editor frame times, ProfilerRecorder counters and observed combat events. Stop only your own playtest.",
    annotations=ToolAnnotations(destructiveHint=False, openWorldHint=False, idempotentHint=False),
)
async def gogoghost_performance(ctx: Context, pid: int, session: str, sequence: int,
                                action: Literal["start", "read"], workload: Literal["idle", "fire"] = "idle",
                                frames: int = 120, warmup: int = 30) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_performance", pid=pid, session=session,
                                  sequence=sequence, action=action, workload=workload, frames=frames, warmup=warmup)


@mcp_for_unity_tool(
    name="gogoghost_scenario",
    description="Place one live enemy in an owned Scene_Demo playtest. Use the next input sequence. Existing enemies are stunned for 90 game seconds. Distance from camera 4-30 m, horizontal offset ±0.45 m. Optional registered gun and card IDs. Exit the play session to discard.",
    annotations=ToolAnnotations(destructiveHint=False, openWorldHint=False, idempotentHint=False),
)
async def gogoghost_scenario(ctx: Context, pid: int, session: str, sequence: int, enemy: Literal["flying", "melee"],
                             distance: float = 12, offset: float = 0, weapon: str = "",
                             cards: list[str] | None = None) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_scenario", pid=pid, session=session, sequence=sequence,
                                  enemy=enemy, distance=distance, offset=offset, weapon=weapon, cards=cards or [])


@mcp_for_unity_tool(
    name="gogoghost_combat_trace",
    description="Observe up to 96 player projectiles, aim selection, target segment crossings, impacts, damage and death. Start with target enemy ID and next sequence. Read or stop with that original sequence. Does not fire.",
    annotations=ToolAnnotations(destructiveHint=False, openWorldHint=False, idempotentHint=False),
)
async def gogoghost_combat_trace(ctx: Context, pid: int, session: str, sequence: int,
                                 action: Literal["start", "read", "stop"], target: str = "") -> MCPResponse:
    return await _project_command(ctx, "gogoghost_combat_trace", pid=pid, session=session,
                                  sequence=sequence, action=action, target=target)


@mcp_for_unity_tool(
    name="gogoghost_animator",
    description="Inspect the active enemy Animator, first layer graph, current state and missing serialized driver bindings. Use enemy ID from owned game_state.",
    annotations=ToolAnnotations(readOnlyHint=True, openWorldHint=False),
)
async def gogoghost_animator(ctx: Context, pid: int, session: str, target: str) -> MCPResponse:
    return await _project_command(ctx, "gogoghost_animator", pid=pid, session=session, target=target)


if __name__ == "__main__":
    main()
