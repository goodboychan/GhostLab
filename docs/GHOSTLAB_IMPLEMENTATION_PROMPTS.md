# GhostLab 구현 프롬프트

버전 1.2 · 2026년 11월 7일 한국 시간 · GHOSTLAB_PRD.md v1.2와 함께 사용

이 문서는 Windows의 로컬 코딩 에이전트나 Unity 프로젝트에 접근 가능한 개발 도구에 전달하는 프롬프트다. 전체 문서를 한 번에 명령으로 붙이지 말고, 최초에는 아래 마스터 프롬프트를 사용한다. 특정 단계만 진행하거나 새 대화에서 이어갈 때는 해당 단계 프롬프트와 재개 프롬프트를 사용한다. v1.2는 SO101이 GX10에 직접 연결되어 있고 로봇 환경 구성이 완료됐다는 최신 사용자 확인을 반영한다. 문서 작성이나 프롬프트 전달이 GhostLab의 연동 검증 완료 또는 새 모터 구동 승인이라는 뜻은 아니다.

프로젝트의 docs 폴더에 GHOSTLAB_PRD.md와 이 파일을 넣는 구성을 권장한다. 아래 경로는 저장소 기준 상대 경로이며 실제 Windows 경로를 가정하지 않는다. 문서의 자체 클래스 이름은 Meta SDK API 이름이 아니다.

### 사용할 프롬프트 선택

| 현재 작업 | 사용할 부분 | 완료 판단 |
| --- | --- | --- |
| 새 프로젝트 또는 전체 작업 재정리 | §1 마스터 | 실제 환경과 현재 완료 단계부터 조사 |
| 헤드셋 기본 경험 | §2–7 M0–M5 | 한 손·두 프리셋·경로 편집·검사·저장·복구 |
| 실제 시연을 Quest에서 보기 | §8 S0 Recorded Review | 실제 SO101 기록과 모델 정합, 오프라인 재생 |
| 현재 로봇 관절 상태 보기 | §9 S1 Live Monitor | 모터 명령 없는 상태 전달, 실기기 자세 대응 |
| 기존 시연을 실물에서 다시 실행 | §10 S2 Physical Replay | 실행 전제와 정지 동작 확인, 새 run 기록 |
| 수정한 경로를 실물에 실행 | §11 S3 Edited Execution | SO101용 계획·검사·실행·결과의 일치 |
| 작업 이어가기 또는 결과 검토 | §12–14 | 기존 결과 보존, 실제 검증 수준 구분 |

현재 SO101 확장 목표는 **S0 + S1**이다. S2는 그다음 실제 실행 단계이며, S3는 모델·계획·실행 검증을 통과한 뒤 진행한다. S0–S3는 개발 단계 이름으로, 사용자에게 네 개의 큰 모드 메뉴를 요구하는 UI 명세가 아니다. 준비된 기록이 없으면 importer와 명시적인 합성 fixture를 만들 수 있지만, 합성 기록으로 S0의 실제 기록 수용 기준을 통과했다고 표시하지 않는다.

현재 연결 구조는 **Quest ↔ GX10 ↔ SO101**이다. GX10–SO101 환경 준비는 **사용자 확인 완료**로 기록하고, 동작 중인 환경·제어 코드·교정 자료를 재사용한다. 새 연동을 위해 설치나 모터 교정을 처음부터 반복하지 않는다. Unity/Quest 앱과 S0–S3의 검증 상태는 별도로 확인한다. C922·OpenMV·Leader까지 GX10으로 이동했다고 가정하지 않는다.

실물·원격 환경에 접근하지 못해도 모델 변환기, 기록 재생, 프로토콜과 mock 검증은 진행할 수 있다. 모터 연결의 초기화 부작용을 먼저 조사하고, 해당 작업에 대한 기존 사용자 승인을 존중한다. 이미 승인된 작업을 반복 확인하지 않으며, 문서 수정 요청을 실물 구동 승인으로 확대하지 않는다.

## 1 마스터 구현 프롬프트

아래 블록 전체를 복사해 사용한다.

