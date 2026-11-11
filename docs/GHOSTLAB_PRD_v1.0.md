# GhostLab 구현 PRD

버전 1.0 · 기준일 2026년 11월 6일 한국 시간 · 대상 Windows Unity 개발자와 코딩 에이전트

GhostLab은 앉은 자리에서 손으로 가상 로봇의 운반 경로를 수정하고, 바뀐 동작을 확인하고, 저장한 작업을 다시 열어 편집하는 VR 작업대다. 첫 버전은 로봇 하나와 집기·운반·놓기 작업 하나에 집중한다. 처음 사용하는 사람도 짧은 실패 동작을 보고 경로점 하나를 들어 올려 문제를 해결하도록 만든다.

이 문서는 구현할 제품의 기준이다. 현재 앱, 빌드, 실기기 측정 결과가 존재한다는 뜻은 아니다. 기본 트랙은 Productivity이며, 정확한 참가 자격과 제출 구분은 실제 프로젝트 이력에 따라 확인한다.

## 1 제품 목표와 사용자

### 1.1 해결하려는 작업

주 사용자는 소형 로봇의 간단한 운반 동작을 검토하거나 학습하는 개발자·메이커다. 관찰할 실패, 수정할 위치, 수정 후 결과를 한 공간에서 연결해 이해하도록 돕는다.

검증할 제품 가설은 “높이와 깊이가 중요한 경로를 입체적으로 보며 직접 수정하면 실패 원인과 수정 효과를 이해하기 쉽다”이다. 데스크톱 대비 속도 향상이나 작업 시간 절약은 별도 비교 전까지 주장하지 않는다.

사용자가 가져가는 결과는 재생하고 다시 편집할 수 있는 저장된 경로다. 새 로봇 정책의 학습, 실제 로봇 안전성 검증, 물리적으로 정확한 파지 예측은 이 결과에 포함되지 않는다.

### 1.2 첫 버전의 성공

- 처음 실행해 3분 안에 첫 가상 운반 작업을 수정하고 완료하는 경험을 설계한다.
- 실패 경로도 초안으로 저장하며, 재실행 후 같은 작업을 계속 수정할 수 있다.
- 한 손으로 시작, 편집, 재생, 되돌리기, 작업대 조절, 완료까지 수행한다.
- 헤드셋에 설치한 뒤 PC, GX10, 인터넷 서비스, SO101 없이 핵심 기능을 사용한다.
- 사용자에게 “어떤 부분을 바꿨고 왜 결과가 달라졌는가”를 물어 이해 여부를 확인한다.

위 시간과 사용성 수치는 내부 설계 목표이며 달성 결과가 아니다.

## 2 대회 조건과 내부 결정

### 2.1 공식 조건

2026년 11월 6일 확인한 규정과 FAQ를 기준으로 한다. 아래 표는 구현에 영향을 주는 조건이며 전체 참가 규정을 대체하지 않는다.

| 항목 | 조건 | 근거 |
| --- | --- | --- |
| 입력과 기기 | 전체 경험을 손만으로 완료할 수 있어야 하며 심사 기기는 Quest 3 또는 3S다. Quest 2 개발 검증과 구분한다. | S2 |
| 외부 장비 | 심사 경험에 제3자 장비를 필수로 요구하지 않는다. | S2 |
| Unity 제출 | APK를 Competition 릴리스 채널에 배포하고 접근 링크를 제출한다. | S2, S4 |
| 영상과 언어 | 3분 미만의 실제 기기 또는 시뮬레이터 영상, 영어 앱·자료 또는 필요한 영어 번역을 준비한다. | S1, S2 |
| 자격과 기간 | 제출 시 필요한 Developer Access와 Start 회원 자격을 확인한다. 마감은 2026년 11월 19일 05:00 KST이며 이후 제출물을 변경하지 않는다. | S1 |
| 심사 | 혁신성, 경험 설계, 기술 구현, 완성도·발표를 동일 비중으로 평가한다. 성능 안내에는 최소 60fps가 명시되어 있다. | S3 |

### 2.2 제품에서 선택한 기준

- 앉아서 짧게 사용하는 경험을 P0로 채택한다. “2피트”는 편안한 도달 범위를 생각하기 위한 지침으로 사용하고 엄격한 기하 규격으로 해석하지 않는다.
- 기본 장면은 완전한 가상 작업대다. 방 스캔, 실제 책상 인식, 공간 앵커, 패스스루 권한을 첫 실행의 전제로 두지 않는다.
- 앱 UI와 제출 시연은 영어를 기본으로 한다. 개발 문서와 에이전트 보고는 한국어로 작성한다.
- 초기 개발 장비는 사용자가 보유한 Windows PC와 Quest 2다. RTX 5070 Ti는 개발 도구에 사용할 수 있지만 헤드셋 앱의 실행 의존성이 아니다.
- GX10과 실물 SO101 연동은 후속 확장이다. 이번 P0 빌드에는 로봇 구동 명령을 넣지 않는다.
- 신규 프로젝트의 권장 Editor는 Unity 6.3 LTS의 검증한 패치다. 이미 정상 작동하는 프로젝트가 있다면 먼저 조사하고 무조건 업그레이드하지 않는다. [S5]

## 3 범위와 우선순위

### 3.1 P0 제출용 핵심

