# GhostLab 구현 결정

## 입력과 패키지

실제 PC에는 Unity OpenXR, XR Hands, XR Interaction Toolkit 기반의 작동하는 Quest 프로젝트가 있었다. 이 조합의 버전을 고정하고, 새 GhostLab의 입력 경계에는 Unity XR Hands 1.8.1의 `XRHandSubsystem.updatedHands`, `UpdateType.Dynamic`, `UpdateSuccessFlags.*HandJoints`, `XRHand.isTracked`, `XRHandJoint.TryGetPose`를 사용한다. API와 tracking-space 좌표 의미를 설치 패키지 Runtime 소스에서 확인했다.

추가 Meta rig와 provider를 도입할 구체적인 필요가 없어 Meta XR Core/Interaction SDK 도입은 보류했다. PRD의 권장 조합에서 이 부분을 조정했다. SDK 의존 코드는 HandInputAdapter에 모으며 도메인에는 Unity 또는 Meta API 의존성이 없다.

pinch 진입 거리는 22mm, 종료 거리는 33mm다. 추적 재획득 후 120ms의 정상 열린 손 상태와 새 pinch가 필요하다. 성공 경로 여부는 입력의 유효성 판정에 사용하지 않는다. 버튼과 손잡이는 한 소유 손만 처리한다.

## DemoArm v1

직접 정의한 가상 모델이며 단위는 m와 rad다. RobotDefinition이 모델의 기준이다.

| 항목 | 값 |
| --- | --- |
| 축 | X 오른쪽, Y 위, 모든 작업 Z=0 |
| 어깨 | (0, 0.09, 0) |
| Upper / Fore / Tool 길이 | 0.29 / 0.28 / 0.06 |
| 어깨 범위 | -0.65 ~ 2.6 rad |
| 팔꿈치 범위 | -2.8 ~ -0.08 rad |
| 손목 pitch 범위 | -2.9 ~ 2.9 rad |
| 관절 속도 상한 | 3.5 rad/s |
| 고정 요소 | base yaw 0, wrist roll 0, tool pitch -π/2 |
| IK | 고정 음의 팔꿈치 분기 해석해 |
| 고정 시작/목표 TCP | (0.22, 0.064, 0) / (0.48, 0.064, 0) |
| 운반물 | 0.03m 정육면체, TCP에서 Y=-0.025m |
| 장애물 | X=0.35, 폭 0.046m, 높이 0.11 또는 0.16m |
| 편집 범위 | clearanceHeight 0.08 ~ 0.58m |

DemoArm의 수치는 자체 콘텐츠 정의다. 실제 기계 모델의 출처나 물리 파지 예측을 나타내지 않는다.

## 궤적과 검사

Approach 1.5s, Close 0.5s, Lift 2s, Transfer 2.5s, Lower 2s, Open 0.5s, Retreat 1.5s를 사용한다. 각 Cartesian 구간의 시간 함수는 `u²(3−2u)`다. 각 경계에서 속도가 0이 된다. 2s에 부착하고 9s에 해제한다. 손가락은 Close와 Open 동안 연속적으로 움직인다.

CompiledTrajectory는 모델·태스크·높이·revision·고정 IK 분기를 갖는 불변 계획이다. EvaluateAt은 호출 순서와 무관하게 Cartesian 위치를 IK로 풀고 FK를 반환한다. 경로선, 유령, 검사와 재생은 이 결과를 사용한다. planFingerprint는 모델 기하와 한계·프록시, 태스크 장애물·받침·운반물·시간·이벤트, 편집값, solver·검사 버전을 포함한다.

검사 범위는 공통 Z=0 평면의 보수적인 capsule/box 프록시다. 베이스, 상완, 전완, tool capsule, 그리퍼 jaws capsule과 payload box를 포함한다. 장애물과 양 받침, 테이블 Y=0을 검사한다. 비인접 self pair는 base–fore, base–tool, upper–tool, base–jaws, upper–jaws, fore–jaws다. 원통과 관절의 시각 요소는 명시한 연결 프록시의 표현이다.

각 시간 구간의 Cartesian 속도, 반경 범위와 해석 IK 미분 상한으로 프록시 이동 상한을 계산한다. 시작 프록시에서 이 이동량만큼 확장한 영역이 비어 있을 때 구간을 승인한다. 그렇지 않으면 시간 구간을 재귀 분할한다. 회전 링크의 endpoint 속도 상한과 두 움직이는 프록시의 상대 이동량을 포함한다. 중간 샘플 충돌도 검사한다.

접촉 예외는 고정 베이스–설치면, Approach/Close/Lift의 payload–pick pad, Lower/Open/Retreat의 payload–place pad, grasp 접근·Close~Open·분리 후퇴 구간의 gripper–payload다. grasp 접근과 후퇴는 해당 고정 grasp 위치에서 35mm 이내로 제한한다. 바닥, 장애물 또는 다른 링크의 충돌을 일괄 비활성화하지 않는다.