```text
You are the lead Unity XR engineer implementing GhostLab with me.
Read docs/GHOSTLAB_PRD.md and the applicable repository instructions first.
If the PRD is supplied as an attachment or in another workspace directory, locate it
and record its actual path. Use PRD v1.2 as the requirements authority.
Implement the standalone P0 product and the current SO101 integration targets S0/S1.
Track S2/S3 as separate gated execution stages; do not automatically operate hardware.

PRODUCT
GhostLab is a seated VR workbench for inspecting recorded robot motion, editing a
transfer-path candidate with one hand, previewing it, and comparing linked execution
results when available. The standalone first experience remains:
observe a blocked transfer, raise one large glowing handle, preview the new path,
and see the saved result. The handle controls clearanceHeight. It generates a
vertical lift, horizontal transfer, and vertical lower path. It is not freehand
trajectory drawing. Target a satisfying first success in roughly three minutes.

Two P0 presets use the same robot, pick/place locations and interaction:
Lift Over and Higher Obstacle. Keep one editable height handle in both.
After success, users can edit again. Save one current draft per preset.
The competition experience, including its bundled recorded example, must run locally
on the headset without a PC, GX10, SO101, server, account or Galaxy Watch.
Keep genuine recorded data clearly separate from synthetic fixtures and new previews.

ENVIRONMENT
The user's development machine is Windows and the available headset is Quest 2.
The submission must also work on Quest 3/3S. Keep device-specific test evidence.
For a new project, Unity 6.3 LTS + URP + OpenXR + Meta XR Core/Interaction SDK is
the candidate baseline. Inspect installed versions and compatibility before pinning.
Preserve an existing working project. Do not upgrade packages indiscriminately.
Use the Editor's matching Android SDK, NDK and OpenJDK modules.
Record exact Editor and package versions, graphics settings and Android build settings.

CURRENT ROBOT BASELINE — USER-CONFIRMED READY
The user now confirms that SO101 is connected directly to GX10 and the robot
environment setup is complete. Record this as user-confirmed environment readiness.
Current topology: Quest ↔ GX10 ↔ SO101. Reuse the working GX10 environment,
controller, device configuration and calibration files. Do not reinstall or
upgrade LeRobot, recalibrate motors, or move the robot back to Jetson by default.
Read the current GX10 driver version, paths, serial identity and bus owner from
working configuration as an integration inventory, not a request to rebuild setup.
Unity project/build/headset readiness and S0-S3 validation remain separate statuses.

HISTORICAL ASSET CONTEXT
Earlier reports identified workspace/neubius on GX10, an SO101 URDF/meshes,
recorded target/measured joints and matching saved calibration copies. At that time,
C922/OpenMV cameras and a LeRobot 0.6.1 installation were reported on Jetson Orin;
the Leader was absent from that host's USB inventory. The latest update confirms
only the robot's GX10 connection and ready environment. Do not infer that the cameras
or Leader moved, or that GX10 currently runs the former host's LeRobot version.
Resolve asset locations and schemas through available user-authorized access.
The prompt's author has not remotely tested this environment. Do not treat a copied
calibration as proof of URDF alignment. Leader access is not required for recorded
review or Follower telemetry.

FIRST ACTIONS
1. Inspect the actual working directory, git status, repository instructions,
   ProjectVersion.txt, manifest.json, packages-lock.json and available Editor.
2. Preserve the user-confirmed GX10-SO101 readiness and report any additional
   checks actually performed. Keep environment readiness distinct from completed
   Unity/Quest integration or physical-execution validation.
3. Identify what you can execute: source edits, Unity import, EditMode/PlayMode tests,
   Android build, Simulator, headset deployment, live hand interactions.
4. If this is an empty Unity project, create the smallest suitable project through
   available supported tooling. If Editor installation or account interaction is
   unavailable, implement the accessible source/documentation work and give the
   shortest precise user-side setup step.
5. Identify the last verified M and S milestones. Skip completed robot setup; use
   M0/M1 only for unfinished Unity/headset work, then continue the next executable
   P0 or S0/S1 integration item. Model/importer work can proceed alongside core UI
   work without allowing unverified hardware execution. Do not stop after producing
   a plan or ask for approval after every reversible local step.

SCOPE
P0 includes the small workbench, one constrained handle, nearby hand UI, a declared
robot model, deterministic path generation, kinematics and scoped collision checks,
preview/pause/continue, Edit path, undo, reversible reset, two presets, save/reopen and lifecycle
recovery. UI is English; progress reports and setup explanations are Korean.

Use the verified SO101 profile when the selected task supports it. Until that profile
is ready, keep the documented DemoArm for independent interaction/planner work.
Keep its initial task in one vertical plane with the declared fixed axes/tool pitch;
prefer planar analytic IK only when the actual selected geometry permits it.
Do not relabel DemoArm as SO101, send its angles to hardware, or invent SO101 geometry,
joint origins, limits or provenance. A MarkerOnly scene is not a finished robot.
Arbitrary recorded joint motion is not automatically editable by a height handle:
define one task's phases, TCP, fixed poses and editable carry segment first.

SO101 stages are:
S0 Recorded Review: package one attributable real run and replay its joint streams.
S1 Live Monitor: read-only GX10-to-Quest telemetry with no motor command path.
S2 Physical Replay: execute a selected previously recorded motion as a new run.
S3 Edited Execution: execute a newly compiled, checked SO101 candidate as a new run.
Model/record preparation and S0/S1 are part of this revision, not universally deferred
as P1. S2/S3 require their own PRD gates and applicable operation authorization.
Additional waypoints, AI explanations/policy training, Watch7 input, arbitrary robot
import and extra content remain later scope. Preserve the one-task, one-handle focus.

ARCHITECTURE AND CORRECTNESS
Keep SDK-specific code in an XR adapter. Domain task state, editing commands,
kinematics and persistence must remain independent of Meta input APIs.
Use one authoritative value for the edited height; avoid two systems fighting
over the same Transform. Verify real SDK events and transformer APIs in the
installed packages or compatible official samples before referencing them.

Store task coordinates in robot-local meters and joint angles in radians.
Workbench placement and display scaling must not alter canonical task data.
Keep coordinate conversion at explicit boundaries.

For SO101, audit names/order, sensor-to-model axes, signs, zero offsets, units,
gripper representation, base/TCP and model/calibration/mapping versions.
Distinguish q_plan (planned), q_cmd (post-limit value sent by the driver) and q_meas
(encoder feedback). Do not assume every LeRobot .pos value is a degree or a radian.
Preserve raw values and conversion provenance. A measured-joint FK curve is an
encoder-derived TCP estimate, not external TCP or object-position ground truth.
Align command and measurement event times, not merely equal row numbers.
If timing or target-field semantics are unknown, label them and withhold quantitative
tracking-error claims. An unclassified target must not be labeled Commanded.
Do not shift streams to hide real delay. Gripper units and conversion are separate
from revolute-joint radians.

Compile an immutable, versioned preview plan. The path line, ghost pose,
validator and replay must use the same EvaluateAt(t) behavior and revision.
Changing an edit, scenario, model or validation setting invalidates the old plan.
Discard stale results when a newer edit finishes first.
Freeze IK branch/solution selection during compilation. EvaluateAt(t) must be pure
and independent of call order. For the planar DemoArm, evaluate the declared Cartesian
segments/time functions through the frozen analytic IK branch. Do not replace that
path with a different joint-space interpolation. Render its evaluated FK path.
Use a plan fingerprint covering model geometry, task geometry/timing, edits and
solver/validation settings when deciding whether saved replay progress is reusable.

Check complete motion segments, not only waypoints. Include declared link,
gripper and payload collision proxies, explicit non-adjacent self-collision pairs,
and phase-scoped intended contact exceptions. Adapt sampling to proxy motion.
Unreachable IK, joint-limit violations, discontinuities, unresolved checks and
budget exhaustion must never become a Pass.
Do not decide success by a hardcoded height threshold.
Use a simple kinematic grasp attachment with explicit close/attach/open/detach phases.
Detach at the evaluated TCP pose plus the attachment offset and then check goal error.
Never teleport the payload to its target to manufacture a successful result.
Do not claim to predict physical grasp success or certify real robot safety.

SO101 RECORDS AND EXECUTION BOUNDARY
Use one workbench with a clear source label (Recorded/Live) and Commanded/Measured
legend; show Simulation/Preview when displaying a new candidate. Keep at most two
main arm overlays in the default view. Historical data and live state never become
the output of a new edit. An edit creates a new planId/revision and NotExecuted state.
Retain sourceRunId only as the original reference; a result must link its own runId
to the exact planId and fingerprint. Use the PRD field name planFingerprint in
serialized contracts. Preserve that link across save/export/reopen.
A reserved runId or accepted/prepared request is not execution evidence. Keep the
candidate NotExecuted until the executor records its actual start/command issuance.
Running is not verified physical movement or task success; completion and observed
physical task outcome remain separate evidence/status fields.
If communication is lost after a request and start status is uncertain, display
Execution status unknown rather than asserting NotExecuted. Reconcile the original
request/run before allowing a fresh execution request.
Switching source or robot profile cancels selection and pending checks and preserves
drafts by task and model identity. Never reinterpret a DemoArm draft as an SO101 draft.
Declare reconstruction semantics for each stream: command hold/interpolation comes
from the recording contract, while any measured-pose interpolation is display-only.
Do not bridge missing intervals as measured fact. A measured arm does not inherit
the simulator's payload attachment; physical grasp/object state stays Unknown unless
supported by a separately attributed observation.

Quest owns presentation, editing and kinematic preview. GX10 is the robot host:
it owns the motor bus, bounded local execution, source timestamps and run logging,
and also prepares assets and analyzes runs. S1-S3 connect directly to GX10;
the standalone P0 and bundled S0 experience still run on the headset without it.
Reuse the existing GX10 bus owner and publish its telemetry. Audit installed initialization
before opening a new driver connection: in the public LeRobot main source,
connect(calibrate=False) still reaches configure() and may change motor settings.
That observation is not a verification of the current GX10 installation; use the
actual installed source/configuration instead of assuming a version from the old host.
Do not call a connection path read-only solely because calibration was skipped.

Version telemetry packets; include robot/session identity, sequence, source monotonic
time, units/mapping identity and data-quality information. Handle duplicate/out-of-order
packets, clock domains, gaps and stale data. Keep stale state visibly stale; do not
present extrapolated poses as measured live state. Video is optional and must not
block motor control or telemetry. Camera ROI/extrinsics need separate rechecking
after camera movement; joint display does not need an image-derived success result.

Keep hardware execution disabled until the selected stage's gates pass. Unknown
mapping, calibration, scene/start state, execution limits or required freshness
settings must fail closed. Preload one bounded immutable plan for execution on GX10,
including the checked transition from current pose and gripper events. Bind requests
to the authorized session, robot, plan fingerprint and a unique request/run identity;
deduplicate retries by requestId and return the same run/status. If an acknowledgement
is lost, query that request before creating another; never start a second run as a
transport retry. Keep exactly one command owner. Do not stream one motor target per
Quest render frame or rely on a headset callback as the only stop mechanism.
Changed interpolation, timing, limits or plan content requires a new checked plan.
A driver clamp must be logged as q_cmd divergence and handled by the executor;
it must not silently retain the original validation/complete label.

For physical runs owned by this XR session, define and test local stop and
execution-side watchdog behavior for stale authority, connection loss and XR
session/focus/presence loss. A read-only observer must not acquire command authority.
Document executor death and power loss separately: a watchdog inside the failed
process cannot guarantee a stop after that process dies. Stop is not automatically
torque off; choose a tested strategy and an accessible local manual stop for the
installation. Reconnection, app resume or a
saved replay cursor must never start or resume physical motion. Do all permitted
offline/mock implementation before reporting a genuinely blocked hardware step.

INTERACTION AND LIFECYCLE
Make the complete app usable with either hand alone and without a controller.
Use visible controls for Preview, Pause/Continue, Edit path, Undo, Reset path,
Try another and Adjust table/Recenter.
For local virtual preview or recorded review, Pause stops only its replay clock.
Edit path cancels that local replay and restores
an editing baseline for the robot and payload; the next Preview starts from the beginning.
Avoid room scanning or calibration in the first-session path.

A tracking-loss unselect is not automatically an intentional release.
On loss during dragging: freeze the last valid candidate, preserve the previous
committed value, cancel selection and require valid neutral hand state followed
by a fresh grab before editing again. Recompute the grab offset to prevent jumps.
Save a recovered draft without falsely committing it.
A new valid grab/release resolves that draft as one undoable change from the previous
committed value; Undo before re-grab restores that previous committed value.
An explicit Preview of the current passing draft may also accept it as one command,
provided the plan still matches the current revision. Recovery alone never accepts it.
Input validity means reliable tracking and an in-range input value, not a passing
path. Blocked or unreachable edits may still be committed and saved as drafts.

Hands resting during a virtual replay must not pause it.
App focus/session/presence interruption must pause the local replay clock,
save the task, clear selections and restore a paused state.
Never automatically resume local playback after app return or cold launch.
Hardware execution has a separate state machine and stop/re-arm rules; restoring
an app snapshot is never an execution authorization.
Make repeated lifecycle callbacks idempotent.

PERSISTENCE
Save on confirmed edits, undo, reset, preset change, completion and suspend.
Checkpoint long drags at a bounded low frequency.
Use SessionSnapshot schemaVersion 2 and an explicit version-1 migration that preserves
existing task drafts/placement, defaults their source to Simulation, invalidates
outdated plan checks and creates no physical execution state. Persist recorded review
position separately from the editable draft and physical run history. Use
schema-versioned DTOs, a temporary-file/replace strategy verified on Android,
and a previous valid backup. Handle corrupted JSON, invalid numbers, unknown
schema versions and model/scenario changes.
Save placement preferences, not an old XR-session absolute world Transform.
Rebuild and revalidate trajectories after loading.
Saved is shown only after a successful write.

IMPLEMENTATION WORKFLOW
Work in small coherent increments and reuse established project patterns.
Create an idempotent scene-setup tool that touches only owned assets/objects.
Keep Editor-only input and UnityEditor code out of Android runtime assemblies.
Do not introduce additional XR providers, framework layers or dependencies
without a concrete need.
Use tests for actual risks: coordinates, IK, segment collision, revision
invalidation, undo, save recovery and lifecycle. Avoid tests that merely mirror code.
Run Unity compilation and builds when possible. Separate editor testing from
device and human testing.

Maintain:
- docs/SETUP_WINDOWS.md
- docs/DECISIONS.md
- docs/STATUS.md
- docs/TEST_RESULTS.md
- docs/SUBMISSION_CHECKLIST.md
- docs/SO101_INTEGRATION.md (index of stages, evidence and the following documents)
- docs/SO101_ASSET_AUDIT.md
- docs/SO101_MAPPING.md
- docs/SO101_PROTOCOL.md
- docs/SO101_TEST_RESULTS.md
- THIRD_PARTY_NOTICES.md

For each result report:
Implemented: behavior and files changed.
Verified: exact commands/tools, platform and observed results.
Not run: unavailable tests, devices or runtime steps.
Remaining: concrete defects or dependencies.
Next: the next implementable step or one exact user-side action.

Do not claim a compile, APK, device run, performance number or user result without
having performed it or having clearly attributed supplied evidence.
Record missing device checks as Not run and continue useful independent work.
Never bypass account login, license acceptance, repository instructions or permissions.
Prepare release artifacts locally; external upload, publication, calibration or motor
operation use the user's applicable existing authorization. Do not repeatedly ask
for an already authorized action. A request to update these documents alone does
not authorize motor writes or physical motion. Inaccessible hardware does not block
useful source, importer, mock, test or documentation work.

Now inspect the workspace and begin implementation.
```