| ID | 기능 | 범위 |
| --- | --- | --- |
| F01 | 독립 실행 | Android Quest 앱, 네트워크 없는 로컬 실행 |
| F02 | 좌식 작업대 | 앞쪽 배치, 한 손 높이·거리 조절, 손으로 누르는 Recenter |
| F03 | 가상 로봇 | 관절 제약을 가진 로봇 하나와 단순한 기하 모델 |
| F04 | 첫 작업 | Lift Over, 가운데 경로점 하나의 높이만 편집 |
| F05 | 연습 작업 | 같은 작업대의 Higher Obstacle 프리셋, 같은 조작으로 다시 편집 |
| F06 | 편집 피드백 | 큰 손잡이, 경로선, 유령 자세, 실패 위치 표시 |
| F07 | 미리보기 | 실제 검사된 경로의 재생, Pause·Continue, Edit path로 편집 복귀 |
| F08 | 수정 복구 | Undo, 되돌릴 수 있는 Reset path, 프리셋별 최근 작업 보존 |
| F09 | 저장과 재개 | 편집 확정·전환·중단 시 자동 저장, 재실행 시 복원 |
| F10 | 손 입력 복구 | 추적 손실·재획득, 한 손만 사용, UI와 잡기 충돌 방지 |
| F11 | 제출 준비 | 기기별 검증 기록, 빌드 방법, 영어 사용 안내, 릴리스 자료 |

첫 버전의 두 프리셋은 같은 편집 모델을 사용한다. 두 번째 프리셋 때문에 제스처나 모델 종류를 추가하지 않는다. 첫 성공 후에도 경로를 다시 바꾸고 재생할 수 있으며, 정해진 정답 애니메이션으로 강제 전환하지 않는다.

### 3.2 P1 핵심 완료 후 선택

- 같은 작업에서 편집 가능한 경로점을 3개로 확장한다.
- 원본과 수정 경로를 전환해 비교한다.
- 저장 경로를 로컬 JSON으로 내보내고 메타데이터를 함께 남긴다.
- 출처·관절 구조·단위·라이선스를 확인한 SO101 시각·기구학 모델을 연결한다.
- 추가 프리셋 하나, 작업 결과 썸네일, 간단한 설명 개선을 검토한다.

### 3.3 별도 후속 개발

실물 SO101 실행, Python 브리지, AI 설명, 정책 학습, 데이터셋 녹화, 임의 로봇 가져오기, 자유 장면 편집, 협업·멀티플레이, 클라우드 계정, 음성 제어는 이번 구현 범위에서 제외한다. 실제 로봇 확장은 기기 측 watchdog, 관절·속도 제한, 실행 승인, 통신 단절 정지와 별도의 실기기 검증을 포함하는 후속 명세로 다룬다.

## 4 첫 세션과 재방문

### 4.1 첫 세션

| 설계 시간 | 사용자 행동 | 앱 반응 |
| --- | --- | --- |
| 0–15초 | 작업대를 본다 | 편안한 앞쪽 위치에 로봇과 큰 경로점이 나타남 |
| 15–35초 | 짧은 실패 예시를 본다 | 장애물에 닿는 첫 지점에서 정지하고 경로점을 강조 |
| 35–90초 | 점을 집어 위로 이동 | 경로선과 유령 로봇 자세가 변하고 상태가 표시됨 |
| 90–150초 | Preview를 누른다 | 수정 경로를 재생하고 운반 결과를 표시 |
| 150–180초 | Saved를 확인 | Try another 또는 계속 편집을 선택할 수 있음 |

시간표는 강제 대기 시간을 뜻하지 않는다. 안내는 행동에 따라 즉시 진행하고, 실패 예시는 손으로 건너뛸 수 있다. 실패를 반복 감상해야 편집할 수 있는 구조를 만들지 않는다.

### 4.2 재방문

- 저장된 작업이 있으면 마지막 프리셋과 편집 상태를 불러온다.
- 작업대를 현재 좌석 기준으로 배치하고 Resume editing을 제공한다.
- 튜토리얼을 매번 반복하지 않는다.
- 재생 중 중단된 작업은 정지 상태로 복구한다.
- 프리셋 전환은 현재 초안을 먼저 보존하고 목적 프리셋의 초안을 불러온다.
- 파일 이름을 입력하는 VR 키보드 없이 프리셋별 자동 저장 슬롯을 사용한다.

## 5 두 프리셋의 명세

### 5.1 Lift Over

내용은 바닥의 시작 받침에서 블록을 집고, 가운데 장애물을 넘어 목표 받침에 놓는 작업이다.

- 시작·목표 물체 위치, 장애물, 로봇 베이스는 고정한다.
- 초기 경로는 기구학적으로 도달 가능하지만 운반물 또는 지정한 충돌 프록시가 장애물에 닿도록 구성한다.
- 사용자가 편집하는 가운데 경로점은 운반 높이 손잡이다. 로봇 베이스 좌표에서 수직축으로만 움직이며, 하나의 clearanceHeight 값으로 운반 구간의 높이를 정한다.
- 가로 위치와 말단 방향은 태스크 정의가 결정한다.
- 허용 범위 내에 도달 가능하고 검사에 통과하는 높이 구간이 존재해야 한다.
- 초기 실패, 통과하는 편집, 너무 높아서 도달 불가능한 편집을 콘텐츠 검증 사례로 확보한다.

### 5.2 Higher Obstacle

같은 시작·목표 위치를 유지하고 장애물 높이를 바꾼다. 가운데 경로점의 높이를 조절하는 동일한 동작으로 해결한다. 온보딩의 최종 경로를 단순 재생하는 대신 프리셋별 초안과 결과를 유지한다.

### 5.3 공통 콘텐츠 구조

태스크 정의에는 다음을 담는다.

- 고유 ID, 콘텐츠 버전, 표시 이름
- 사용 로봇 모델 ID와 버전
- 고정된 시작·목표·접근·후퇴 자세
- 편집 가능한 경로점 ID, 초기 위치, 이동 축·범위
- 장애물 및 받침의 기하 정의와 충돌 그룹
- 운반물 크기, 부착 오프셋, 파지·해제 이벤트
- 의도된 접촉을 허용하는 객체 쌍과 단계
- 기본 재생 시간, 완료 조건, 안내 단계
- 검증용 초기 실패 경로와 성공 후보 경로

