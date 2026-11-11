# GhostLab 상태 — 2026-11-11

현재 빌드는 0.6.0/versionCode 16이다. 동작 설명 도입 전의 설치본과 저장 동작을 먼저 동결해 두었다. [0.5.1 기준 문서](BASELINE_0.5.1_BEFORE_MOTION_NOTES.md)

처음 실행한 평가자는 **Try motion notes**에서 실제 기록의 4.21초 집게·12.61초 손목 굽힘 설명을 오프라인으로 열 수 있다. 각 시각은 원본으로 이동하고 관련 부품을 잠시 강조한다. 페어링된 GX10은 새로운 구간에 대해 Meta Muse Ember를 호출한다. 외부 평가용 게이트웨이는 배포 구성을 제공하며 공개 주소는 비워 두었다. [설명과 백엔드](MOTION_NOTES.md) · [첫 실행과 대회 자료](JUDGE_FIRST_RUN.md)

Quest 2의 개인 카드에서 새 영어 설명을 생성하고 앱을 재실행한 뒤 오프라인에서 같은 6.74초 어깨 장면을 다시 열었다. 짧은 재생은 7.94초에 멈췄다. 0.6.0 최종 설치본의 원본 헤드셋 촬영으로 영어 자막 시연을 만들었다. [실기기 기록](evidence/Quest2-0.6.0-motion-notes.json)

0.5.1은 작업대와 기록 화면에 **Meta loop**를 추가했다. 가상 SO-101의 집게 끝이 너비 약 20.3cm, 높이 약 12.2cm의 고리를 12초 동안 그린다. 241개 가상 관절 자세를 같은 SO-101 모델로 재생하며, 화면에는 **Meta loop / Simulation**이 표시된다. 타임라인을 되감으면 파란 선도 해당 시점까지 되감긴다. [사용 방법](SO101_CLIPS.md)

작업대에 고정한 방향광이 관절과 받침의 앞면과 옆면을 구분하고, 받침과 데크의 접촉부에는 부드러운 음영이 생긴다. 선택 구간의 선은 3.8mm, 전체 경로는 1.9mm다. 버튼은 약 9mm 두께로 보이고 기존 24mm 깊이의 핀치 판정 영역을 사용한다. 저장 카드에서는 보관한 시점에 측정된 관절로 작은 자세 그림을 한 번 생성한다. 세 가지 기준 자세와 30초 비교의 900개 프레임은 동일한 시각과 집게 끝 좌표를 사용했다. [비교 기록](evidence/Render-0.5.0-comparison.json)

Quest 2에서 같은 Share 구간을 2× 및 4× MSAA로 재생했을 때 두 후보 모두 30초 평균 72 FPS였고 stale 프레임은 0개였다. 앱 GPU p95는 각각 4.32ms와 5.92ms였다. 착용자는 4×가 조금 더 깔끔해 보인다고 답해 배포 설정을 4×로 유지했다. 기준 0.4.2에서는 중간에 시점 이동이 한 번, 4× 후보에서는 Details 조작이 한 번 있었다. [실기기 비교](evidence/Quest2-0.5.0-render.json)

최종 APK의 300초 측정 중 앱이 207회 프레임 통계를 보고했다. 보고 구간 평균은 71.69 FPS, 중앙값 72, 최저 16이었고 GPU 중앙값 5.82ms, p95 6.36ms, stale 합계 27개였다. 약 94초 동안 보고가 끊겼고 복귀 직후 최저값이 나왔다. 0.4.2는 301초 중 297회 보고, 평균 71.98 FPS, GPU p95 5.03ms였다. 두 시험의 착용 및 조작 시간이 다르다. [0.5.0 측정](evidence/Quest2-0.5.0-five-minutes.json) · [0.4.2 측정](evidence/Quest2-0.4.2-five-minutes.json)

| 범위 | 현재 상태 |
| --- | --- |
| P0 작업대 | 기존 두 가상 프리셋과 손 편집·재생·저장을 제공한다. 스키마 1의 실제 두 완료 프리셋을 스키마 2로 다시 열었다. |
| S0 Recorded Review | 19.94초/199샘플의 실제 기록에서 Share 태그와 구간·시점·속도를 저장했다. Wi-Fi를 끄고 앱을 새로 열었고, 이후 최근 두 클립을 모두 교체한 뒤에도 같은 카드가 열렸다. [검증 기록](evidence/Quest2-0.4.2-review.json) |
| S1 Live Monitor | 다섯 축 방향과 집게의 라이브 표시를 확인했다. 독립 검증 E는 7.63cm, F는 첫 측정 19.05cm, 근접 자세 재측정 18.23cm였다. 집게 끝은 모델 추정으로 표시한다. [측정 및 기준](SO101_MAPPING.md) |
| 화면과 정면 배치 | 시간 손잡이는 앞쪽 아래의 흰 막대, 모델 끝점은 주황 점이다. Recenter와 Details 본문을 나눈 뒤 착용자가 전체 내용을 읽을 수 있었다. [실행 화면](evidence/Editor-details-0.4.1.png) |
| S2/S3 | 후속 실물 실행 단계다. 현재 앱의 연결 기능은 측정값 관찰만 제공한다. |