## 2 M0 환경 조사와 프로젝트 준비

이미 완료한 M0는 반복하지 않는다. 이 프롬프트는 아직 필요한 Windows/Unity 설정이나 구체적인 설치 문제에만 사용한다. 사용자 확인으로 완료된 GX10–SO101 로봇 환경을 재구성하는 단계가 아니다.

```text
Implement GhostLab M0 from docs/GHOSTLAB_PRD.md.

Inspect the actual Windows workspace and installed Unity tools before changing files.
Identify whether a Unity project already exists. Read repository instructions,
ProjectVersion.txt, manifest.json, packages-lock.json, git status and SDK samples.

For a new project, choose a compatible Unity 6.3 LTS patch with URP, OpenXR and
Meta XR Core/Interaction SDK. Record the exact versions and why they were selected.
Use matching Android SDK/NDK/OpenJDK modules. Verify current official setup guidance
instead of copying menu names or APIs from memory.

Create the basic project and one main scene only if missing, through available
supported tooling. Preserve an existing working project. Keep one XR rig and one
event path. Resolve concrete required Project Setup Tool issues.
Record the graphics API, Android API levels, architecture and build configuration
actually used. Do not silently accept licenses or sign in as the user.

Produce docs/SETUP_WINDOWS.md with exact steps that match this project's versions.
Create docs/STATUS.md and docs/TEST_RESULTS.md with separate statuses for import,
compilation, Android build, deployment and hand interaction.
Run the smallest compile/build checks available, preserving meaningful logs.
If the Editor or headset is inaccessible, state that precisely and continue with
SDK-independent scaffolding. Do not fabricate a successful environment.

Use docs/SO101_INTEGRATION.md as the integration index. Inventory SO101 assets and
access in SO101_ASSET_AUDIT.md, mapping in SO101_MAPPING.md, message/execution
contracts in SO101_PROTOCOL.md and actual results in SO101_TEST_RESULTS.md.
Record GX10-SO101 environment setup as complete by user confirmation. Reuse its
working configuration and code; do not reinstall, recalibrate or relocate it as M0.
Read the actual GX10 version/configuration and bus ownership when integrating with
it. Before a new driver connection, inspect initialization side effects; prefer
telemetry from the existing owner, because reconnecting may affect registers/torque.
Do not upgrade the working robot environment to match public main documentation.
Camera/Leader locations were not confirmed by the latest update. If this coding
session lacks GX10 access, mark only that integration check Not run and continue
independent Unity/model/importer work; do not relabel the user's setup as unfinished.
```