성공 후보는 콘텐츠 검증용이다. 사용자가 그 후보와 정확히 일치해야 성공하게 만들지 않는다.

## 6 손 입력과 좌식 UX

### 6.1 배치와 편안함

작업대는 사용자 시선의 수평 방향을 기준으로 앞에 놓되 머리에 붙여 움직이지 않는다. 높이와 거리를 한 손으로 조정할 수 있어야 한다. 장면의 보이는 크기와 사용자의 손 이동량을 분리해 작은 이동으로 충분한 편집 범위를 제공한다.

버튼은 작업대 앞쪽에 두고, 레이블·손잡이를 서로 가리지 않게 배치한다. 작업 결과를 보기 위해 일어나거나 실제로 작업대 뒤로 이동할 필요가 없어야 한다. P0는 고정된 관찰 각도로 해결 가능한 태스크를 사용한다.

버튼·잡기 핸들의 크기와 도달 거리는 설정값으로 노출한다. 편안한 크기·배치를 실제 사용자 관찰로 결정하고 임의의 센티미터 값을 보편적 접근성 기준으로 주장하지 않는다.

### 6.2 상호작용 규칙

- 선택 가능한 점에 접근하면 강조와 짧은 상태 표시를 제공한다.
- 기본 입력은 pinch 또는 SDK가 제공하는 자연스러운 grab이다.
- 잡기 시작 시 해당 손에 편집 소유권을 부여한다.
- 다른 손이나 배경 UI가 같은 제스처를 동시에 처리하지 않는다.
- 드래그 중에는 허용 축으로 투영하고 범위를 제한한다. 제한된 위치를 화면에서 명확히 보여준다.
- 놓기는 하나의 편집 명령으로 확정된다. Undo 한 번은 그 드래그 한 번을 되돌린다.
- Preview와 Paused 상태에서는 경로 편집을 잠근다. Pause는 같은 궤적의 재생 시간만 멈추고 Continue로 이어간다. Edit path는 재생을 취소하고 로봇·운반물을 편집 기준 상태로 복원한다. 이후 수정한 경로의 Preview는 처음부터 시작한다.
- 좌우 손 전환은 먼저 현재 선택을 해제한 후 새 손으로 잡아 수행한다.
- 손을 내리고 가상 재생을 관찰하는 동안에는 재생을 계속한다.
- 색 외에 문구·기호로 상태를 표시한다. 소리가 없어도 완료할 수 있어야 한다.

### 6.3 핵심 영어 문구

| 상황 | 문구 |
| --- | --- |
| 첫 편집 | Lift the glowing point |
| 검사 중 | Checking path |
| 충돌 | Path blocked |
| IK 실패 | Out of reach |
| 관절 제약 | Joint limit |
| 검사 통과 | Ready to preview |
| 재생 | Preview |
| 중단과 복귀 | Pause / Continue |
| 재생 취소와 편집 복귀 | Edit path |
| 되돌리기 | Undo |
| 초기화 | Reset path |
| 저장 상태 | Saving / Saved / Save failed |
| 완료 | Motion complete |
| 작업 전환 | Try another |
| 배치 조절 | Adjust table / Recenter |
| 추적 복구 | Bring your hand back, then grab again |

Simulation이라는 맥락은 시작 안내와 About에서 알 수 있게 한다. 실제 검증 없이 Safe, Certified, AI learned, Real-world ready라는 표현을 사용하지 않는다.

## 7 로봇과 경로 처리

### 7.1 기본 모델의 명시

MVP의 기본은 직접 정의한 단순한 DemoArm 모델이다. 링크와 관절은 실제로 연결되어 움직이며 관절 한계를 갖는다. 처음부터 실물 SO101과 동일한 모델이라고 표시하지 않는다.

모델의 길이, 관절 축, 원점, 한계, 말단 오프셋을 RobotDefinition에서 관리한다. 초기 DemoArm은 하나의 수직 평면에서 동작하도록 구성한다. 베이스 yaw와 손목 roll을 고정하고 shoulder·elbow·wrist pitch로 위치와 고정된 도구 방향을 맞춘다. 모델 선택과 수치는 README에 기록한다.

SO101 모델을 도입한다면 출처와 고정 리비전, 라이선스, 관절 방향, 영점·한계, 메시 스케일을 확인해야 한다. SO101은 그리퍼를 제외한 팔 5자유도 제약이 있으므로 임의의 6차원 손 자세를 그대로 재현한다고 가정하지 않는다. [S8]

### 7.2 좌표계와 단위

- 도메인 좌표는 로봇 베이스를 기준으로 한 미터 단위다.
- 내부 관절 각도는 라디안으로 통일하고 Unity 표시 경계에서 필요한 변환을 수행한다.
- 기본 도메인 축은 Unity의 X 오른쪽, Y 위, Z 앞쪽으로 명시한다.
- 작업대 배치 Transform과 로봇 모델·경로 데이터를 분리한다.
- 사용자 손의 world 좌표는 작업대와 표시 배율의 역변환을 거쳐 베이스 좌표로 들어간다.
- 높이 조절·recenter·표시 배율 변경은 저장된 작업 좌표를 바꾸지 않는다.
- 외부 URDF·ROS 좌표를 추가할 때는 축·부호·단위 변환을 전용 어댑터에서 처리하고 기준 자세와 왕복 변환을 검증한다.

### 7.3 경로 생성

집기 전 접근, 파지, 운반, 해제, 후퇴를 명시적인 단계로 정의한다. 사용자의 편집은 운반 구간의 가운데 경로점에만 영향을 준다.