최소 구간 0.2ms와 32,000 평가 예산을 사용한다. 보수적 경계 때문에 분류되지 않는 구간은 Unknown으로 남으며 Pass가 될 수 없다. 보고 시점은 최초 검출 문제 시각이며 완전한 접촉 시각의 폐쇄형 해를 주장하지 않는다. 높이 임계값은 성공 조건에 사용하지 않는다.

## 편집과 수명주기

정상 드래그 종료는 이전 committed 높이에서 한 번의 명령이 된다. loss/cancel은 candidate와 committed를 구분한다. 재획득만으로 commit하지 않는다. 이전 committed를 보존한 새 grab/release 또는 passing draft의 명시적 Preview가 명령을 확정한다. Undo는 recovered candidate를 먼저 되돌린다. Reset의 undo record에는 recovered 상태와 committed 값도 보존한다.

Pause는 elapsed만 정지하며 Edit path는 replay를 취소하고 0초의 로봇·운반물 기준 상태로 복원한다. 손 추적 소실은 replay clock을 정지시키지 않는다. focus, application pause, XR display session, userPresence 경계가 suspend를 처리한다. 반복 콜백은 동일 상태에서 추가 전이를 만들지 않는다.

콜드 로드의 재검사 중에도 저장 DTO의 Paused/Completed 의도를 보존한다. 검사 완료 전 UI는 Checking path이며 재생할 수 없다. 이 시점의 재종료로 진행 시간이 사라지지 않으며, Edit path를 누르면 대기 중인 복구 의도도 취소한다. 이전 검사 결과가 Edit 명령을 덮어쓰지 못한다.

0.1.1에서는 편집 명령으로 계획을 재생성할 때 멈춰 있는 issue replay 상태와 이전 fingerprint를 함께 해제한다. Show issue 다음 Undo/Reset 후에도 Preview 버튼이 잠기던 경로를 재현해 수정했다. 복원 중인 Paused/Completed 상태는 이 편집 취소 규칙에 포함하지 않는다.

## 저장과 복구

현재 저장 DTO는 스키마 2다. 스키마 1은 기존 프리셋 초안·이력·완료 fingerprint·배치를 보존하며 이전한다. 기록 출처와 탐색 시점을 추가했고 Live 연결은 재실행 후 새로 선택한다. 파일 임시 기록과 flush, 검증, File.Replace와 이전 정상본을 우선 사용한다. 지원되지 않을 때는 유효 백업 확보 후 같은 디렉터리 rename 경로를 사용한다.

비동기 저장은 최신 대기 스냅샷으로 합쳐 순서대로 실행한다. UI는 최신 요청 완료 후 Saved를 표시한다. 원격 서비스와 계정은 앱의 데이터 흐름에 없다.

## 시각과 구현 범위

테이블, 로봇, 장애물, 손 골격은 자체 primitive와 URP Unlit material로 구성했다. 텍스트는 Unity TMP Essential Resources에 포함된 LiberationSans SDF를 사용한다. 손잡이 반경 41mm와 버튼 reach 32mm는 조정 가능한 초기 값이며 편안함 검증 결과와 구분한다.

M0–M3의 구현과 자동 검증을 먼저 진행한다. Quest 3/3S, 사람을 대상으로 한 한 손 전체 흐름, 좁은 의자와 성능 시험의 결과는 TEST_RESULTS.md에서 별도로 관리한다.

## SO-101 작업대

S0는 실제 기록의 시간 간격을 유지한다. 측정 관절은 짧은 유효 구간에서만 표시용으로 보간하고, 목표는 이전 기록값을 유지한다. 측정 모델과 목표 선을 작업대 좌우에 같은 배율로 놓는다. S1은 같은 URDF 표시기를 통해 GX10의 읽기 전용 피드백을 보여 준다. 실제 물체의 집기·배치 결과는 관절 표시에서 도출하지 않는다.

작업대는 가상 좌표와 독립적으로 배치한다. 착용 복귀와 머리 추적 재획득 후 좌석 앞에 다시 놓고, 작업대 중심이 시야·도달 범위 밖에 머물면 손으로 누를 수 있는 **Find table**을 표시한다.

0.2.2는 세 기본 화면의 앞 메뉴 왼쪽 위에서 기존 **Recenter** 동작을 제공한다. 한 번 집었다 놓으면 헤드셋의 수평 방향으로 작업대를 맞추고 높이·거리·배율 선호를 적용한다. 수직을 바라볼 때는 머리의 오른쪽 축에서 수평 방향을 구한다. 메뉴가 크게 돌아가 읽기 어려운 경우에도 **Find table**을 표시한다.