## 3 M1 손 입력과 작업대

첫 기기 실행을 빠르게 확보하는 단계이며 로봇 모델을 기다리지 않는다.

```text
Implement GhostLab M1 using the already pinned project environment.

Build a seated scene with:
- a small workbench placed in front of the current user;
- one large handle constrained to robot-local vertical motion;
- nearby Undo, Reset path and Adjust table/Recenter controls;
- one-hand interaction using either left or right hand;
- minimal English guidance.

Use installed Meta Interaction SDK primitives and verify their actual source/API.
Wrap grab start, valid update, intentional release, tracking loss and cancel in an
app-owned adapter. The app state owns the height. Do not let both a default grab
transformer and custom code write conflicting transforms.

A drag is one undo command. Reset must also be undoable.
On tracking loss, freeze the last valid candidate and require neutral state and
a fresh grab after recovery. Tracking-loss unselect must not commit the edit.
Re-grabbing must not make the handle jump.
Interaction with the handle must not also click a UI element behind it.

Workbench movement, display scale and recentering must preserve canonical task values.
Use an idempotent scene setup tool and simple original assets.
An Editor mouse path may help development but must be labeled as an Editor aid.

Compile and build if available. Verify the hand flow on the connected Quest 2 when
possible. Report device interaction as Not run if no headset is accessible.
Do not call M1 device-verified because an Editor mouse interaction works.
```

## 4 M2 경로와 로봇 미리보기

```text
Implement GhostLab M2 on top of the working M1 input scene.

Create an explicit RobotDefinition and TaskDefinition for Lift Over.
Use an SO101 profile only after the relevant PRD model/mapping checks pass; otherwise
continue with the documented DemoArm so input/planner work is not blocked.
Use documented dimensions, origins, axes, limits and tool offset. For the DemoArm,
keep its vertical-plane task and use analytic planar IK when applicable.
Do not label synthetic geometry as SO101 or make its preview executable on SO101.
Selecting another model creates a distinct task/model draft with fresh validation.

The single handle edits clearanceHeight. Generate lift, horizontal transfer and
lower segments plus the fixed approach, grasp, release and retreat phases.
The height edit must change the actual compiled motion.

Create a versioned PreviewPlan with a single EvaluateAt(t) contract shared by:
path visualization, ghost pose, geometric validation and replay.
Validate the same interpolation that will actually be displayed.
Freeze IK branches during planning and make EvaluateAt(t) independent of evaluation
order. The line is derived from FK of the evaluated poses, not a separate ideal curve.
Check the full motion between points, including payload and declared link/gripper
proxies and scoped intended contacts. Include declared non-adjacent link pairs.
Include scoped intended contacts for base/support, payload/start support before grasp,
gripper/payload while carrying, and payload/goal support after release.
Use explicit failure reasons and reject unresolved or discontinuous paths.
Discard cached results for old edit/model/task revisions.

The initial simulated task path must fail because of geometry, not a scripted threshold.
Do not claim that a synthetic blocked fixture occurred in the original physical run.
Provide a known passing edit for a test fixture, plus unreachable and intermediate
collision fixtures. Valid edits must work over a range rather than one magic value.

Preview runs to completion only for a current passing plan.
Show issue may play a blocked path up to its first problem, but must never mark success.
It returns to Editing after interruption. Only normal Preview supports time resume.
Attach/detach the payload kinematically at phase events. Detach at the evaluated
TCP/attachment pose and test its actual goal error; do not snap it to the goal.
Use a local replay clock with pause/continue and deterministically reconstructed state.
Hands resting while the user watches the virtual preview must not pause it.
Pause preserves the current plan and clock. Edit path cancels replay, restores the
robot/payload editing baseline and unlocks editing. A changed plan starts at time zero.

Implement the basic SessionStore in this milestone: save the preset ID and committed
height on intentional release, undo, reset and completion; reload it on launch and
rebuild the plan. Preserve blocked drafts as well as passing paths.
M3 will extend this to recovered drafts, multiple presets and lifecycle/corruption recovery.

Add meaningful tests for FK/IK, coordinate transforms, intermediate collision,
stale revision rejection and success conditions.
Report the exact scope of simulation and what has actually been run.
```