P0의 운반 경로는 집기 위치에서 설정 높이까지 수직으로 들기, 같은 높이에서 수평 이동하기, 놓기 위치까지 수직으로 내리기의 순서다. 모서리 경로점은 clearanceHeight에서 자동 생성하며 추가 손잡이를 만들지 않는다. 가운데 손잡이는 수평 구간 중앙에 표시한다. 구간별 선형 경로와 모서리에서 정지 가능한 완만한 시간 함수를 사용한다. 곡선을 사용한다면 보간 방식이 변하면서 장애물 쪽으로 튀는 현상을 검사에 반영해야 한다. 재생 부드러움을 위해 검사 후 임의의 다른 스플라인으로 바꾸지 않는다.

말단 방향은 태스크가 지정한 제한된 방향을 사용한다. 가능하면 단순 DemoArm에 맞는 해석적 IK를 사용하고, 일반 반복 IK가 필요하면 위치 오차, 방향 오차, 관절 한계, 반복 예산과 실패 이유를 반환한다. 말단 방향을 만족하지 못한 해를 silently 성공으로 바꾸지 않는다.

이전 해를 기준으로 연속적인 관절 해를 선택한다. 큰 관절 점프, NaN, 발산, 범위를 넘는 해는 재생 가능한 결과로 취급하지 않는다. 집기·놓기 시점과 관절 속도 상한도 모델·태스크 설정으로 고정한다.

### 7.4 같은 경로를 검사하고 재생

TrajectoryCompiler는 버전이 붙은 불변 궤적 결과를 생성한다. P0 DemoArm은 Cartesian 구간과 시간 함수를 저장하고 고정된 해석적 IK 분기를 통해 관절 자세를 평가한다. IK 분기와 해 선택은 컴파일할 때 고정한다. 이전 해를 seed로 쓰는 것은 계획 단계의 처리이며, 재생 때 평가 순서에 따라 해가 달라져서는 안 된다. EvaluateAt(t)는 같은 계획과 시간에 대해 항상 같은 관절 자세와 단계 상태를 반환하는 순수 함수여야 한다. 경로선은 평가된 관절 자세의 FK에서 만들고, 유령 자세·검사·실제 미리보기도 같은 컴파일 결과를 사용한다. 관절 샘플을 캐시할 수 있지만 별도 joint 보간으로 원래의 들기·수평 이동·내리기 경로를 바꾸지 않는다.

편집 위치, 태스크 기하, 모델, 솔버 설정 중 하나라도 달라지면 revision을 증가시키고 기존 검사를 무효화한다. 이전 검사 작업이 늦게 끝나더라도 현재 revision이 다르면 결과를 적용하지 않는다.

상태는 Pending, Pass, Blocked, Unreachable, JointLimit, Discontinuous, Unknown 중 하나를 반환한다. Pass는 명시한 가상 모델 검사 범위의 통과만 의미한다.

### 7.5 충돌과 성공 판정

경로점만 검사하지 않는다. 전체 이동 구간의 로봇 링크·말단·운반물을 단순 capsule 또는 box 프록시로 검사한다. 정적 장애물, 받침, 테이블과 검사할 비인접 링크 쌍을 명시한다.

검사는 충분히 촘촘한 적응 샘플과 연속 구간의 보수적인 sweep을 조합한다. 회전하는 링크까지 정확한 연속 충돌을 보장하지 못하면 이를 샘플 기반 가상 검사로 명시하고, 불확실 구간을 통과로 표시하지 않는다. 샘플 수 또는 시간 예산을 넘기면 Unknown 상태로 유지한다.

고정 베이스·설치면, 파지 전 운반물·시작 받침, 운반 중 그리퍼·운반물, 해제 후 운반물·목표 받침의 의도된 접촉을 객체 쌍과 단계별로 허용한다. 모든 충돌을 끄거나 객체 전체를 영구 제외하는 방식으로 해결하지 않는다.

파지는 지정된 grasp 단계에서 운반물을 말단의 알려진 오프셋에 붙이는 단순 모델이다. 해제 시 평가된 TCP 자세와 부착 오프셋에서 계산한 위치에 운반물을 남기고 목표 오차를 검사한다. 운반물을 목표 좌표로 순간 이동시켜 성공을 만들지 않는다. 미끄럼·마찰·접촉 동역학에 근거한 실제 파지 성공 모델이라고 설명하지 않는다.

완료 조건은 다음의 결합이다.

1. 현재 revision의 경로가 검사에 통과했다.
2. 해당 경로로 재생이 끝났다.
3. 운반물이 목표 위치 허용 오차 안에서 해제됐다.
4. 운반 단계와 해제 이벤트가 올바른 순서로 실행됐다.

경로점 높이가 특정 숫자를 넘었다는 조건만으로 성공시키지 않는다.

### 7.6 실패 경로를 보는 방법

초기 실패와 사용자의 막힌 경로도 원인을 볼 수 있어야 한다. 정규 Preview는 Pass일 때만 끝까지 수행한다. Blocked 상태에서는 별도의 Show issue 동작으로 첫 문제 지점까지 재생하고 멈춘다. 이 재생은 완료 배지나 성공 기록을 만들지 않는다. Show issue 중 앱이 중단되면 Editing으로 돌아간다. 정상 Preview만 재생 시점 이어하기를 지원한다.

## 8 상태와 중단 복구

### 8.1 상태를 분리한다

앱 수명주기는 Active 또는 Suspended다. 작업 상태는 Editing, Checking, Previewing, Paused, Completed다. 손 선택은 Idle, Selected, TrackingLost다. 이들을 거대한 단일 enum으로 합쳐 손이 안 보이는 것과 앱 중단을 같은 사건으로 처리하지 않는다.