0.2.5는 EditMode 67개와 PlayMode 10개가 통과했다. GX10에서 읽기·관찰 프로토콜 테스트 13개가 통과했다. Quest 2에서 패스스루와 실물 옆 모델을 확인했고, 범위 경고가 나타난 세션에서도 508개 프레임을 수락했다. [기기 로그](evidence/Quest2-0.2.5-live-room.log)

0.2.6은 Live monitor 안에 OpenMV 손목 영상을 추가했다. Quest에서 패널의 손 움직임을 확인했고, 영상이 열려 있던 동안 앱이 199장을 표시했다. EditMode 67개와 PlayMode 11개가 통과했다. [기기 검증](evidence/Quest2-0.2.6-wrist.json) · [사용 방법](SO101_WRIST_CAMERA.md)

## Implemented

0.4.2에서 연결이 중단되면 같은 자리의 **Connect to record**로 다시 관찰한다. 다음 핀치로 기록을 시작하며, 수동 중지는 별도의 **Stop & save** 위치에서 받는다. 최종 빌드의 EditMode 74개와 PlayMode 16개가 통과했다.

0.3.0은 최대 20초의 실측 관절값을 Quest에 저장한다. Recorded run에서 손으로 재생 위치를 옮기고 구간을 선택해 1배속 또는 0.25배속으로 볼 수 있다. 주황색 점은 모델에서 계산한 집게 끝 위치다. EditMode 71개와 PlayMode 12개가 통과했다. [사용 방법](SO101_CLIPS.md) · [실기기 로그](evidence/Quest2-0.3.0-offline-replay.log)

- M0의 실제 환경 조사와 별도 프로젝트, 버전 고정.
- M1의 작업대, 단일 높이 손잡이, 좌우 손 pinch 어댑터, 가까운 버튼, Undo와 배치 조절.
- M2의 DemoArm, analytic IK, 불변 궤적, 전 구간 검사, 가상 파지·해제, 성공 판정.
- M3의 두 프리셋, reset/undo, pause/edit 구분, 추적·앱 중단 복구, 스키마 저장과 백업.
- 0.1.1: Show issue 이후 Undo/Reset의 남은 재생 상태 때문에 Preview가 잠기는 오류를 수정.

## Verified

- Unity 6000.3.28f1 import/compile 및 Android ARM64 IL2CPP 빌드 성공.
- 0.1.1 EditMode **30/30**, PlayMode **2/2** 통과. 실제 생성 씬의 합성 입력·replay·lifecycle·파일 저장과 새 회귀 검사 포함.
- Quest 2 APK 설치, OpenXR FOCUSED, 앱 실행과 초기 Blocked 검사 로그.
- Quest 2 Android의 실제 File.Replace, 이전 정상본 백업과 손상 복구 probe PASS.
- Editor 카메라 캡처에서 텍스트·버튼·경로 표시 확인.
- 실제 양손 높이 편집 로그, 왼손 단독 Lift Over 편집→Preview→완료→저장을 사용자 보고와 Completed/elapsed 10.5의 기기 파일로 확인.
- 오른손 단독 Try another→Higher Obstacle 편집→Preview→완료→저장, 두 preset의 완료 파일 확인.
- 실제 프로세스 재시작 후 현재 계획 재검사 Pass와 두 preset의 완료 데이터·선택 preset 보존 확인.
- 재방문 후 실제 편집, 오른손 Reset/Undo 복원·저장, 헤드셋 복귀 시 Paused 화면/파일과 명시적 Continue 후 완료 저장 확인(0.1.0).
- 0.1.1의 실제 오른손 Show issue→Undo→Preview→완료·저장 회귀 통과, 설치 APK와 로컬 APK의 SHA-256 일치 확인.
- 재생 중 양손 추적 소실 구간 후 추가 Continue 없이 완료 저장에 도달한 실제 사례 확인.

원문 로그와 수용 기준별 검증 범위는 TEST_RESULTS.md에 있다. 전체 P0 수용 기준의 실기기 완료를 선언하지 않는다.

## Not run

Quest 3/3S 설치와 독립 첫 사용자 시험은 회사 기기에서 진행할 항목이다. 좌우 각 손의 두 프리셋 전체 조합, 물리적 손 추적 소실 중 드래그, 완전 케이블 분리, 좁은 의자 및 Competition 채널 설치도 남아 있다. 드래그 추적 소실은 합성 입력으로 검사했다. Quest 2 최종 빌드의 5분 착용 측정은 297개 보고 구간을 확보했다. [프레임 측정](evidence/Quest2-0.4.2-five-minutes.json)

## Remaining

심사 배포용 서명, Competition 채널과 권한 확인이 남아 있다. 실물 구동은 후속 범위다. 현재 MP4는 실물 작업대와 Quest의 구간 저장·오프라인 재실행을 보여준다.

입력은 기존 작동 조합의 Unity XR Hands/OpenXR를 유지했다. Meta XR Core/Interaction SDK를 추가하지 않은 결정은 DECISIONS.md에 기록했다. 기존 Quest2OpenXR 프로젝트는 보존했다.

## Next

회사 Quest 3에서 참가자에게 한 문장 과제만 주고 도움 없는 첫 동작, 구간 선택, 저장 결과 설명과 재실행을 관찰한다. TCP는 잔차가 큰 측면 자세를 같은 물리 기준으로 재측정한다.