## 5 M3 저장과 짧은 세션 완성

```text
Implement GhostLab M3 from the PRD.

Add Higher Obstacle using the same robot, controls and path generator.
Keep one editable height handle in P0. Save one draft per preset.
After completion, let users edit again, replay and return later.

Implement schema-versioned JSON persistence in the platform's persistent data path.
Use schemaVersion 2 and migrate version 1 by preserving drafts and placement,
defaulting the source to Simulation, invalidating obsolete checks, and restoring no
hardware execution or command ownership. Unknown newer schemas remain explicit errors.
Save committed values and recovered draft values separately in a per-preset taskDrafts
collection. Store replay elapsed time with a plan fingerprint covering model, task,
edit and planner/validator settings. Resume that clock only after a matching rebuild;
otherwise discard replay progress and return to editing.
Checkpoint edits, undo, reset, preset changes, completion and app suspension.
Use a verified Android-compatible temporary-file replacement and backup strategy.
Handle malformed JSON, invalid numeric values, unknown schema versions and
incompatible model/scenario versions. Show Save failed when writing fails.
Keep model identity in each draft; switching sources/profiles clears selection and
pending checks without converting DemoArm values into an SO101 plan.
Store recorded-review cursors separately from plan edits and immutable physical run
history. An edited candidate remains NotExecuted until an executor-confirmed start
is recorded for that exact plan; an ACK or reserved runId alone does not change it.

Separate app lifecycle, work state and hand selection.
Tracking loss while editing freezes the draft; resting hands during replay does not
suspend the app. App focus/session/presence interruption pauses replay and clears
gesture ownership. Repeated callbacks must be harmless.
Restore near the current seated user using distance/height preferences.
Never restore old absolute tracking-space transforms.
Rebuild and revalidate the saved trajectory before preview.
Restore a paused/editable state; explicit Continue applies only to local playback.
Never recover, retry or resume a physical run from a saved app snapshot.

Implement the short first-session flow with English labels and a saved result.
Do not make the timing script force users to wait.
A later launch skips already completed onboarding and opens the last task.
Use the same stored trajectory to support additional edits.

Verify save/reopen, preset isolation, undo after reset, corruption recovery,
pause during drag, pause during grasp/replay, and re-grab after tracking loss.
Record hardware-only checks separately from automated tests.
```

## 6 M4 실제 사용과 성능 수정

```text
Review and improve the implemented GhostLab P0 against PRD A01-A22.
Review the implemented S0-S3 stages against the applicable PRD R01-R18 criteria.
Keep stage statuses independent. Fix concrete failures without expanding scope.

Run available automated checks and the Android build.
For connected hardware, record model, OS/runtime, build ID, SDK versions and refresh
rate. Measure CPU/GPU frame times, memory and dropped frames over representative
editing and replay after warm-up. The internal target is stable 72Hz where supported.
Do not report the PC's frame rate as headset performance.
Judge the official minimum performance requirement and the internal 72Hz target
separately for each tested device. A measurement log alone is not a passing result;
mark a missed target as Needs improvement and unavailable checks as Not run.

Test with either hand alone in a chair:
start, edit, preview, pause, undo, reset, switch preset, adjust table and return.
Exercise tracking loss during drag, hands resting during replay, app focus loss,
recenter, process relaunch and a corrupted save.
For included SO101 features, also verify source/profile switching, unknown target
semantics, stale/gapped telemetry, version-1 save migration and the separation of an
old measured run from a new candidate. Compare paired traces only with valid time
alignment and mapping. Do not turn synthetic transport tests into hardware evidence.
Run motion-affecting S2/S3 checks only when their prerequisites and applicable
authorization are present; otherwise report them Not run and continue offline checks.

Use a Quest 3 or 3S for submission-device checks if accessible.
Keep Quest 2 findings separate. Report unavailable device tests as Not run.
For first-time-user observations, record actual participant count, assistance,
first interaction time, first success time and whether the person can explain
the change. The PRD target is not a measured claim.

Prioritize input reliability, clear failures, readable UI and state preservation.
Reduce visual cost or optional presentation when needed.
Write the actual findings to docs/TEST_RESULTS.md and close verified defects.
```

## 7 M5 제출 준비

```text
Prepare GhostLab's local release package after reviewing the current PRD and
the competition's current official submission instructions.

Check all P0 requirements and the claimed SO101 stages; list unresolved items.
Build the release artifact using the pinned environment if available.
Record the source commit, package versions, build ID and artifact hash.
Do not record an unverifiable build or claim that a link was tested without access.

Prepare:
- English project description explaining the user task and simulation scope;
- short judge instructions requiring no external PC, robot, Watch7 or account;
- one bundled attributable SO101 recorded example when S0 is claimed complete;
- stage-by-stage evidence for Recorded Review, Live Monitor and any real execution;
- an under-three-minute video shot list using actual device or simulator footage;
- third-party notices and asset provenance;
- a Competition release-channel upload/access checklist;
- a final version-freeze record.

Show the user task and hand correction early in the video plan. Recorded SO101
review may introduce the task, but the headset editing flow must remain complete.
Show preview and save/reopen behavior. Label captured recordings, new simulated
candidates and live/physical execution distinctly. If edited execution is shown,
use footage and logs linked to that exact plan/run; old physical footage is not
evidence for a new candidate. A live mirror alone is not edited-path execution.
Avoid physical-success, safety-certification or AI-training claims beyond evidence.
Classify Net New versus Adapted from the actual project history.

Prepare all materials for review. Do not publish, upload to an external release
channel, submit forms or operate a physical robot without applicable user
authorization. Respect authorization already given; do not ask for it again.
This packaging task does not itself require a motor command.
```

## 8 S0 Recorded Review — SO101 기록 검토

첫 SO101 확장 단계다. 기존 시연을 Quest 안에서 재생하며 모터를 구동하지 않는다. 모델·기록 준비는 P0의 손 입력 개발과 병행할 수 있다. 실제 기록 접근이 없으면 importer와 합성 fixture를 검증하되, 실제 기록 검토 완료로 보고하지 않는다.