| 사건 | 처리 | 복귀 |
| --- | --- | --- |
| 드래그 중 정상 release | 추적과 입력 범위가 유효한 후보를 편집 명령으로 확정 | Editing |
| 드래그 중 손 추적 손실 | 마지막 유효 후보를 유지하고 선택 해제, 미확정 초안으로 보존 | 새 grab 또는 Undo |
| 추적 재획득 | 손 pose를 바로 물체에 적용하지 않음 | 새 grab 의도 필요 |
| 손을 내리고 재생 관찰 | 앱이 Active이면 계속 재생 | 별도 복구 불필요 |
| 앱 focus·session 상실 또는 착용 해제 | 재생 중단, 선택 해제, 현재 작업 저장 | Paused 또는 Editing |
| 앱으로 복귀 | 저장 작업과 배치를 복구 | 명시적 Continue 또는 Resume editing |
| 프로세스 재실행 | 최근 초안과 작업 단계 복구, 검사는 다시 수행 | 정지 상태에서 시작 |
| 작업대 recenter | 배치만 변경, 작업 좌표 보존 | 편집 중이면 선택 먼저 해제 |

### 8.2 미확정 편집

여기서 입력이 유효하다는 뜻은 추적 데이터가 정상이고 입력 범위 안에 있다는 것이다. 경로 검사의 Pass를 뜻하지 않는다. Blocked, Unreachable, JointLimit인 경로도 초안으로 확정·저장할 수 있으며, 끝까지 재생 가능한지는 별도 검사가 결정한다.

정상 release 전에 중단되면 마지막 유효 후보를 recovered draft로 저장한다. 이전 확정 위치도 함께 보존해 Undo로 돌아갈 수 있게 한다. 자동 저장이 사용자 의도와 무관한 “편집 확정”을 뜻하지 않도록 데이터에서 구분한다.

새로 잡을 때 물체의 현재 위치와 손 위치 차이를 초기 offset으로 설정해 점프를 막는다. 새 grab 뒤 정상 release하면 이전 확정 높이에서 새 높이까지를 하나의 명령으로 확정하고 recoveredDraft를 해제한다. 새 grab 전에 Undo를 누르면 이전 확정 높이로 복원한다. 현재 초안이 검사에 통과했다면 사용자가 명시적으로 Preview를 눌러 초안을 하나의 명령으로 확정한 뒤 재생할 수도 있다. 이때 현재 revision과 검사 결과의 일치를 다시 확인한다. 추적 재획득이나 자동 복원만으로 확정하지 않는다. 추적 손실 때문에 SDK가 보내는 release/cancel 신호와 정상적인 놓기를 어댑터에서 구분한다.

### 8.3 재생 재개

정상 앱 pause는 재생 시간과 단계를 저장한다. 복귀 후에는 같은 경로와 기하가 유지됐는지 확인하고 정지한 자세를 복원한다. 운반물의 부착 상태는 저장된 Transform 참조에 의존하지 않고 태스크 단계와 재생 시간으로 재구성한다.

재개에는 편집값, 모델 기하·관절·TCP·충돌 프록시, 태스크 기하·이벤트·시간, solver와 검사 설정에서 계산한 planFingerprint가 일치해야 한다. fingerprint가 없거나 달라졌다면 재생 위치를 폐기하고 Editing 상태로 돌아간다. 이때 사용자에게 변경 이유를 짧게 표시한다.

## 9 저장과 데이터 계약

### 9.1 저장 위치와 정책

Unity의 application persistent data 영역에 JSON으로 보관한다. 프리셋별 최근 초안 한 개와 전역 세션 정보를 저장한다. 파일 경로를 Windows의 절대 경로로 하드코딩하지 않는다.

저장 트리거는 편집 확정, Undo, Reset path, 프리셋 전환, 작업 완료, 앱 pause다. 장시간 드래그는 마지막 유효 후보를 낮은 빈도로 checkpoint한다. 종료 콜백만 믿지 않는다.

임시 파일 작성, 검증, 교체, 이전 정상본 백업을 적용하되 Android에서 실제 지원하는 파일 연산을 확인한다. 손상된 최신 파일은 보존하고 백업을 읽는다. 둘 다 읽을 수 없으면 기본 작업을 열고 복구 실패를 안내한다. 오류를 숨기고 Saved를 표시하지 않는다.

프로세스가 강제 종료되면 마지막으로 디스크에 완료된 checkpoint까지 복원한다. 아직 저장되지 않은 모든 프레임의 복구를 보장하지 않는다.

### 9.2 데이터 종류

| 객체 | 주요 필드 |
| --- | --- |
| RobotDefinition | modelId, modelVersion, geometrySource, units, joints, toolOffset, collisionProxies |
| TaskDefinition | taskId, taskVersion, robotModelId, obstacles, payload, fixedPoses, editableWaypoints, phases |
| PathDraft | revision, clearanceHeightMeters, lastCommittedHeightMeters, recoveredDraft, editHistory |
| CompiledTrajectory | revision, planFingerprint, modelVersion, taskVersion, evaluatorVersion, evaluationSettings, timedSegments, ikBranch, phaseEvents |
| ValidationReport | revision, result, firstIssueTime, reason, scope, validationSettingsVersion |
| SessionSnapshot | schemaVersion, selectedTaskId, taskDrafts, placementPreferences. 각 taskDraft는 tutorialStep, previewSnapshot, workState를 포함 |

MonoBehaviour, Transform, SDK instance ID를 저장 형식의 필수 키로 쓰지 않는다. 배열과 명시적인 DTO를 사용하고 선택한 JSON 직렬화기의 지원 범위에 맞춘다.

### 9.3 저장 예시의 형태

아래는 스키마 형태를 보여주는 예다. 수치와 ID는 실행 결과가 아니며 실제 구현의 TaskDefinition과 일치시켜야 한다.

```json
{
  "schemaVersion": 1,
  "selectedTaskId": "lift_over",
  "taskDrafts": [
    {
      "taskId": "lift_over",
      "taskVersion": "1",
      "robotModelId": "demo_arm",
      "robotModelVersion": "1",
      "revision": 4,
      "clearanceHeightMeters": 0.18,
      "lastCommittedHeightMeters": 0.16,
      "recoveredDraft": true,
      "tutorialStep": "EditHeight",
      "workState": "Editing",
      "previewSnapshot": {
        "elapsedSeconds": 0,
        "wasReplaying": false,
        "planFingerprint": null
      },
      "validation": {
        "result": "Unknown",
        "validatedRevision": null
      }
    },
    {
      "taskId": "higher_obstacle",
      "taskVersion": "1",
      "robotModelId": "demo_arm",
      "robotModelVersion": "1",
      "revision": 0,
      "clearanceHeightMeters": 0.16,
      "lastCommittedHeightMeters": 0.16,
      "recoveredDraft": false,
      "tutorialStep": "NotStarted",
      "workState": "Editing",
      "previewSnapshot": {
        "elapsedSeconds": 0,
        "wasReplaying": false,
        "planFingerprint": null
      },
      "validation": {
        "result": "Unknown",
        "validatedRevision": null
      }
    }
  ],
  "placementPreferences": {
    "heightOffsetMeters": 0,
    "distanceOffsetMeters": 0,
    "displayScale": 1
  }
}
```

새 XR 세션에서는 과거 절대 world pose를 그대로 복원하지 않는다. 저장한 사용자 배치 선호를 현재 사용자의 수평 방향과 좌석 기준에 적용한다.

## 10 Unity 구조와 개발 환경

### 10.1 환경 조사와 버전 고정

권장 조합은 Unity 6.3 LTS, URP, OpenXR, Meta XR Core SDK와 Interaction SDK다. 정확한 Editor 패치와 SDK 조합은 M0에서 설치 상태와 공식 의존성을 확인한 후 고정한다. [S5, S6]

Android Build Support와 해당 Editor에 포함된 SDK·NDK·OpenJDK를 사용한다. Android API 수준, 렌더링 API, XR feature와 manifest 설정은 실제 설치 SDK와 현재 배포 요구사항을 확인해 기록한다. 오래된 동영상의 클릭 순서를 현재 UI에 그대로 적용하지 않는다.

Packages manifest와 lock, ProjectVersion을 함께 관리한다. Meta 샘플은 SDK와 호환되는 리비전을 사용한다. 프로젝트의 입력 rig와 provider는 한 경로로 통일하고, 기능 중복을 만들기 위해 XR Interaction Toolkit이나 또 다른 XR rig를 추가하지 않는다. [S6, S7]

### 10.2 모듈 경계

| 모듈 | 책임 | SDK 의존 |
| --- | --- | --- |
| Domain | 태스크, 경로, 편집 명령, 상태 규칙 | 없음 |
| Robotics | FK·IK, 경로 컴파일, 모델 제약 | 없음 |
| Validation | 프록시 충돌·도달·연속성 검사, revision 처리 | Unity 물리 API 사용 가능 |
| Persistence | DTO, 저장·복원·버전 처리 | 저장 경로 경계만 Unity |
| Presentation | 경로선, 유령 로봇, UI, 완료 표시 | Unity |
| XR | Meta 입력을 앱의 grab·release·cancel·tracking 사건으로 변환 | Meta SDK |
| App | 모듈 연결, lifecycle, 태스크 전환 | Unity |
| Editor | 반복 실행 가능한 씬 생성과 검증 메뉴 | UnityEditor |

문서의 컴포넌트 이름은 제안하는 자체 코드 이름이며 실제 Meta SDK API 이름이 아니다. SDK event와 prefab 이름은 설치 패키지의 소스·샘플에서 확인한다.

### 10.3 권장 파일 구조

```text
Assets/GhostLab/Scenes/GhostLabMain.unity
Assets/GhostLab/Runtime/Domain/
Assets/GhostLab/Runtime/Robotics/
Assets/GhostLab/Runtime/Validation/
Assets/GhostLab/Runtime/Persistence/
Assets/GhostLab/Runtime/Presentation/
Assets/GhostLab/Runtime/XR/
Assets/GhostLab/Runtime/App/
Assets/GhostLab/Editor/
Assets/GhostLab/Content/Robots/
Assets/GhostLab/Content/Tasks/
Assets/GhostLab/Tests/EditMode/
Assets/GhostLab/Tests/PlayMode/
docs/SETUP_WINDOWS.md
docs/DECISIONS.md
docs/STATUS.md
docs/TEST_RESULTS.md
docs/SUBMISSION_CHECKLIST.md
THIRD_PARTY_NOTICES.md
```

asmdef는 핵심 도메인과 SDK 어댑터가 분리되는 최소 개수만 사용한다. UnityEditor 코드는 런타임 빌드에서 제외한다.

### 10.4 씬과 개발 도구

씬 생성 도구는 자기 소유 오브젝트와 자산만 만들거나 갱신하고, 반복 실행해 카메라·rig·이벤트 시스템을 중복 생성하지 않는다. 사용자 씬과 자산을 지우지 않는다. 가능한 SDK Quick Actions와 검증된 prefab을 사용한다. 자동화할 수 없는 SDK 설정은 한 번의 정확한 수동 단계로 SETUP_WINDOWS에 남긴다.

헤드셋이 없어도 도메인 코드를 검증할 수 있도록 Editor 전용 마우스 조작을 둘 수 있다. 이 경로가 손 입력 검증을 대체하지는 않는다.