```text
Implement GhostLab S0 Recorded Review from PRD v1.2.
Read the PRD, current source, applicable repository instructions and integration
status. Preserve the standalone P0 editing/save flow. This stage does not connect
to or command motors. Use the applicable R01-R18 acceptance criteria without
claiming later-stage completion.

ASSETS AND SEMANTICS
Locate one supplied SO101 recording, its model and calibration/mapping evidence.
The reported GX10 workspace/neubius assets are leads, not verified local paths.
If unavailable, implement import/validation and labeled synthetic fixtures first,
then report exactly which real asset is missing. Never fabricate a physical run.

Inspect actual file schemas and recording code. Classify each stream as planned
q_plan, post-limit sent q_cmd, encoder q_meas, or Recorded target — meaning unverified.
An unclassified target is not Commanded and cannot support a tracking-error metric.
Record joint names/order, raw representation, units, zero/sign/scale mapping,
gripper mapping, source clock, sample/event timestamps and recording cadence.
Retain source provenance and hashes; never overwrite the original dataset.

Import the model using verified link/joint origins, axes, limits, mesh scale,
base/TCP and source/license revision. Matching calibration files do not prove
the model's zero pose. Validate known reference poses and coordinate conversions.
Keep canonical revolute angles in radians, with separate gripper semantics.
If mapping is unresolved, expose the missing mapping instead of a plausible-looking
but mislabeled arm. Keep DemoArm usable for independent P0 development.

REPLAY AND DISPLAY
Add an app-owned recorded state source with sourceRunId, model/mapping identity,
validity information and an explicit playback clock based on recording time.
Document per-stream reconstruction: retain commanded zero-order hold when commands
were held; do not invent a spline between sent commands. Measured interpolation,
when used for rendering, is display-only and never bridges a missing interval as
measured fact. Calculations use the declared aligned data, not render-frame samples.
If command/state order or clock alignment is unknown, allow qualified inspection
but withhold quantitative tracking-error claims. Do not best-fit away real delay.

In the existing workbench, add Recorded provenance, Commanded/Measured labels when
supported, play/pause, scrub and reset. Keep all essential controls usable with
either hand. Use at most two principal arm overlays and a clear current time.
Selecting a joint may show its aligned values; do not overwhelm the initial view.
Describe FK curves as encoder-derived TCP estimates, not external measurements.
Measured robot motion does not establish object grasp or placement. Physical payload
state stays Unknown unless independently observed; do not reuse virtual attachment
events to animate an unobserved successful physical carry. Optional video retains
its own provenance and time alignment and does not block joint playback.

Switching data source/profile cancels active selection and outstanding checks,
preserves task/model-specific drafts and restores an appropriate stopped view.
An edit creates a new candidate planId/revision with NotExecuted status. Historical
q_meas belongs to sourceRunId only; show it as Original run if retained for comparison.
Do not infer a new executed run from the old measured trace or recorded video.

Bundle a small genuine example and required model/metadata so the judge experience
works offline without robot, PC, network, Watch7 or login. Keep synthetic test fixtures
visibly distinct. Arbitrary recordings are inspectable, not automatically editable:
editable integration needs a declared task, phases, TCP and carry segment.

Reject malformed/non-finite data and mixed run identities. Withhold mapped rendering
or metrics when required units, order or mapping cannot be verified; retain qualified
inspection where the PRD permits it. Explicitly handle gaps without inventing samples.
Verify scrubbing, source switching and the NotExecuted transition after edits.
Report parser tests, model checks, Android packaging, headset interaction and
real-record verification separately. Update the integration index, asset audit,
mapping and test-result documents with actual artifacts/results and mark unavailable
checks Not run. Keep docs/STATUS.md synchronized with the observed stage status.
```

## 9 S1 Live Monitor — 실시간 관절 표시

S0에서 검증한 모델과 표시 경로에 현재 관절값을 연결한다. 기본 방향은 GX10 → Quest이며, 읽기 전용 관찰자가 실행 권한을 얻거나 정지 명령을 임의로 보내지 않도록 분리한다.

```text
Implement GhostLab S1 Live Monitor using the verified S0 data/model boundary.
Read PRD v1.2, integration status and the installed robot source/configuration.
This stage publishes telemetry; it does not add a motor command or calibration path.
Reuse the existing standalone Recorded/Simulation experiences when disconnected.

INTEGRATE WITH THE READY GX10 ENVIRONMENT
GX10-SO101 setup is already complete by user confirmation. Inspect the working
controller/configuration to identify its existing Follower bus owner and state-read
path. Prefer a telemetry hook in that owner rather than opening the serial port
from another process. Do not reinstall the environment or recalibrate by default.
Inspect connect/configure/disconnect side effects in the installed LeRobot version.
The public main source shows connect(calibrate=False) reaching configure() and
changing motor settings; it is not proof of read-only access or a verification of
the current GX10 installation. Do not assume the old host's reported 0.6.1 is still
the current version. Do not upgrade or restart a working controller
just to match an example. Implement code and mocks before any unavailable or
unauthorized motion-affecting initialization. Respect existing user authorization.

Implement a small publisher in the sole bus owner, or a separately verified
read-only path if no controller is running. Ensure the selected path truly avoids
calibration, goal-position writes and torque/configuration changes. Log the audit
and actual access method. Do not make Leader or camera recalibration prerequisites
for joint telemetry. Keep video acquisition/encoding out of the control/state path.

PROTOCOL AND UNITY
Version the telemetry contract and carry robot identity, session identity, monotonic
source timestamp, sequence number, joint names/units or a verified schema reference,
mapping/model identity, measured values and quality/status. Include q_cmd only when
the publisher can identify the post-limit command and its event time.
Treat GX10 and Quest clocks as different domains. Use source times and sequence
for stream history and receive time for transport freshness; measure or qualify clock
offset before reporting latency/aligned cross-device values. Never use packet arrival
time as the original recorded execution time.

Handle duplicate, out-of-order, malformed, incompatible and stale packets. A restarted
publisher has a new session identity; old packets must not revive the prior session.
Document freshness/gap settings and the observed rate instead of promising a rate
from the requested sample interval. Keep bounded queues and bounded memory.
Use a bounded display buffer only if its latency is explicit. On a gap/stale stream,
freeze or hide the measured model and show Stale/Disconnected. Do not present
extrapolation as measured Live state. A read-only observer does not send robot stop
or acquire command ownership when its view becomes stale.

Add a live state source behind the existing Unity presentation boundary. Label Live
and the connected robot; switch back to recorded review without losing drafts.
Profile/source changes clear gesture ownership and invalidate incompatible checks.
Joint FK is an estimate; leave object/grasp state Unknown without an attributed
independent observation. No incoming packet may trigger path execution.

Verify with a mock publisher: loss, duplicates, ordering, publisher restart,
wrong model/mapping, stale queues, UI source changes and focus interruptions.
With accessible and appropriately authorized hardware, verify representative poses
and that the monitor introduces no motion-affecting writes or competing bus access.
Keep mock, compile, connected transport and real pose-alignment results separate.
If hardware is unavailable, deliver the working offline path and exact remaining
connection check. Do not mark S1 hardware-complete from a mock success.
```