Meta XR Operator는 선택적인 개발 도구다. 사용 가능한 로컬 연결과 버전을 먼저 확인한다. 실험적 도구를 P0 앱의 실행 의존성으로 만들지 않고, 도구가 연결됐다는 사실 없이 원격 조작이나 기기 테스트 성공을 주장하지 않는다. [S9]

## 11 성능과 시각 구성

- 단순한 자체 메시와 낮은 비용의 URP 머티리얼을 사용한다.
- 고정 조명 위주로 구성하고, 그림자·후처리·투명 유령 렌더링을 기기에서 측정한다.
- 로봇과 유령은 같은 모델 상태를 공유하되 중복 solver를 매 프레임 실행하지 않는다.
- 편집 중에는 현재 후보의 가벼운 피드백을 보여주고, 전체 경로 검사는 변경 이벤트에 반응해 수행한다.
- 큰 검사 작업은 예산을 나누어 실행하고 오래된 revision 작업을 취소한다.
- 게임 루프에서 파일 쓰기, 네트워크 요청, 무제한 IK·충돌 반복을 수행하지 않는다.
- 앱의 목표는 지원되는 72Hz 설정에서 안정적인 프레임 유지다. 72Hz의 프레임 간격은 약 13.9ms다. 공식 최소 60fps 조건과 내부 목표를 구분한다. [S3]
- Quest 2와 Quest 3 또는 3S에서 각각 워밍업 후 대표 편집·재생 5분 동안 CPU/GPU frame time, 메모리, dropped frames 등 확보 가능한 실제 지표를 기록한다.
- 평균 FPS 하나만으로 입력 지연과 순간적인 멈춤을 감추지 않는다.

화면 구성은 어두운 중립 배경, 밝은 작업대, 청록 계열 경로, 반투명 유령을 기본으로 한다. 상태 색상은 문구와 함께 사용한다. 입력 가능한 물체는 장식과 구별하고, 필수 버튼은 시야 중앙 가까이에 둔다.

## 12 검증과 수용 기준

자동 검증은 실제 버그 위험이 있는 로직을 중심으로 작성한다. SDK 동작을 그대로 흉내 내는 단위 테스트를 대량으로 만들지 않는다. 실제 입력과 편안함은 기기에서 검증한다.

| ID | 검증 | 통과 기준 |
| --- | --- | --- |
| A01 | 프로젝트와 빌드 | 선택한 버전으로 import·compile 및 Android build 성공, 로그 보존 |
| A02 | 손만으로 완료 | 컨트롤러 없이 시작·편집·재생·Undo·전환·재개 가능 |
| A03 | 초기 실패 | 초기 경로의 실제 검사 결과로 장애물 접촉 위치를 표시 |
| A04 | 편집의 인과관계 | 서로 다른 허용 높이가 서로 다른 궤적·미리보기로 이어짐 |
| A05 | 검사와 재생 일치 | 같은 revision과 평가 함수를 사용하며 오래된 결과가 적용되지 않음 |
| A06 | 중간 구간 검사 | 경로점은 비어 있어도 그 사이에서 닿는 사례를 발견 |
| A07 | 도달과 한계 | 범위 밖 목표·관절 한계·불연속 해가 성공으로 처리되지 않음 |
| A08 | 가상 운반 완료 | 검사 통과와 실제 재생·해제 조건을 모두 만족해야 완료 |
| A09 | Undo와 Reset | 드래그 1회가 명령 1개이며 Reset도 Undo로 복구 가능 |
| A10 | 저장과 재실행 | 확정 편집·실패 초안·프리셋별 상태를 다시 열어 추가 편집 가능 |
| A11 | 중단된 드래그 | 마지막 유효 후보와 이전 확정 위치 보존, 재획득 순간 점프 없음 |
| A12 | 앱 재개 | 편집·재생 각 상태에서 pause 후 일관된 정지 상태로 복원 |
| A13 | 휴식 중 관찰 | 손을 내렸다는 이유로 가상 재생이 멈추지 않음 |
| A14 | 좌표 불변 | 작업대 이동·배율·recenter가 저장된 로봇 좌표를 바꾸지 않음 |
| A15 | 좌우 한 손 | 왼손만, 오른손만 각각 기본 흐름 완료 |
| A16 | 좁은 좌석 | 팔걸이 의자에서 일어서거나 크게 기대지 않고 완료 |
| A17 | 시작 시간 | 앱 시작 후 첫 조작 가능까지 20초 이내 목표, 최초 OS 권한은 별도 기록 |
| A18 | 처음 쓰는 사용자 | 목표 5명 중 4명 이상이 구두 도움 없이 5분 내 첫 성공, 3분은 설계 목표 |
| A19 | 기기별 성능 | 기기별 실제 지표로 공식 최소 60fps 충족과 내부 72Hz 목표를 각각 판정. 미달은 개선 필요, 미측정은 Not run |
| A20 | 독립 실행 | 설치 후 외부 PC·GX10·로봇·클라우드 없이 두 프리셋 사용 |
| A21 | 손상 파일 | 최신 파일 손상·버전 불일치에서 백업 또는 안내된 기본 작업으로 복구 |
| A22 | 릴리스 접근 | Competition 채널 링크로 실제 설치·실행·손 조작 확인 |

A18의 표본을 확보하지 못하면 실제 인원과 관찰 결과를 기록한다. 기기 접근이 없으면 해당 항목은 Not run으로 남긴다. “코드 작성 완료”, “컴파일 성공”, “APK 생성”, “기기 실행”, “사용자 관찰”을 서로 다른 상태로 보고한다.

권장 자동 검증은 좌표 왕복, FK/IK 일치·실패, 구간 충돌, revision 무효화, Undo, 저장 직렬화·손상 복구, lifecycle 전이로 제한한다.

## 13 구현 단계와 일정

단계별 완료 기준을 우선한다. 아래 날짜는 작업 가능 시간이 확인되기 전의 목표 일정이다.