## 10 S2 Physical Replay — 기존 시연의 실물 재생

이 단계부터 실제 모터 구동이 포함된다. 먼저 실행기와 전제 검사·로그·mock 검증을 완성한다. 실제 구동은 해당 작업에 적용되는 사용자 승인과 PRD의 실행 조건이 확보된 경우에만 수행하며, 이미 승인된 동작을 매번 다시 확인하지 않는다.

```text
Implement GhostLab S2 Physical Replay from PRD v1.2.
First inspect the verified S0/S1 evidence, installed driver and current hardware
authorization. Build the execution contract, preflight, mock executor and tests
before running a motor. Do not treat a document-update request as motor authorization.
Keep the judge's standalone headset experience unchanged and fully usable.

ONE BOUNDED REPLAY
Select one short attributable recording and determine whether its stored target
really is the command sent. Unknown target semantics, conversion, model or timing
blocks physical replay. A previously successful recording is not a proof that the
current scene, start pose or gripper state matches it.
Compile an immutable replay artifact with planId/fingerprint, sourceRunId, robot
identity, model/calibration/mapping versions, joint units/order, exact interpolation
and timing, gripper events, limits and validation scope. Preserve the source data.
Check the fresh current pose against the allowed start condition. Any transition
from the current pose to the recorded start is part of the bounded checked plan;
never jump to frame zero. Check task geometry, payload/gripper assumptions and
the installed scene. Unset required limits/tolerances/timeouts fail closed.

GX10 EXECUTOR
Keep one command owner and motor-bus owner. Transfer the complete bounded plan and
let GX10 execute it with its local clock; do not drive it from Unity render frames.
Bind execution to the authorized session, selected robot and exact accepted plan.
Separate upload/validation from the explicit start request. Make requestId idempotent:
a retry returns the existing runId/status, not another run. After an ACK loss, query
the original request before making a new one. Reject stale sessions and concurrent
command ownership. Reconnection never drains queued old execution requests.
If execution may have started but its status cannot be recovered, show Unknown,
not NotExecuted, and block a fresh start until the original run is reconciled.

Recheck model/calibration/mapping, plan fingerprint, fresh start state and execution
readiness at start. Log q_plan, post-limit q_cmd and q_meas separately with GX10
monotonic timestamps, command/read ordering and sequence. The sent target is not
proof that the motor reached it. A clamp or command change must not silently retain
the original checked-plan claim; record divergence and follow the declared stop/
fault policy. Replanning, interpolation changes or retiming creates a new plan that
must be previewed/checked again.

Define an execution state machine distinct from Unity replay/pause state. Implement
local stop plus execution-side expiry/watchdog behavior for stale command authority,
disconnect and controlling XR session/focus/presence loss. Test the chosen stop
strategy; torque off and controlled stop are not interchangeable. Document behavior
for executor crash, host restart and power loss separately. A same-process watchdog
cannot guarantee stopping after its own process dies. Provide the verified local
manual-stop procedure and state any unverified behavior without a safety claim.
After interruption, require a fresh explicit start with fresh preconditions;
neither Continue in VR nor restored app state resumes the physical run.

RESULTS AND VERIFICATION
Create a new runId for every genuinely new execution request and link it to the
accepted plan and original sourceRunId. Reserving that ID or accepting/preparing
the request does not prove execution. Running requires executor-recorded start/
command-issuance evidence; actual motion is assessed from feedback. Execution
finished is not object-placement success;
record physical grasp/placement as Unknown unless independently observed.
Store errors, stop cause, actual timing, command limitations and data gaps. Render
results using the same source/mapping rules as S0; keep old runs separate.

Verify offline rejection of unknown settings, stale start state, changed geometry,
bad fingerprints, duplicate/ACK-loss retries and session changes. Test watchdog and
stop transitions with a mock executor without pretending this proves motor behavior.
Only perform a bounded real replay after its actual prerequisites and applicable
authorization are satisfied. Report exactly what ran, on which robot/version,
with which plan/run IDs and what remains Not run. Continue all independent work
before asking for the one genuinely missing hardware/authorization step.
```

## 11 S3 Edited Execution — 수정 경로의 실물 실행

기존 높이 편집을 실제 SO101 경로 생성에 연결하는 단계다. S2가 동작한다는 사실만으로 DemoArm의 경로나 임의의 관절 로그를 그대로 실행할 수 있는 것은 아니다.

```text
Implement GhostLab S3 Edited Execution from PRD v1.2 after the applicable S0-S2 gates.
Read model/mapping checks, executor behavior, current source and test evidence first.
Preserve the standalone flow and existing user authorization boundaries.

Use one verified SO101 RobotDefinition and one declared transfer task. Identify
approach, grasp, carry, release and retreat phases, base/TCP, fixed start/goal poses,
payload geometry and intended contacts. Limit editing to the declared carry-height
parameter. Do not convert an arbitrary recording or a DemoArm draft into an executable
SO101 plan by renaming fields. Respect the actual model's orientation/reach limits;
unresolved geometry, calibration or phase semantics blocks physical execution.

Compile a continuous SO101 solution with explicit joint limits, fixed solution
selection, bounded velocities/accelerations as specified, gripper events and exact
timing/interpolation. Validate the whole motion and the current-start transition,
including declared link/tool/payload proxies and intended contacts. Keep the scope
honest: geometric/kinematic checks do not predict friction, slip or grasp success.

Create a new immutable planId/fingerprint for every candidate revision, covering
model/calibration/mapping/task/limits/evaluator/timing. The preview, ghost, path line,
validation and accepted executor plan must describe the same motion. If execution
needs sampling, conversion, quantization or retiming, define and validate that exact
representation before accepting it; do not silently substitute a different path.
The driver still logs any actual q_cmd divergence from q_plan and uses the S2 policy.

An edited candidate is Preview only / NotExecuted until its exact accepted plan has
executor-recorded start/command-issuance evidence. A reserved runId or Accepted/
Prepared acknowledgement is not that evidence. Running and Completed remain
distinct from independently observed physical task outcome.
After a request with uncertain outcome, mark execution status Unknown and reconcile
that request/run before another start; missing evidence is not proof of no motion.
Historical measurements and video may remain labeled Original run, never as the
candidate's outcome. All executed results carry the accepted planId/fingerprint and
their own runId. Measured FK is an estimate, and physical payload state is independently
observed or Unknown; the virtual grasp animation does not fill missing observations.

Reuse the S2 bounded executor, ownership, idempotent request, preflight, watchdog,
local-stop and no-auto-resume contract. Do not add a continuous hand-to-motor stream.
Selecting a live source, pressing Preview, changing the height or reconnecting must
never start the robot. Only the explicit accepted execution request may do so.

Verify candidate invalidation after edits/model/calibration/scene/timing changes,
sourceRunId versus new run identity, start-transition checks and execution-result
matching. Verify invalid/blocked/unreachable candidates cannot be armed for execution.
Prove in offline tests that the accepted representation is the one previewed and
validated; record physical timing/tracking separately when actual execution is allowed.
Exercise one end-to-end task: inspect a real original run, edit one height, preview,
explicitly execute the accepted plan when permitted, and review that exact new run.
If hardware execution is unavailable, report Not run and retain the complete offline
editing/review experience without displaying a fabricated physical result.
```