| 단계 | 목표일 KST | 결과 | 검증 |
| --- | --- | --- | --- |
| M0 환경 | 11월 6–7일 | 버전 고정, 설정 문서, 빈 앱 실행 | 설치 상태와 최소 빌드 |
| M1 손 상호작용 | 11월 7–8일 | 작업대·점·Undo·배치 조절 | Quest 2에서 한 손 집기·놓기 |
| M2 첫 작업 | 11월 9–10일 | 로봇·경로·검사·성공·기본 저장 | Lift Over 편집 확정부터 저장·재실행까지 |
| M3 P0 완성 | 11월 11–12일 | 두 프리셋, 복구, 영어 UI | A02–A16 핵심 검증 |
| M4 기기와 사용자 | 11월 13–15일 | Quest 3 또는 3S 확인, 사용성·성능 수정 | 실제 로그와 관찰 |
| M5 제출 패키지 | 11월 16–18일 | 접근 링크, 영상, 설명, 동결 기록 | 제출 전체 흐름 예행 |

내부 제출 목표는 11월 18일 18:00 KST다. 공식 마감은 다음 날 05:00 KST다. 새로운 기능은 M3 이후에 넣지 않고 P0 문제를 수정한다.

일정이 밀리면 SO101 모델·실물 확장, JSON 내보내기, 경로점 추가, 비교 연출 순으로 줄인다. 손만으로 사용, 저장·재개, 실제 경로에 따른 결과 판정은 유지한다.

## 14 제출 패키지

- 실행 가능한 빌드와 접근 방법을 준비한다.
- 영어 설명에는 문제, 사용자 작업, 구현 방법, 모델의 검사 범위, 향후 계획을 담는다.
- 영상은 첫 수십 초 안에 실패 확인과 손 편집을 보여주고, 재생 결과와 저장·재방문을 이어서 보여준다.
- 사용한 라이브러리·모델·음원·폰트의 출처와 라이선스를 기록한다.
- 실제 개발 이력에 맞는 Net New 또는 Adapted 구분을 선택한다. 기존 QuantGate나 다른 프로젝트 자산을 이용한다면 사용 범위와 이력을 확인한다.
- 검증한 기기와 검증하지 못한 기기를 구분해 기록한다.
- 제출 버전의 커밋, 빌드 식별자, 패키지 버전, 영상 버전을 고정한다.
- 외부 업로드와 공개 제출은 담당 사용자가 최종 결과를 검토할 수 있도록 패키지를 먼저 완성한다.

## 15 착수 시 확인할 사항

아래 항목은 구현을 시작할 때 조사한다. 답을 기다릴 필요가 없는 도메인 코드와 문서 작업은 병행할 수 있다.

| 항목 | 확인 방법 | 확인 전 처리 |
| --- | --- | --- |
| 실제 Windows 프로젝트 위치 | 사용자가 연 폴더 또는 제공한 저장소 | 경로를 임의로 존재한다고 가정하지 않음 |
| Unity 설치와 모듈 | Hub·ProjectVersion·Editor 실행 경로 | 권장 버전은 후보로 기록 |
| SDK와 샘플 | manifest·lock·패키지 소스 | API 이름을 추측해 코드에 넣지 않음 |
| Quest 개발 접근 | 기기 연결·디버깅 허용·실제 실행 | 실기기 결과는 Not run |
| Quest 3 또는 3S 검증 | 대여·테스터·본인 기기 등 실제 가능 경로 | 별도 미확인 항목으로 관리 |
| 모델 출처 | 자체 DemoArm 정의 또는 검증한 외부 모델 | 실물 SO101 동일성 주장 금지 |
| Start·제출 자격 | 사용자 계정에서 확인 | 완료로 표시하지 않음 |
| 기존 코드 재사용 | 저장소 이력·자산 라이선스 | 제출 구분을 자동 확정하지 않음 |

## 16 근거 자료

확인일은 2026년 11월 6일이다. 버전별 SDK 세부 설정은 실제 설치 패키지와 함께 다시 확인한다.

| ID | 자료 | 용도 |
| --- | --- | --- |
| S1 | [Official Rules](https://start-developer-competition-26.devpost.com/rules) | 자격·기간·언어·제출물 |
| S2 | [Competition FAQ](https://start-developer-competition-26.devpost.com/details/faqs) | 손 입력·심사 기기·독립 실행·제출 접근 |
| S3 | [Judging](https://start-developer-competition-26.devpost.com/details/judging) | 평가 기준·성능 |
| S4 | [Competition Resources](https://start-developer-competition-26.devpost.com/resources) | 환경·SDK·배포 문서 |
| S5 | [Unity 6 release support](https://unity.com/releases/unity-6/support) | LTS 선택 |
| S6 | [Interaction SDK getting started](https://developers.meta.com/vr/documentation/unity/unity-isdk-getting-started/) | rig·UI·빌드 경로 |
| S7 | [Unity Interaction SDK samples](https://github.com/oculus-samples/Unity-InteractionSDK-Samples) | 버전별 구현 참고 |
| S8 | [LeRobot Isaac Teleop](https://huggingface.co/docs/lerobot/main/isaac_teleop) | SO101 제약과 후속 로봇 연동 참고 |
| S9 | [Meta XR Operator](https://developers.meta.com/vr/documentation/unity/meta-xr-operator/) | 선택적 개발 자동화 |
| S10 | [Table Troopers](https://developers.meta.com/vr/discover/success-stories/table-troopers/) | 한 손·작은 작업대·입력 복구 참고 |
| S11 | [Hand Physics Lab](https://developers.meta.com/vr/discover/success-stories/hand-physics-lab-holonautic/) | 단순 제스처·스냅·의도 처리 참고 |