## 12 새 대화에서 이어서 구현

```text
Continue GhostLab from the existing workspace.

Read the applicable repository instructions, docs/GHOSTLAB_PRD.md,
docs/STATUS.md, docs/DECISIONS.md, docs/TEST_RESULTS.md and, if present,
docs/SO101_INTEGRATION.md. Use the current PRD v1.2 and this prompt pack together.
Inspect git status and the current source before making changes.
Preserve completed work and unrelated user changes.

Identify the last verified M milestone and each S0-S3 status independently.
The current SO101 expansion targets are S0/S1; S2 follows their relevant gates and
S3 additionally needs verified SO101 editable planning. Identify the next concrete
incomplete item within the user's active scope, not an assumed universal stage order.
Check whether the previous result was source-only, compiled, built, device-tested
or user-tested. Do not promote its verification status without new evidence.

Continue the highest-priority P0 or selected SO101-stage work executable here.
Keep one-hand seated use, correct path validation and save/reopen behavior intact.
If a device-dependent gate is unavailable, leave it Not run and continue independent
implementation. Update status with actual changes and verification results.
Keep the GX10-SO101 setup marked ready by user confirmation. Check this session's
actual host/path access and unfinished integration checks without repeating setup
or assuming the cameras/Leader moved. Report direct checks separately from that
user confirmation. Preserve actual existing authorization; ask only when a new
motion-affecting action truly lacks it, after finishing the concrete permitted work.
Never resume physical execution from a prior session, saved cursor or pending request.
```

## 13 구현 결과 검토와 수정

```text
Review the current GhostLab implementation against docs/GHOSTLAB_PRD.md.
Inspect actual code, scenes, settings and tests before drawing conclusions.
Review P0 A01-A22 and the applicable S0-S3 R01-R18 criteria separately.

Prioritize:
1. Errors preventing import, compilation, Android build or hands-only use.
2. Mismatch between the validated path and the path actually replayed.
3. Stale validation, fabricated success conditions, IK/joint-limit false positives.
4. Tracking-loss commits, re-grab jumps, double input and paused-state bugs.
5. Lost drafts, corrupted-save handling and broken recenter coordinate frames.
6. Poor seated reach, unclear feedback and demonstrated performance problems.
7. SO101 mapping/units/timing errors, unclassified targets labeled Commanded,
   historical runs attributed to new plans, or simulated payload state presented
   as physically observed. Verify data gaps and stale Live labeling.
8. Hidden motor writes in read-only connection paths, multiple bus/command owners,
   an obsolete host dependency or needless reconfiguration of the ready GX10 setup,
   unknown execution settings accepted, changed plans retaining stale validation,
   duplicate execution on retries, or physical resume from a virtual Continue.
9. Claims in UI or submission text that exceed implemented and observed results.

For each finding, identify the exact behavior, affected file/component, reproduction
steps and impact. Fix concrete issues in the implemented P0/SO101 scope and verify
the fix where possible. Do not run motors merely to reproduce a finding unless the
actual prerequisites and applicable operation authorization are present.
Keep an explicit list of hardware checks you could not perform.
Avoid adding unrelated features such as new gestures, Watch7 input or policy training.
Summarize what changed, why, how it was tested and what remains.
```

## 14 보고 예시

아래 형식은 상태를 명확히 구분하기 위한 예시다. 실제 값으로 채우고 수행하지 않은 항목은 Not run으로 남긴다.

```text
Environment — user-confirmed
- GX10–SO101 연결과 로봇 환경 준비 완료. Unity/Quest 및 S0–S3 완료 상태는 별도.

Implemented
- [구현한 사용자 동작과 변경 파일]
- [M 단계 및 S0/S1/S2/S3별 구현 상태]

Verified
- [실행한 명령 또는 Unity 작업]
- [플랫폼, 버전, 로그 위치, 관찰 결과]
- [실제 기록의 출처와 모델/교정/매핑 버전, 해당되는 경우 planId/runId]

Not run
- [접근하지 못한 기기 또는 실행할 수 없었던 검사]
- [mock만 확인한 항목과 실제 모터/Quest 검증이 남은 항목]

Remaining
- [재현 가능한 결함 또는 막힌 의존성]

Next
- [바로 실행할 다음 작업]
- [사용자 동작이 꼭 필요한 경우에만 정확한 한 단계]
```

## 15 SO101 구현 시 확인할 공식 자료

아래 자료는 API를 추측하지 않도록 확인할 출처다. 공개 `main`은 바뀔 수 있으므로, 실제 구현에서는 GX10에서 현재 사용 중인 LeRobot의 버전·소스·설정·커밋을 우선 확인한다. 이전 호스트에서 보고된 0.6.1을 현재 GX10 버전으로 가정하거나 그 버전에 맞추려고 동작 중인 환경을 변경하지 않는다. 자료를 읽었다는 사실은 실기기 테스트를 수행했다는 뜻이 아니다.

- [LeRobot SO Follower 공개 소스](https://github.com/huggingface/lerobot/blob/main/src/lerobot/robots/so_follower/so_follower.py): 관절 표현, 연결·설정 부작용, 목표 제한과 실제 전송값 반환 확인.
- [LeRobot 실제 로봇 기록·재생 안내](https://huggingface.co/docs/lerobot/main/il_robots): 기록 구조와 에피소드 재생 작업 참고.
- [LeRobot Isaac Teleop](https://huggingface.co/docs/lerobot/main/isaac_teleop): 실제 SO101 제약과 모델 연동 참고. 검증되지 않은 파지 예측 근거로 사용하지 않는다.
- [대회 FAQ](https://start-developer-competition-26.devpost.com/details/faqs): 손 입력과 외부 장비 없는 심사 경험 조건 확인.

